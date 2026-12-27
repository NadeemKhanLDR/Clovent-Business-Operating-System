using Clovent.Catalog.Variants;
using Clovent.Inventory.Transactions;
using Clovent.Inventory.WarehouseStocks;
using Clovent.MasterData.Warehouses;

namespace Clovent.Inventory.Application.Adjustments.Reconciliation;

/// <summary>
/// Before/after audit record returned when executing an owner-confirmed reconciliation adjustment.
/// </summary>
/// <param name="ReconciliationKey">Caller-supplied idempotency key stored on the ledger entry.</param>
/// <param name="WarehouseId">Warehouse that was reconciled.</param>
/// <param name="ProductVariantId">Product variant that was reconciled.</param>
/// <param name="ExecutedAtUtc">UTC timestamp when the workflow completed.</param>
/// <param name="Reason">Audit explanation referencing the physical count or owner sign-off.</param>
/// <param name="Before">Reconciliation snapshot captured immediately before applying the adjustment.</param>
/// <param name="After">Reconciliation snapshot captured immediately after applying the adjustment.</param>
/// <param name="AdjustmentResult">Idempotent command result describing whether a new entry was applied or deduplicated.</param>
public sealed record ReconciliationAuditRecordDto(
    Guid ReconciliationKey,
    WarehouseId WarehouseId,
    ProductVariantId ProductVariantId,
    DateTimeOffset ExecutedAtUtc,
    string Reason,
    WarehouseInventoryReconciliationDto Before,
    WarehouseInventoryReconciliationDto After,
    ReconciliationAdjustmentResultDto AdjustmentResult)
{
    /// <summary>Indicates whether the warehouse/variant snapshot is balanced after the operation.</summary>
    public bool IsNowBalanced => After.IsBalanced;
}

