using Clovent.Catalog.Variants;
using Clovent.Inventory.Transactions;
using Clovent.MasterData.Warehouses;

namespace Clovent.Inventory.Application.Adjustments.Reconciliation;

/// <summary>
/// Per-warehouse, per-variant reconciliation snapshot comparing stored
/// <c>WarehouseStock.QuantityOnHand</c> against the signed ledger sum.
/// </summary>
/// <param name="WarehouseId">Warehouse identifier.</param>
/// <param name="ProductVariantId">Product variant identifier.</param>
/// <param name="QuantityOnHand">Stored on-hand quantity from <c>WarehouseStocks</c>.</param>
/// <param name="RawLedgerSum">
/// Signed sum of <see cref="InventoryTransaction.SignedQuantity"/> across the warehouse ledger
/// (where unqualified legacy <see cref="InventoryTransactionType.Adjustment"/> rows are treated as positive).
/// </param>
/// <param name="Variance"><c>QuantityOnHand - RawLedgerSum</c>.</param>
/// <param name="LegacyUnqualifiedAdjustmentCount">
/// Count of <see cref="InventoryTransactionType.Adjustment"/> ledger entries that lack a
/// <c>:Increase</c>/<c>:Decrease</c> qualifier on <see cref="InventoryTransaction.ReferenceType"/>
/// or have a <see langword="null"/> <see cref="InventoryTransaction.ReferenceId"/>.
/// </param>
/// <param name="TransactionCount">Total ledger rows included in the calculation.</param>
public sealed record WarehouseInventoryReconciliationDto(
    WarehouseId WarehouseId,
    ProductVariantId ProductVariantId,
    decimal QuantityOnHand,
    decimal RawLedgerSum,
    decimal Variance,
    int LegacyUnqualifiedAdjustmentCount,
    int TransactionCount)
{
    /// <summary>Indicates whether on-hand stock matches the ledger with no legacy ambiguity.</summary>
    public bool IsBalanced => Variance == 0m && LegacyUnqualifiedAdjustmentCount == 0;

    /// <summary>Indicates whether one or more legacy unqualified adjustment rows require review.</summary>
    public bool HasLegacyAmbiguity => LegacyUnqualifiedAdjustmentCount > 0;
}

/// <summary>
/// Pure calculation helpers for inventory reconciliation and legacy adjustment detection.
/// </summary>
public static class InventoryReconciliationCalculator
{
    /// <summary>Reference type used for idempotent positive reconciliation adjustments.</summary>
    public const string ReconciliationIncreaseReferenceType = "Reconciliation:Increase";

    /// <summary>Reference type used for idempotent negative reconciliation adjustments.</summary>
    public const string ReconciliationDecreaseReferenceType = "Reconciliation:Decrease";

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="transaction"/> is an
    /// <see cref="InventoryTransactionType.Adjustment"/> row without a direction suffix
    /// (<c>:Increase</c> or <c>:Decrease</c>) or without a <see cref="InventoryTransaction.ReferenceId"/>.
    /// </summary>
    public static bool IsLegacyUnqualifiedAdjustment(InventoryTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        if (transaction.TransactionType != InventoryTransactionType.Adjustment)
            return false;

        if (transaction.ReferenceId is null || string.IsNullOrWhiteSpace(transaction.ReferenceType))
            return true;

        return !transaction.ReferenceType.EndsWith(":Increase", StringComparison.OrdinalIgnoreCase)
            && !transaction.ReferenceType.EndsWith(":Decrease", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Computes a reconciliation snapshot for a single warehouse and product variant.
    /// </summary>
    public static WarehouseInventoryReconciliationDto Compute(
        WarehouseId warehouseId,
        ProductVariantId productVariantId,
        decimal quantityOnHand,
        IEnumerable<InventoryTransaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        decimal rawLedgerSum = 0m;
        int legacyUnqualifiedCount = 0;
        int transactionCount = 0;

        foreach (var tx in transactions)
        {
            if (tx.WarehouseId != warehouseId || tx.ProductVariantId != productVariantId)
                continue;

            rawLedgerSum += tx.SignedQuantity;
            transactionCount++;

            if (IsLegacyUnqualifiedAdjustment(tx))
                legacyUnqualifiedCount++;
        }

        return new WarehouseInventoryReconciliationDto(
            warehouseId,
            productVariantId,
            quantityOnHand,
            rawLedgerSum,
            quantityOnHand - rawLedgerSum,
            legacyUnqualifiedCount,
            transactionCount);
    }
}
