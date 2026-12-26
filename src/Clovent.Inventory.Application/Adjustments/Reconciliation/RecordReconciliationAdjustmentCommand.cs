using Clovent.Catalog.Variants;
using Clovent.Inventory.Transactions;
using Clovent.MasterData.Warehouses;
using MediatR;

namespace Clovent.Inventory.Application.Adjustments.Reconciliation;

/// <summary>
/// Result of attempting to record an idempotent ledger reconciliation adjustment.
/// </summary>
/// <param name="WasApplied"><see langword="true"/> when a new ledger entry was recorded.</param>
/// <param name="DuplicatePrevented"><see langword="true"/> when an entry with the same reconciliation key already existed.</param>
/// <param name="TransactionId">Identifier of the newly created or existing reconciliation transaction.</param>
/// <param name="ReferenceType">Qualified reference type stored on the transaction.</param>
/// <param name="ReferenceId">Idempotency key stored as <see cref="InventoryTransaction.ReferenceId"/>.</param>
/// <param name="SignedDelta">Signed ledger effect of the reconciliation entry.</param>
public sealed record ReconciliationAdjustmentResultDto(
    bool WasApplied,
    bool DuplicatePrevented,
    Guid TransactionId,
    string ReferenceType,
    Guid ReferenceId,
    decimal SignedDelta);

/// <summary>
/// Records an explicit, idempotent ledger-only reconciliation adjustment after owner approval
/// and physical stock verification. Does not mutate <c>WarehouseStocks.QuantityOnHand</c>.
/// </summary>
/// <param name="WarehouseId">Warehouse being reconciled.</param>
/// <param name="ProductVariantId">Product variant being reconciled.</param>
/// <param name="SignedDelta">Non-zero signed ledger adjustment to bring the ledger sum into agreement.</param>
/// <param name="ReconciliationKey">Caller-supplied idempotency key stored as <c>ReferenceId</c>.</param>
/// <param name="Reason">Audit explanation referencing the physical count or owner sign-off.</param>
public sealed record RecordReconciliationAdjustmentCommand(
    Guid WarehouseId,
    Guid ProductVariantId,
    decimal SignedDelta,
    Guid ReconciliationKey,
    string Reason) : IRequest<ReconciliationAdjustmentResultDto>;

/// <summary>Handles <see cref="RecordReconciliationAdjustmentCommand"/>.</summary>
public sealed class RecordReconciliationAdjustmentCommandHandler(
    IInventoryTransactionRepository transactionRepository,
    IUnitOfWork? unitOfWork = null)
    : IRequestHandler<RecordReconciliationAdjustmentCommand, ReconciliationAdjustmentResultDto>
{
    /// <inheritdoc/>
    public async Task<ReconciliationAdjustmentResultDto> Handle(
        RecordReconciliationAdjustmentCommand request,
        CancellationToken cancellationToken)
    {
        if (request.SignedDelta == 0m)
            throw new ArgumentOutOfRangeException(nameof(request), request.SignedDelta, "Reconciliation delta cannot be zero.");

        if (request.ReconciliationKey == Guid.Empty)
            throw new ArgumentException("Reconciliation key is required for idempotency.", nameof(request));

        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ArgumentException("Reconciliation reason is required.", nameof(request));

        if (unitOfWork is not null)
        {
            return await unitOfWork.ExecuteStockMovementAtomicallyAsync(
                request.WarehouseId,
                request.ProductVariantId,
                ct => RecordCoreAsync(request, ct),
                async ct =>
                {
                    var existing = await FindExistingByKeyAsync(request.ReconciliationKey, ct);
                    if (existing is not null)
                    {
                        return ToDuplicateResult(existing, request.ReconciliationKey);
                    }

                    throw new InvalidOperationException(
                        $"Duplicate reconciliation recovery could not locate transaction for key '{request.ReconciliationKey}'.");
                },
                cancellationToken);
        }

        return await RecordCoreAsync(request, cancellationToken);
    }

    private async Task<ReconciliationAdjustmentResultDto> RecordCoreAsync(
        RecordReconciliationAdjustmentCommand request,
        CancellationToken cancellationToken)
    {
        var existing = await FindExistingByKeyAsync(request.ReconciliationKey, cancellationToken);
        if (existing is not null)
            return ToDuplicateResult(existing, request.ReconciliationKey);

        var referenceType = request.SignedDelta > 0m
            ? InventoryReconciliationCalculator.ReconciliationIncreaseReferenceType
            : InventoryReconciliationCalculator.ReconciliationDecreaseReferenceType;

        var transaction = InventoryTransaction.Create(
            new WarehouseId(request.WarehouseId),
            new ProductVariantId(request.ProductVariantId),
            InventoryTransactionType.Adjustment,
            Math.Abs(request.SignedDelta),
            referenceType: referenceType,
            referenceId: request.ReconciliationKey,
            notes: request.Reason.Trim());

        await transactionRepository.AddAsync(transaction, cancellationToken);

        return new ReconciliationAdjustmentResultDto(
            WasApplied: true,
            DuplicatePrevented: false,
            TransactionId: transaction.Id.Value,
            ReferenceType: referenceType,
            ReferenceId: request.ReconciliationKey,
            SignedDelta: transaction.SignedQuantity);
    }

    private async Task<InventoryTransaction?> FindExistingByKeyAsync(
        Guid reconciliationKey,
        CancellationToken cancellationToken)
    {
        var existingIncreases = await transactionRepository.GetByReferenceAsync(
            InventoryReconciliationCalculator.ReconciliationIncreaseReferenceType,
            reconciliationKey,
            cancellationToken);

        var existing = existingIncreases.FirstOrDefault();
        if (existing is not null)
            return existing;

        var existingDecreases = await transactionRepository.GetByReferenceAsync(
            InventoryReconciliationCalculator.ReconciliationDecreaseReferenceType,
            reconciliationKey,
            cancellationToken);

        return existingDecreases.FirstOrDefault();
    }

    private static ReconciliationAdjustmentResultDto ToDuplicateResult(
        InventoryTransaction existing,
        Guid reconciliationKey) =>
        new(
            WasApplied: false,
            DuplicatePrevented: true,
            TransactionId: existing.Id.Value,
            ReferenceType: existing.ReferenceType ?? string.Empty,
            ReferenceId: reconciliationKey,
            SignedDelta: existing.SignedQuantity);
}