/// <summary>
/// Clean façade enabling Back Office UI or CLI tools to query inventory discrepancies across
/// warehouses and execute owner-confirmed count adjustments idempotently with before/after audit records.
/// </summary>
public interface IInventoryReconciliationWorkflow
{
    /// <summary>
    /// Queries inventory reconciliation snapshots across warehouses with optional filtering.
    /// </summary>
    /// <param name="warehouseIds">Optional explicit warehouse IDs; when omitted, discovers all warehouses from stock rows.</param>
    /// <param name="productVariantId">Optional product variant filter.</param>
    /// <param name="filter">Filter selecting all, discrepant, balanced, or legacy-ambiguous snapshots.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IReadOnlyList<WarehouseInventoryReconciliationDto>> GetReconciliationsAsync(
        IReadOnlyCollection<Guid>? warehouseIds = null,
        Guid? productVariantId = null,
        ReconciliationFilter filter = ReconciliationFilter.All,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Convenience shortcut returning only discrepant snapshots across warehouses
    /// (non-zero variance or legacy unqualified adjustment ambiguity).
    /// </summary>
    /// <param name="warehouseIds">Optional explicit warehouse IDs; when omitted, discovers all warehouses from stock rows.</param>
    /// <param name="productVariantId">Optional product variant filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IReadOnlyList<WarehouseInventoryReconciliationDto>> GetDiscrepanciesAsync(
        IReadOnlyCollection<Guid>? warehouseIds = null,
        Guid? productVariantId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes an owner-confirmed, ledger-only reconciliation adjustment idempotently and returns
    /// before/after reconciliation snapshots for audit logging. Does not mutate <c>WarehouseStocks.QuantityOnHand</c>.
    /// </summary>
    /// <param name="warehouseId">Warehouse being reconciled.</param>
    /// <param name="productVariantId">Product variant being reconciled.</param>
    /// <param name="signedDelta">Non-zero signed ledger adjustment to apply.</param>
    /// <param name="reconciliationKey">Caller-supplied idempotency key stored as <c>ReferenceId</c>.</param>
    /// <param name="reason">Audit explanation referencing the physical count or owner sign-off.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<ReconciliationAuditRecordDto> ApplyOwnerConfirmedAdjustmentAsync(
        Guid warehouseId,
        Guid productVariantId,
        decimal signedDelta,
        Guid reconciliationKey,
        string reason,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default implementation of <see cref="IInventoryReconciliationWorkflow"/> that composes the RC20
/// reconciliation query and command handlers without mutating their contracts.
/// </summary>
public sealed class InventoryReconciliationWorkflow(
    IWarehouseStockRepository stockRepository,
    IInventoryTransactionRepository transactionRepository,
    IUnitOfWork? unitOfWork = null) : IInventoryReconciliationWorkflow
{
    private readonly GetAllWarehouseReconciliationsQueryHandler _batchQueryHandler =
        new(stockRepository, transactionRepository);

    private readonly GetWarehouseInventoryReconciliationQueryHandler _singleQueryHandler =
        new(stockRepository, transactionRepository);

    private readonly RecordReconciliationAdjustmentCommandHandler _adjustmentHandler =
        new(transactionRepository, unitOfWork);

    /// <inheritdoc/>
    public Task<IReadOnlyList<WarehouseInventoryReconciliationDto>> GetReconciliationsAsync(
        IReadOnlyCollection<Guid>? warehouseIds = null,
        Guid? productVariantId = null,
        ReconciliationFilter filter = ReconciliationFilter.All,
        CancellationToken cancellationToken = default) =>
        _batchQueryHandler.Handle(
            new GetAllWarehouseReconciliationsQuery(warehouseIds, productVariantId, filter),
            cancellationToken);

    /// <inheritdoc/>
    public Task<IReadOnlyList<WarehouseInventoryReconciliationDto>> GetDiscrepanciesAsync(
        IReadOnlyCollection<Guid>? warehouseIds = null,
        Guid? productVariantId = null,
        CancellationToken cancellationToken = default) =>
        GetReconciliationsAsync(
            warehouseIds,
            productVariantId,
            ReconciliationFilter.DiscrepantOnly,
            cancellationToken);

    /// <inheritdoc/>
    public async Task<ReconciliationAuditRecordDto> ApplyOwnerConfirmedAdjustmentAsync(
        Guid warehouseId,
        Guid productVariantId,
        decimal signedDelta,
        Guid reconciliationKey,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var before = await GetSnapshotOrEmptyAsync(warehouseId, productVariantId, cancellationToken);

        var result = await _adjustmentHandler.Handle(
            new RecordReconciliationAdjustmentCommand(
                warehouseId,
                productVariantId,
                signedDelta,
                reconciliationKey,
                reason),
            cancellationToken);

        var after = await GetSnapshotOrEmptyAsync(warehouseId, productVariantId, cancellationToken);

        return new ReconciliationAuditRecordDto(
            ReconciliationKey: reconciliationKey,
            WarehouseId: new WarehouseId(warehouseId),
            ProductVariantId: new ProductVariantId(productVariantId),
            ExecutedAtUtc: DateTimeOffset.UtcNow,
            Reason: reason.Trim(),
            Before: before,
            After: after,
            AdjustmentResult: result);
    }

    private async Task<WarehouseInventoryReconciliationDto> GetSnapshotOrEmptyAsync(
        Guid warehouseId,
        Guid productVariantId,
        CancellationToken cancellationToken)
    {
        var snapshots = await _singleQueryHandler.Handle(
            new GetWarehouseInventoryReconciliationQuery(warehouseId, productVariantId),
            cancellationToken);

        return snapshots.FirstOrDefault() ?? new WarehouseInventoryReconciliationDto(
            new WarehouseId(warehouseId),
            new ProductVariantId(productVariantId),
            QuantityOnHand: 0m,
            RawLedgerSum: 0m,
            Variance: 0m,
            LegacyUnqualifiedAdjustmentCount: 0,
            TransactionCount: 0);
    }
}
