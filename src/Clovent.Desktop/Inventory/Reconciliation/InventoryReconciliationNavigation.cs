using Clovent.Desktop.Navigation;
using Microsoft.Extensions.DependencyInjection;

namespace Clovent.Desktop.Inventory.Reconciliation;

/// <summary>
/// Navigation metadata and view registration for Inventory Reconciliation.
/// The root wiring adds <see cref="MenuItem"/> to <c>NavigationRegistry.AllItems</c>
/// and either registers the view directly or calls <see cref="Register"/> from
/// <c>NavigationRegistry.RegisterAllViews</c>.
/// </summary>
public static class InventoryReconciliationNavigation
{
    /// <summary>Navigation key for the screen.</summary>
    public const string NavigationKey = InventoryReconciliationPermissions.MenuKey;

    /// <summary>Canonical navigation item definition for Inventory Reconciliation.</summary>
    public static NavigationItemDefinition MenuItem { get; } = new(
        Key: "inventoryreconciliation",
        Caption: "Inventory Reconciliation",
        RibbonPage: NavigationPage.Inventory,
        RibbonGroup: "Movements",
        IconUri: "devav/actions/edit.svg",
        Permission: "menu.inventoryreconciliation",
        Order: 350,
        IsPrimaryAction: false,
        Description: "Warehouse stock-to-ledger reconciliation, variance review, and owner-confirmed count adjustments");

    /// <summary>Registers the Inventory Reconciliation view factory with the navigation service.</summary>
    public static void Register(INavigationService navigationService, IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        navigationService.Register(
            NavigationKey,
            () => serviceProvider.GetRequiredService<InventoryReconciliationView>());
    }
}
