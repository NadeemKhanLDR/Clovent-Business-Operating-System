namespace Clovent.Desktop.Inventory.Reconciliation;

/// <summary>
/// Permission codes used by the Inventory Reconciliation Back Office screen.
/// The root wiring must register these in <c>SystemPermissionCatalog</c>
/// (<c>menu.inventoryreconciliation</c> plus feature operations
/// <c>view</c> and <c>adjust</c> for the <c>inventoryreconciliation</c> feature).
/// </summary>
public static class InventoryReconciliationPermissions
{
    /// <summary>Feature key shared by the view and adjust permissions.</summary>
    public const string FeatureCode = "inventoryreconciliation";

    /// <summary>Navigation menu key / code (without the <c>menu.</c> prefix).</summary>
    public const string MenuKey = "inventoryreconciliation";

    /// <summary>Navigation menu permission code (<c>menu.inventoryreconciliation</c>).</summary>
    public const string MenuPermission = "menu." + MenuKey;

    /// <summary>Operation name used for read access to reconciliation data.</summary>
    public const string ViewOperation = "view";

    /// <summary>Operation name used for owner-confirmed reconciliation adjustments.</summary>
    public const string AdjustOperation = "adjust";

    /// <summary>Feature code passed to <c>IFeatureAuthorizationPolicy.CanUseFeatureAsync</c> for viewing (<c>inventoryreconciliation.view</c>; the policy prefixes <c>feature.</c>).</summary>
    public const string ViewFeatureCode = FeatureCode + "." + ViewOperation;

    /// <summary>Feature code passed to <c>IFeatureAuthorizationPolicy.CanUseFeatureAsync</c> for applying (<c>inventoryreconciliation.adjust</c>; the policy prefixes <c>feature.</c>).</summary>
    public const string AdjustFeatureCode = FeatureCode + "." + AdjustOperation;

    /// <summary>Full system permission code for viewing reconciliation (<c>feature.inventoryreconciliation.view</c>).</summary>
    public const string ViewPermissionCode = "feature." + ViewFeatureCode;

    /// <summary>Full system permission code for applying reconciliation adjustments (<c>feature.inventoryreconciliation.adjust</c>).</summary>
    public const string AdjustPermissionCode = "feature." + AdjustFeatureCode;
}
