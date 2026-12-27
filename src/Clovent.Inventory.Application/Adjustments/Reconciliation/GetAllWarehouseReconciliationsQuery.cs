using Clovent.Inventory.Transactions;
using Clovent.Inventory.WarehouseStocks;
using MediatR;

namespace Clovent.Inventory.Application.Adjustments.Reconciliation;

/// <summary>
/// Filter applied to warehouse inventory reconciliation results.
/// </summary>
public enum ReconciliationFilter
{
    /// <summary>Return all evaluated warehouse/variant snapshots.</summary>
    All = 0,

    /// <summary>Return only snapshots that are not balanced (non-zero variance or legacy unqualified adjustments).</summary>
    DiscrepantOnly = 1,

    /// <summary>Return only snapshots that are balanced (zero variance and no legacy unqualified adjustments).</summary>
    BalancedOnly = 2,

    /// <summary>Return only snapshots containing one or more legacy unqualified adjustment rows.</summary>
    LegacyAmbiguityOnly = 3
}

/// <summary>
/// Read-only batch query that computes inventory reconciliation snapshots across multiple warehouses.
/// </summary>
/// <param name="WarehouseIds">
/// Optional explicit set of warehouse identifiers to inspect. When <see langword="null"/> or empty,
/// warehouses are discovered from <see cref="IWarehouseStockRepository.GetAllAsync"/>; pass explicit IDs
/// if you also need to inspect ledger-only warehouses without a <c>WarehouseStocks</c> row.
/// </param>
/// <param name="ProductVariantId">Optional product variant filter.</param>
/// <param name="Filter">Result filter (defaults to <see cref="ReconciliationFilter.All"/>).</param>
public sealed record GetAllWarehouseReconciliationsQuery(
    IReadOnlyCollection<Guid>? WarehouseIds = null,
    Guid? ProductVariantId = null,
    ReconciliationFilter Filter = ReconciliationFilter.All)
    : IRequest<IReadOnlyList<WarehouseInventoryReconciliationDto>>;

/// <summary>Handles <see cref="GetAllWarehouseReconciliationsQuery"/>.</summary>
public sealed class GetAllWarehouseReconciliationsQueryHandler(
    IWarehouseStockRepository stockRepository,
    IInventoryTransactionRepository transactionRepository)
    : IRequestHandler<GetAllWarehouseReconciliationsQuery, IReadOnlyList<WarehouseInventoryReconciliationDto>>
{
    private readonly GetWarehouseInventoryReconciliationQueryHandler _singleWarehouseHandler =
        new(stockRepository, transactionRepository);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<WarehouseInventoryReconciliationDto>> Handle(
        GetAllWarehouseReconciliationsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        IReadOnlyList<Guid> targetWarehouseIds;
        if (request.WarehouseIds is { Count: > 0 })
        {
            targetWarehouseIds = [.. request.WarehouseIds
                .Where(id => id != Guid.Empty)
                .Distinct()
                .OrderBy(id => id)];
        }
        else
        {
            var allStocks = await stockRepository.GetAllAsync(cancellationToken);
            targetWarehouseIds = [.. allStocks
                .Select(s => s.WarehouseId.Value)
                .Distinct()
                .OrderBy(id => id)];
        }

        var results = new List<WarehouseInventoryReconciliationDto>();
        foreach (var warehouseId in targetWarehouseIds)
        {
            var warehouseResults = await _singleWarehouseHandler.Handle(
                new GetWarehouseInventoryReconciliationQuery(warehouseId, request.ProductVariantId),
                cancellationToken);

            foreach (var snapshot in warehouseResults)
            {
                if (MatchesFilter(snapshot, request.Filter))
                    results.Add(snapshot);
            }
        }

        return [.. results
            .OrderBy(r => r.WarehouseId.Value)
            .ThenBy(r => r.ProductVariantId.Value)];
    }

    private static bool MatchesFilter(
        WarehouseInventoryReconciliationDto snapshot,
        ReconciliationFilter filter) =>
        filter switch
        {
            ReconciliationFilter.All => true,
            ReconciliationFilter.DiscrepantOnly => !snapshot.IsBalanced,
            ReconciliationFilter.BalancedOnly => snapshot.IsBalanced,
            ReconciliationFilter.LegacyAmbiguityOnly => snapshot.HasLegacyAmbiguity,
            _ => throw new ArgumentOutOfRangeException(nameof(filter), filter, "Unsupported reconciliation filter.")
        };
}
