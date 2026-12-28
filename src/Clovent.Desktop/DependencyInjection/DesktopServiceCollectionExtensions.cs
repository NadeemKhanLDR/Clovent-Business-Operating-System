using Clovent.Authentication.Application;
using Clovent.Desktop.Authorization;
using Clovent.Desktop.Commissioning.Database;
using Clovent.Desktop.Commissioning.Services;
using Clovent.Desktop.Commissioning.UI;
using Clovent.Desktop.Catalog.Barcodes;
using Clovent.Desktop.Catalog.Brands;
using Clovent.Desktop.Catalog.Categories;
using Clovent.Desktop.Catalog.Prices;
using Clovent.Desktop.Catalog.UnitsOfMeasure;
using Clovent.Desktop.Catalog.Variants;
using Clovent.Desktop.Composition;
using Clovent.Desktop.Forms.Base.Localization;
using Clovent.Desktop.Forms.Catalog.Products;
using Clovent.Desktop.Forms.Dashboard;
using Clovent.Desktop.Forms.Identity;
using Clovent.Desktop.Forms.Identity.Roles;
using Clovent.Desktop.Forms.Identity.Users;
using Clovent.Desktop.Forms.Settings;
using Clovent.Desktop.Forms.Shell;
using Clovent.Desktop.Printing;
using Clovent.Platform.Printing;
using Clovent.Desktop.Inventory.Adjustments;
using Clovent.Desktop.Inventory.Reconciliation;
using Clovent.Desktop.Inventory.Transactions;
using Clovent.Desktop.Inventory.Transfers;
using Clovent.Desktop.Inventory.WarehouseStocks;
using Clovent.Desktop.Login;
using Clovent.Desktop.MasterData.Branches;
using Clovent.Desktop.MasterData.Companies;
using Clovent.Desktop.MasterData.Currencies;
using Clovent.Desktop.MasterData.Departments;
using Clovent.Desktop.MasterData.FiscalYears;
using Clovent.Desktop.MasterData.Organizations;
using Clovent.Desktop.MasterData.Settings;
using Clovent.Desktop.MasterData.Terminals;
using Clovent.Desktop.MasterData.Warehouses;
using Clovent.Desktop.Navigation;
using Clovent.Desktop.Notifications;
using Clovent.Desktop.Forms.Restaurant.ActivityLog;
using Clovent.Desktop.Forms.Restaurant.Appearance;
using Clovent.Desktop.Forms.Restaurant.MenuItems;
using Clovent.Desktop.Forms.Restaurant.Setup;
using Clovent.Desktop.Restaurant.Customers;
using Clovent.Desktop.Restaurant.DiningAreas;
using Clovent.Desktop.Restaurant.EndOfDay;
using Clovent.Desktop.Restaurant.Reports;
using Clovent.Desktop.Restaurant.Orders;
using Clovent.Desktop.Restaurant.SmartPos;
using Clovent.Desktop.Restaurant.Tables;
using Clovent.Desktop.Seed;
using Clovent.Desktop.Sessions;
using Clovent.Desktop.Startup;
using Clovent.Desktop.Theming;
using Clovent.Platform.Bootstrap;
using Clovent.Platform.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Clovent.Desktop.Shared.Shell;

namespace Clovent.Desktop.DependencyInjection;

