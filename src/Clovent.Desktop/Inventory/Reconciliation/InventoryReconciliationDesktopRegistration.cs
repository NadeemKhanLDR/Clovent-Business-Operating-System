using Clovent.Inventory.Application.Adjustments.Reconciliation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clovent.Desktop.Inventory.Reconciliation;

/// <summary>
/// Idempotent desktop DI registration for Inventory Reconciliation. The root wiring
/// calls <see cref="AddInventoryReconciliationDesktop"/> from
/// <c>DesktopServiceCollectionExtensions.AddDesktopHost</c> (or Program after module
/// registrations), and adds <see cref="InventoryReconciliationNavigation.MenuItem"/>
/// plus the navigation registration to <c>NavigationRegistry</c>.
/// </summary>
public static class InventoryReconciliationDesktopRegistration
{
    /// <summary>
    /// Registers the reconciliation workflow (Scoped), session history store (Singleton),
    /// and screen view (Transient). Safe to call more than once.
    /// </summary>
    public static IServiceCollection AddInventoryReconciliationDesktop(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddScoped<IInventoryReconciliationWorkflow, InventoryReconciliationWorkflow>();
        services.TryAddSingleton<IInventoryReconciliationHistoryStore, InventoryReconciliationHistoryStore>();
        services.TryAddTransient<InventoryReconciliationView>();

        return services;
    }
}
