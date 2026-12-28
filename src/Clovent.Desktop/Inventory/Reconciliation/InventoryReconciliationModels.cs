using Clovent.Inventory.Application.Adjustments.Reconciliation;

namespace Clovent.Desktop.Inventory.Reconciliation;

/// <summary>
/// Grid row shape for a reconciliation snapshot enriched with warehouse and product identity,
/// resolved client-side the same way <c>WarehouseStockManagementView.WarehouseStockRow</c> does.
/// </summary>
internal sealed record InventoryReconciliationRow(
    string WarehouseName,
    string Sku,
    string ProductName,
    decimal QuantityOnHand,
    decimal RawLedgerSum,
    decimal Variance,
    int LegacyUnqualifiedAdjustmentCount,
    int TransactionCount,
    string Status,
    WarehouseInventoryReconciliationDto Source)
{
    /// <summary>Builds a grid row from a reconciliation snapshot and resolved display names.</summary>
    public static InventoryReconciliationRow Create(
        WarehouseInventoryReconciliationDto snapshot,
        string warehouseName,
        string sku,
        string productName)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var status = snapshot.IsBalanced
            ? "Balanced"
            : snapshot.HasLegacyAmbiguity
                ? (snapshot.Variance != 0m ? "Discrepant + Legacy" : "Legacy Ambiguity")
                : "Discrepant";

        return new InventoryReconciliationRow(
            warehouseName,
            sku,
            productName,
            snapshot.QuantityOnHand,
            snapshot.RawLedgerSum,
            snapshot.Variance,
            snapshot.LegacyUnqualifiedAdjustmentCount,
            snapshot.TransactionCount,
            status,
            snapshot);
    }
}

/// <summary>
/// Grid row shape for a before/after reconciliation audit record from the session history store.
/// </summary>
internal sealed record InventoryReconciliationHistoryRow(
    DateTimeOffset ExecutedAtUtc,
    string WarehouseName,
    string Sku,
    string ProductName,
    decimal BeforeQuantityOnHand,
    decimal BeforeRawLedgerSum,
    decimal BeforeVariance,
    decimal AppliedDelta,
    decimal AfterRawLedgerSum,
    decimal AfterVariance,
    bool DuplicatePrevented,
    string Result,
    string Reason,
    Guid ReconciliationKey)
{
    /// <summary>Builds a history row from an audit record and resolved display names.</summary>
    public static InventoryReconciliationHistoryRow Create(
        ReconciliationAuditRecordDto audit,
        string warehouseName,
        string sku,
        string productName)
    {
        ArgumentNullException.ThrowIfNull(audit);

        return new InventoryReconciliationHistoryRow(
            audit.ExecutedAtUtc,
            warehouseName,
            sku,
            productName,
            audit.Before.QuantityOnHand,
            audit.Before.RawLedgerSum,
            audit.Before.Variance,
            audit.AdjustmentResult.SignedDelta,
            audit.After.RawLedgerSum,
            audit.After.Variance,
            audit.AdjustmentResult.DuplicatePrevented,
            audit.AdjustmentResult.DuplicatePrevented ? "Duplicate Prevented" : "Applied",
            audit.Reason,
            audit.ReconciliationKey);
    }
}

/// <summary>One selectable reconciliation filter option.</summary>
internal sealed record ReconciliationFilterOption(string Display, ReconciliationFilter Filter);

/// <summary>Maps user-facing filter captions to <see cref="ReconciliationFilter"/> values.</summary>
internal static class InventoryReconciliationFilters
{
    /// <summary>All supported filter options in display order.</summary>
    public static IReadOnlyList<ReconciliationFilterOption> Options { get; } =
    [
        new("All", ReconciliationFilter.All),
        new("Discrepant", ReconciliationFilter.DiscrepantOnly),
        new("Balanced", ReconciliationFilter.BalancedOnly),
        new("Legacy Ambiguity", ReconciliationFilter.LegacyAmbiguityOnly),
    ];

    /// <summary>Parses a filter caption; unknown/blank values fall back to <see cref="ReconciliationFilter.All"/>.</summary>
    public static ReconciliationFilter Parse(string? display)
    {
        var text = display?.Trim() ?? string.Empty;

        if (string.Equals(text, "Discrepant", StringComparison.OrdinalIgnoreCase))
            return ReconciliationFilter.DiscrepantOnly;

        if (string.Equals(text, "Balanced", StringComparison.OrdinalIgnoreCase))
            return ReconciliationFilter.BalancedOnly;

        if (string.Equals(text, "Legacy Ambiguity", StringComparison.OrdinalIgnoreCase)
            || string.Equals(text, "LegacyAmbiguity", StringComparison.OrdinalIgnoreCase))
            return ReconciliationFilter.LegacyAmbiguityOnly;

        return ReconciliationFilter.All;
    }

    /// <summary>Formats a <see cref="ReconciliationFilter"/> as its display caption.</summary>
    public static string Format(ReconciliationFilter filter)
    {
        foreach (var option in Options)
        {
            if (option.Filter == filter)
                return option.Display;
        }

        return "All";
    }
}