/// <summary>
/// Registers everything the desktop host itself needs (as opposed to any
/// business module) - theming, splash screen, global error dialog, the
/// Shell window, the navigation framework, the Login form, and the
/// Dashboard view. Follows the same
/// AddApplication()/AddInfrastructure()/AddPersistence() naming convention
/// every other project in the solution uses, split the same way: options
/// binding and the navigation/theme *contracts* are "Application"-shaped,
/// the DevExpress-backed implementations are "Infrastructure"-shaped. Both
/// are registered together here since, unlike a business module, the
/// desktop host has exactly one implementation of each and no second host
/// ever swaps them out.
/// </summary>
public static class DesktopServiceCollectionExtensions
{
    /// <summary>Registers every desktop-host-owned service described above.</summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="configuration">Configuration <see cref="DesktopOptions"/> is bound from.</param>
    /// <returns><paramref name="services"/>, for chaining.</returns>
    public static IServiceCollection AddDesktopHost(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatedOptions<DesktopOptions>(configuration, DesktopOptions.SectionName);

        services.TryAddSingleton<IThemeService, ThemeService>();
        services.TryAddSingleton<ISplashScreenService, SplashScreenService>();
        services.TryAddSingleton<IErrorDialogService, ErrorDialogService>();

        services.TryAddSingleton<CbosApplicationContext>();
        services.TryAddSingleton<IApplicationModeNavigator, ApplicationModeNavigator>();
        services.TryAddScoped<Restaurant.Services.ITerminalResolutionService, Restaurant.Services.TerminalResolutionService>();
        services.TryAddScoped<Restaurant.Services.IPosEntryGateCoordinator, Restaurant.Services.PosEntryGateCoordinator>();
        services.TryAddSingleton<Restaurant.Services.IActiveOrderCheckpointStore, Restaurant.Services.ActiveOrderCheckpointStore>();
        services.TryAddSingleton<Restaurant.Services.IContinuityCoordinator, Restaurant.Services.ContinuityCoordinator>();
        services.TryAddTransient<Restaurant.OperationsHealthForm>();

        services.TryAddSingleton<IDatabaseSchemaCompatibilityValidator, DatabaseSchemaCompatibilityValidator>();
        services.TryAddSingleton<IDatabaseProvisioningService, DatabaseProvisioningService>();
        services.TryAddSingleton<IDatabaseBackupService, DatabaseBackupService>();
        services.AddHostedService<ScheduledBackupHostedService>();
        services.TryAddSingleton<IFirstAdminProvisioningService, FirstAdminProvisioningService>();
        services.TryAddTransient<FirstAdminProvisioningService>();
        services.TryAddSingleton<IInitialMasterDataProvisioningService, InitialMasterDataProvisioningService>();
        services.TryAddTransient<InitialMasterDataProvisioningService>();
        services.TryAddSingleton<ICommissioningStateService, CommissioningStateService>();
        services.TryAddTransient<CommissioningStateService>();
        services.TryAddSingleton<ICommissioningBootstrapFactory, CommissioningBootstrapFactory>();
        services.TryAddTransient<CommissioningBootstrapFactory>();
        services.TryAddSingleton<ICommissioningProvisioningCoordinator, CommissioningProvisioningCoordinator>();
        services.TryAddTransient<CommissioningProvisioningCoordinator>();
        services.TryAddTransient<FirstRunWizardForm>();

        services.TryAddTransient<MainForm>();
        services.TryAddSingleton<IWorkspaceHost>(sp => new NavigatorWorkspaceHostProxy(sp));
        services.TryAddSingleton<INavigationService, NavigationService>();
        services.TryAddScoped<NavigationMenuBuilder>();

        services.TryAddSingleton<INotificationService, NotificationService>();
        services.TryAddSingleton<IRecentItemsService, RecentItemsService>();
        services.TryAddSingleton<IMenuItemsChangeNotifier, MenuItemsChangeNotifier>();

        services.AddSingleton<IStartupTask, ThemeInitializationStartupTask>();
        services.AddSingleton<IStartupTask, LanguageInitializationStartupTask>();
        services.AddScoped<IStartupTask, Clovent.Desktop.Security.ProductionPermissionCatalogSynchronizationStartupTask>();
        services.AddScoped<IStartupTask, DevelopmentUserSeedStartupTask>();
        services.AddScoped<IStartupTask, DevelopmentAuthorizationSeedStartupTask>();
        services.AddScoped<IStartupTask, DevelopmentMasterDataSeedStartupTask>();
        services.AddScoped<IStartupTask, DevelopmentCatalogSeedStartupTask>();
        services.AddScoped<IStartupTask, DevelopmentRestaurantSeedStartupTask>();
        services.AddScoped<DevelopmentRestaurantReportingSeedStartupTask>();
        services.AddScoped<IStartupTask>(sp => sp.GetRequiredService<DevelopmentRestaurantReportingSeedStartupTask>());
        services.AddScoped<DevelopmentRestaurantReportingSeedPhase2StartupTask>();
        services.AddScoped<IStartupTask>(sp => sp.GetRequiredService<DevelopmentRestaurantReportingSeedPhase2StartupTask>());
        services.AddScoped<IStartupTask, TableOccupancyReconciliationStartupTask>();
        services.AddScoped<IStartupTask, WorldCurrencySeedStartupTask>();
        services.AddScoped<IStartupTask, WorldTimeZoneSeedStartupTask>();
        services.AddScoped<IStartupTask, WorldLanguageSeedStartupTask>();

        services.TryAddScoped<Clovent.Restaurant.Application.OrderLines.Commands.ILineChangeOperator, Clovent.Desktop.Authorization.LineChangeOperator>();
        services.TryAddSingleton<ICurrentSession, CurrentSession>();
        services.TryAddScoped<Clovent.Restaurant.Application.Shifts.Services.IDrawerAccess, Clovent.Desktop.Restaurant.Shifts.DrawerAccess>();
        services.TryAddScoped<Clovent.Restaurant.Application.PaymentMethods.IPaymentMethodManagementAccess,
            Clovent.Desktop.Forms.Restaurant.Setup.PaymentMethodManagementAccess>();
        services.TryAddScoped<RestaurantExecutionScope>();
        // The trusted scope must enclose both the handler and its unit-of-work commit.
        services.Insert(0, ServiceDescriptor.Scoped(typeof(MediatR.IPipelineBehavior<,>),
            typeof(RestaurantExecutionScopeBehavior<,>)));
        services.Insert(1, ServiceDescriptor.Scoped(typeof(MediatR.IPipelineBehavior<,>),
            typeof(CommandAuthorizationBehavior<,>)));
        services.TryAddScoped<IIdentityUserService, IdentityUserServiceAdapter>();

        // Milestone 9 ("Authentication Integration") replaces the
        // Milestone 8 placeholder with the real implementation.
        // LoginForm itself did not change.
        services.TryAddSingleton<ILoginService, LoginService>();
        services.TryAddTransient<LoginForm>();

        // Manager authorization for privileged POS actions (credit-limit
        // override, order void). Singleton for the same reason LoginService
        // is: it owns no state and opens its own DI scope per call.
        services.TryAddSingleton<IManagerAuthorizationService, ManagerAuthorizationService>();

        services.TryAddTransient<DashboardView>();

        // User Administration gap-closing pass - same Transient-per-navigation
        // convention as every other management screen below.
        services.TryAddTransient<UsersForm>();
        services.TryAddTransient<RolesForm>();

        // Milestone 13 ("Organization & Master Data Foundation") management
        // screens - Transient, matching DashboardView's convention: each
        // navigation creates a fresh instance, which starts its own DI scope
        // for the Scoped services it needs (IMediator, IFeatureAuthorizationPolicy).
        services.TryAddTransient<OrganizationManagementView>();
        services.TryAddTransient<CompanyManagementView>();
        services.TryAddTransient<BranchManagementView>();
        services.TryAddTransient<DepartmentManagementView>();
        services.TryAddTransient<WarehouseManagementView>();
        services.TryAddTransient<TerminalManagementView>();
        services.TryAddTransient<FiscalYearManagementView>();
        services.TryAddTransient<CurrencyManagementView>();
        services.TryAddTransient<BusinessSettingsManagementView>();

        // Milestone 14 ("Product Catalog & Inventory Foundation") management
        // screens - same Transient-per-navigation convention as Milestone 13's.
        services.TryAddTransient<ProductCategoryManagementView>();
        services.TryAddTransient<BrandManagementView>();
        services.TryAddTransient<UnitOfMeasureManagementView>();
        services.TryAddTransient<ProductsForm>();
        services.TryAddTransient<ProductVariantManagementView>();
        services.TryAddTransient<BarcodeManagementView>();
        services.TryAddTransient<ProductPriceManagementView>();
        services.TryAddTransient<WarehouseStockManagementView>();
        services.TryAddTransient<StockAdjustmentManagementView>();
        services.TryAddTransient<StockTransferManagementView>();
        services.TryAddTransient<InventoryTransactionsView>();
        services.AddInventoryReconciliationDesktop();

        // Milestone 15 ("Restaurant POS Core") management screens - same
        // Transient-per-navigation convention as Milestones 13/14's.
        services.TryAddTransient<DiningAreaManagementView>();
        services.TryAddTransient<TableManagementView>();
        services.TryAddTransient<MenuItemsForm>();
        services.TryAddTransient<RestaurantPosForm>();
        services.TryAddTransient<RestaurantPulseForm>();
        services.TryAddTransient<RunningOrdersView>();
        services.TryAddTransient<HoldOrdersView>();
        services.TryAddTransient<OrderHistoryView>();
        services.TryAddTransient<KitchenTicketViewerView>();
        services.TryAddTransient<EndOfDayReportView>();
        services.TryAddTransient<CustomersView>();
        services.TryAddTransient<CustomerReceivablesReportView>();
        services.TryAddTransient<SmartComboBuilderView>();
        services.TryAddScoped<Clovent.Restaurant.Application.SmartCombos.ISmartComboAccess, SmartComboAccess>();
        var comboOptions = configuration.GetSection("SmartCombos").Get<Clovent.Restaurant.Application.SmartCombos.SmartComboOptions>() ?? new();
        if (configuration.GetValue<bool>("SmartCombos:IncludeDevelopmentSamples") || string.Equals(configuration["Platform:EnvironmentName"], "Development", StringComparison.OrdinalIgnoreCase))
        {
            comboOptions = comboOptions with { IncludeDevelopmentSamples = true };
        }
        else
        {
            comboOptions = comboOptions with { IncludeDevelopmentSamples = false };
        }
        comboOptions.Validate();
        services.AddSingleton(comboOptions);
        services.TryAddTransient<RecommendationRulesView>();
        services.TryAddTransient<UpsellPerformanceView>();
        services.TryAddTransient<QuickOrderTemplatesView>();
        services.TryAddTransient<RestaurantSetupView>();
        services.TryAddTransient<PaymentMethodsView>();
        services.TryAddTransient<ActivityLogView>();
        services.TryAddTransient<AppearanceSettingsView>();
        services.TryAddTransient<Clovent.Desktop.Restaurant.Shifts.ShiftHistoryView>();
        services.TryAddTransient<Clovent.Desktop.Sync.BranchSyncStatusView>();
        services.TryAddTransient<Clovent.Desktop.Operations.BackgroundJobsView>();
        services.TryAddTransient<Clovent.Desktop.QuickBooks.QuickBooksSyncLogView>();
        services.TryAddTransient<Clovent.Desktop.Restaurant.Audit.CashierAuditAnalyticsControl>();
        services.TryAddTransient<TaxProfileManagementView>();
        services.TryAddTransient<TaxSummaryReportView>();
        services.TryAddTransient<RefundAuditReportView>();

        // Platform Printer Management, Hardware Routing & Peripheral Health Monitoring Subsystem
        services.TryAddTransient<PrinterSettingsForm>();
        services.TryAddTransient<Clovent.Desktop.Printing.PrinterHardwareHealthControl>();
        services.TryAddTransient<Clovent.Desktop.Printing.PrinterHardwareHealthView>();
        services.TryAddSingleton<IWindowsPrinterQueueProvider, WindowsPrinterQueueProvider>();
        services.TryAddSingleton<IPrinterConfigurationStore, WindowsPrinterConfigurationStore>();
        services.TryAddSingleton<IPrinterRouter, PrinterRouter>();
        services.TryAddSingleton<IPrinterJobTracker, DurableFilePrinterJobTracker>();
        services.TryAddSingleton<IPrintJobQuarantineStore, PrintJobQuarantineStore>();
        services.TryAddSingleton<IPrinterAdapter, WindowsSpoolerPrinterAdapter>();
        services.TryAddSingleton<PrinterManagementService>(sp =>
            new PrinterManagementService(
                sp.GetRequiredService<IWindowsPrinterQueueProvider>(),
                sp.GetRequiredService<IPrinterConfigurationStore>(),
                sp.GetRequiredService<IPrinterRouter>(),
                sp.GetRequiredService<IPrinterJobTracker>(),
                sp.GetRequiredService<IPrinterAdapter>(),
                sp.GetService<IPrintJobQuarantineStore>(),
                sp.GetService<Clovent.Platform.CircuitBreakers.ICircuitBreakerRegistry>(),
                sp.GetService<INotificationService>(),
                authorizationService: null,
                currentSession: sp.GetService<Sessions.ICurrentSession>(),
                logger: sp.GetService<Microsoft.Extensions.Logging.ILogger<PrinterManagementService>>(),
                scopeFactory: sp.GetRequiredService<IServiceScopeFactory>()));
        services.AddSingleton<Clovent.Restaurant.Application.Printing.IReceiptPrintService, DesktopReceiptPrintService>();

        return services;
    }

    private sealed class NavigatorWorkspaceHostProxy(IServiceProvider serviceProvider) : IWorkspaceHost
    {
        private MainForm? _fallbackMainForm;

        private IWorkspaceHost ResolveActiveHost()
        {
            var navigator = serviceProvider.GetService<IApplicationModeNavigator>();
            if (navigator?.CurrentWorkspaceHost is { } activeHost)
            {
                if (activeHost is not System.Windows.Forms.Control ctrl || !ctrl.IsDisposed)
                {
                    return activeHost;
                }
            }

            if (_fallbackMainForm == null || _fallbackMainForm.IsDisposed)
            {
                _fallbackMainForm = serviceProvider.GetRequiredService<MainForm>();
            }

            return _fallbackMainForm;
        }

        public void ShowDocument(string key, string caption, Func<System.Windows.Forms.Control> contentFactory, bool allowMultipleInstances = false) =>
            ResolveActiveHost().ShowDocument(key, caption, contentFactory, allowMultipleInstances);

        public void SetStatus(string text) =>
            ResolveActiveHost().SetStatus(text);
    }
}


