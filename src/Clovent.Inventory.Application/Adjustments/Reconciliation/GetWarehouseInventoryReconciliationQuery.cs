using Clovent.Catalog.Variants;
using Clovent.Inventory.Transactions;
using Clovent.Inventory.WarehouseStocks;
using Clovent.MasterData.Warehouses;
using MediatR;

namespace Clovent.Inventory.Application.Adjustments.Reconciliation;

/// <summary>
/// Read-only query that computes per-variant inventory reconciliation summaries for a warehouse.
/// </summary>
/// <param name="WarehouseId">Warehouse to inspect.</param>
/// <param name="ProductVariantId">Optional variant filter.</param>
public sealed record GetWarehouseInventoryReconciliationQuery(
    Guid WarehouseId,
    Guid? ProductVariantId = null) : IRequest<IReadOnlyList<WarehouseInventoryReconciliationDto>>;

/// <summary>Handles <see cref="GetWarehouseInventoryReconciliationQuery"/>.</summary>
public sealed class GetWarehouseInventoryReconciliationQueryHandler(
    IWarehouseStockRepository stockRepository,
    IInventoryTransactionRepository transactionRepository)
    : IRequestHandler<GetWarehouseInventoryReconciliationQuery, IReadOnlyList<WarehouseInventoryReconciliationDto>>
{
    /// <inheritdoc/>
    public async Task<IReadOnlyList<WarehouseInventoryReconciliationDto>> Handle(
        GetWarehouseInventoryReconciliationQuery request,
        CancellationToken cancellationToken)
    {
        var warehouseId = new WarehouseId(request.WarehouseId);
        ProductVariantId? filterVariant = request.ProductVariantId.HasValue
            ? new ProductVariantId(request.ProductVariantId.Value)
            : null;

        var stocks = await stockRepository.GetByWarehouseIdAsync(warehouseId, cancellationToken);
        var transactions = await transactionRepository.GetByWarehouseIdAsync(warehouseId, cancellationToken);

        var stockByVariant = stocks
            .Where(s => filterVariant is null || s.ProductVariantId == filterVariant.Value)
            .ToDictionary(s => s.ProductVariantId, s => s.QuantityOnHand);

        var txByVariant = transactions
            .Where(t => filterVariant is null || t.ProductVariantId == filterVariant.Value)
            .GroupBy(t => t.ProductVariantId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var variantIds = stockByVariant.Keys
            .Union(txByVariant.Keys)
            .OrderBy(v => v.Value)
            .ToList();

        var results = new List<WarehouseInventoryReconciliationDto>(variantIds.Count);
        foreach (var variantId in variantIds)
        {
            var onHand = stockByVariant.GetValueOrDefault(variantId, 0m);
            var variantTransactions = txByVariant.TryGetValue(variantId, out var list)
                ? list
                : [];

            results.Add(InventoryReconciliationCalculator.Compute(
                warehouseId,
                variantId,
                onHand,
                variantTransactions));
        }

        return results;
    }
}
