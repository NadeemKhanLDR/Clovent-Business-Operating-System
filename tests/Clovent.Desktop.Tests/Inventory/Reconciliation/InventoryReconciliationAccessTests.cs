using System.Collections;
using System.Reflection;
using Clovent.Catalog.Application.Variants.Dtos;
using Clovent.Catalog.Application.Variants.Queries;
using Clovent.Catalog.Variants;
using Clovent.Desktop.Inventory.Reconciliation;
using Clovent.Desktop.Navigation;
using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Inventory.Application.Adjustments.Reconciliation;
using Clovent.MasterData.Application.Warehouses.Dtos;
using Clovent.MasterData.Application.Warehouses.Queries;
using Clovent.MasterData.Warehouses;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clovent.Desktop.Tests.Inventory.Reconciliation;

public sealed class InventoryReconciliationAccessTests
{
    private sealed class FakeCurrentSession : ICurrentSession
    {
        public Guid? UserId { get; set; } = Guid.NewGuid();
        public Guid? SessionId { get; set; } = Guid.NewGuid();
        public string? DisplayName { get; set; } = "Owner";
        public bool IsAuthenticated => UserId.HasValue;
        public void SignIn(Guid userId, Guid sessionId, string displayName)
        {
            UserId = userId;
            SessionId = sessionId;
            DisplayName = displayName;
        }

        public void SignOut()
        {
            UserId = null;
            SessionId = null;
            DisplayName = null;
        }

#pragma warning disable CS0067
        public event EventHandler? Changed;
#pragma warning restore CS0067
    }

    private sealed class FakeFeaturePolicy : IFeatureAuthorizationPolicy
    {
        private readonly HashSet<string> _allowed = new(StringComparer.OrdinalIgnoreCase);
        public List<string> Checked { get; } = [];
        public bool Throw { get; set; }

        public FakeFeaturePolicy(params string[] allowed)
        {
            foreach (var code in allowed)
                _allowed.Add(code);
        }

        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default)
        {
            if (Throw)
                throw new InvalidOperationException("Feature policy failure");

            Checked.Add(featureCode);
            return Task.FromResult(_allowed.Contains(featureCode));
        }
    }

    private sealed class FakeMenuPolicy : IMenuAuthorizationPolicy
    {
        private readonly HashSet<string> _allowed = new(StringComparer.OrdinalIgnoreCase);
        public List<string> Checked { get; } = [];
        public bool Throw { get; set; }

        public FakeMenuPolicy(params string[] allowed)
        {
            foreach (var code in allowed)
                _allowed.Add(code);
        }

        public Task<bool> CanViewMenuItemAsync(Guid userId, string menuItemCode, CancellationToken cancellationToken = default)
        {
            if (Throw)
                throw new InvalidOperationException("Menu policy failure");

            Checked.Add(menuItemCode);
            return Task.FromResult(_allowed.Contains(menuItemCode));
        }
    }

    private sealed class FakeMediator : IMediator
    {
        public List<WarehouseDto> Warehouses { get; } = [];
        public List<ProductVariantDto> Variants { get; } = [];

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            if (request is ListAllWarehousesQuery)
                return Task.FromResult((TResponse)(object)Warehouses.AsReadOnly());

            if (request is ListProductVariantsQuery)
                return Task.FromResult((TResponse)(object)Variants.AsReadOnly());

            return Task.FromResult(default(TResponse)!);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => Task.CompletedTask;
        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => Task.FromResult<object?>(null);
        public Task Publish(object notification, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : INotification => Task.CompletedTask;
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class FakeWorkflow : IInventoryReconciliationWorkflow
    {
        public IReadOnlyList<WarehouseInventoryReconciliationDto> Snapshots { get; set; } = [];
        public List<(IReadOnlyCollection<Guid>? WarehouseIds, Guid? ProductVariantId, ReconciliationFilter Filter)> Queries { get; } = [];

        public Task<IReadOnlyList<WarehouseInventoryReconciliationDto>> GetReconciliationsAsync(
            IReadOnlyCollection<Guid>? warehouseIds = null,
            Guid? productVariantId = null,
            ReconciliationFilter filter = ReconciliationFilter.All,
            CancellationToken cancellationToken = default)
        {
            Queries.Add((warehouseIds, productVariantId, filter));
            return Task.FromResult(Snapshots);
        }

        public Task<IReadOnlyList<WarehouseInventoryReconciliationDto>> GetDiscrepanciesAsync(
            IReadOnlyCollection<Guid>? warehouseIds = null,
            Guid? productVariantId = null,
            CancellationToken cancellationToken = default) =>
            GetReconciliationsAsync(warehouseIds, productVariantId, ReconciliationFilter.DiscrepantOnly, cancellationToken);

        public Task<ReconciliationAuditRecordDto> ApplyOwnerConfirmedAdjustmentAsync(
            Guid warehouseId,
            Guid productVariantId,
            decimal signedDelta,
            Guid reconciliationKey,
            string reason,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Not expected in view load tests.");
    }

    private sealed class FakeServiceProvider : IServiceProvider
    {
        private readonly Dictionary<Type, object> _services = [];
        public void Register<T>(T service) where T : class => _services[typeof(T)] = service;
        public object? GetService(Type serviceType) => _services.TryGetValue(serviceType, out var service) ? service : null;
    }

    private sealed class FakeServiceScope(IServiceProvider serviceProvider) : IServiceScope
    {
        public IServiceProvider ServiceProvider { get; } = serviceProvider;
        public void Dispose() { }
    }

    private sealed class FakeServiceScopeFactory(IServiceProvider serviceProvider) : IServiceScopeFactory
    {
        public IServiceScope CreateScope() => new FakeServiceScope(serviceProvider);
    }

    private static readonly Guid StockedWarehouseId = Guid.Parse("64547613-F722-438F-915C-D7C3FC2FA732");
    private static readonly Guid LedgerOnlyWarehouseId = Guid.Parse("45D4283A-D088-49FE-B255-075E9516E29A");
    private static readonly Guid VariantId = Guid.Parse("01CEBD6D-C36B-4C0A-9BC6-0AA9B5F3A9ED");

    private sealed class ViewHarness : IDisposable
    {
        public required InventoryReconciliationView View { get; init; }
        public required FakeCurrentSession Session { get; init; }
        public required FakeFeaturePolicy FeaturePolicy { get; init; }
        public required FakeMenuPolicy MenuPolicy { get; init; }
        public required FakeMediator Mediator { get; init; }
        public required FakeWorkflow Workflow { get; init; }
        public required InventoryReconciliationHistoryStore HistoryStore { get; init; }

        public void Dispose() => View.Dispose();
    }

    private static ViewHarness CreateView(
        bool allowViewFeature = true,
        bool allowAdjustFeature = true,
        bool includeMenuPolicy = true,
        bool allowMenu = true,
        Action<FakeWorkflow>? configureWorkflow = null,
        Action<InventoryReconciliationHistoryStore>? configureHistory = null)
    {
        var session = new FakeCurrentSession();
        var featurePolicy = new FakeFeaturePolicy(
            allowViewFeature ? InventoryReconciliationPermissions.ViewFeatureCode : "other.feature",
            allowAdjustFeature ? InventoryReconciliationPermissions.AdjustFeatureCode : "other.adjust");
        var menuPolicy = new FakeMenuPolicy(allowMenu ? InventoryReconciliationPermissions.MenuKey : "othermenu");
        var mediator = new FakeMediator();
        var workflow = new FakeWorkflow();
        var historyStore = new InventoryReconciliationHistoryStore();
        configureWorkflow?.Invoke(workflow);
        configureHistory?.Invoke(historyStore);

        mediator.Warehouses.Add(new WarehouseDto(StockedWarehouseId, Guid.NewGuid(), "Main Warehouse", "MAIN", "Active", DateTimeOffset.UtcNow));
        mediator.Warehouses.Add(new WarehouseDto(LedgerOnlyWarehouseId, Guid.NewGuid(), "Ledger Only Warehouse", "LOW", "Active", DateTimeOffset.UtcNow));
        mediator.Variants.Add(new ProductVariantDto(
            VariantId,
            Guid.NewGuid(),
            "Standard",
            "NAAN-STD",
            Guid.NewGuid(),
            "Active",
            1,
            DateTimeOffset.UtcNow,
            null,
            "Active",
            true,
            "Prepared",
            "Naan"));

        var provider = new FakeServiceProvider();
        provider.Register<IMediator>(mediator);
        provider.Register<IFeatureAuthorizationPolicy>(featurePolicy);
        if (includeMenuPolicy)
            provider.Register<IMenuAuthorizationPolicy>(menuPolicy);
        provider.Register<IInventoryReconciliationWorkflow>(workflow);
        provider.Register<IInventoryReconciliationHistoryStore>(historyStore);

        var view = new InventoryReconciliationView(new FakeServiceScopeFactory(provider), session);
        return new ViewHarness
        {
            View = view,
            Session = session,
            FeaturePolicy = featurePolicy,
            MenuPolicy = menuPolicy,
            Mediator = mediator,
            Workflow = workflow,
            HistoryStore = historyStore
        };
    }

    private static T GetField<T>(object target, string fieldName)
    {
        var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        return Assert.IsType<T>(field.GetValue(target));
    }

    private static List<T> ReadGridRows<T>(GridControl grid) =>
        Assert.IsAssignableFrom<IEnumerable>(grid.DataSource).Cast<T>().ToList();

    private static void SeedAudit(InventoryReconciliationHistoryStore store)
    {
        var before = new WarehouseInventoryReconciliationDto(
            new WarehouseId(LedgerOnlyWarehouseId),
            new ProductVariantId(VariantId),
            QuantityOnHand: 0m,
            RawLedgerSum: 15m,
            Variance: -15m,
            LegacyUnqualifiedAdjustmentCount: 0,
            TransactionCount: 1);
        var after = before with { RawLedgerSum = 12m, Variance = -12m, TransactionCount = 2 };
        var key = Guid.Parse("11111111-2222-3333-4444-555555555555");
        store.Add(new ReconciliationAuditRecordDto(
            key,
            new WarehouseId(LedgerOnlyWarehouseId),
            new ProductVariantId(VariantId),
            new DateTimeOffset(2026, 12, 28, 10, 30, 0, TimeSpan.Zero),
            "Owner-confirmed count",
            before,
            after,
            new ReconciliationAdjustmentResultDto(
                WasApplied: true,
                DuplicatePrevented: false,
                TransactionId: Guid.NewGuid(),
                ReferenceType: InventoryReconciliationCalculator.ReconciliationDecreaseReferenceType,
                ReferenceId: key,
                SignedDelta: -3m)));
    }

    [Fact]
    public void PermissionConstants_MatchCatalogCodes()
    {
        Assert.Equal("inventoryreconciliation", InventoryReconciliationPermissions.MenuKey);
        Assert.Equal("menu.inventoryreconciliation", InventoryReconciliationPermissions.MenuPermission);
        Assert.Equal("inventoryreconciliation.view", InventoryReconciliationPermissions.ViewFeatureCode);
        Assert.Equal("inventoryreconciliation.adjust", InventoryReconciliationPermissions.AdjustFeatureCode);
        Assert.Equal("feature.inventoryreconciliation.view", InventoryReconciliationPermissions.ViewPermissionCode);
        Assert.Equal("feature.inventoryreconciliation.adjust", InventoryReconciliationPermissions.AdjustPermissionCode);
    }

    [Fact]
    public void NavigationMetadata_MatchesRequiredBackOfficeEntry()
    {
        var item = InventoryReconciliationNavigation.MenuItem;

        Assert.Equal("inventoryreconciliation", item.Key);
        Assert.Equal("Inventory Reconciliation", item.Caption);
        Assert.Equal(NavigationPage.Inventory, item.RibbonPage);
        Assert.Equal("Movements", item.RibbonGroup);
        Assert.Equal("devav/actions/edit.svg", item.IconUri);
        Assert.Equal("menu.inventoryreconciliation", item.Permission);
        Assert.Equal(350, item.Order);
        Assert.False(item.IsPrimaryAction);
        Assert.False(string.IsNullOrWhiteSpace(item.Description));
        Assert.Equal("inventoryreconciliation", InventoryReconciliationNavigation.NavigationKey);
    }

    [Fact]
    public void DiRegistration_IsIdempotent_WithExpectedLifetimes()
    {
        var services = new ServiceCollection();

        services.AddInventoryReconciliationDesktop();
        services.AddInventoryReconciliationDesktop();

        var workflow = Assert.Single(services, d => d.ServiceType == typeof(IInventoryReconciliationWorkflow));
        Assert.Equal(ServiceLifetime.Scoped, workflow.Lifetime);
        Assert.Equal(typeof(InventoryReconciliationWorkflow), workflow.ImplementationType);

        var history = Assert.Single(services, d => d.ServiceType == typeof(IInventoryReconciliationHistoryStore));
        Assert.Equal(ServiceLifetime.Singleton, history.Lifetime);
        Assert.Equal(typeof(InventoryReconciliationHistoryStore), history.ImplementationType);

        var view = Assert.Single(services, d => d.ServiceType == typeof(InventoryReconciliationView));
        Assert.Equal(ServiceLifetime.Transient, view.Lifetime);
    }

    [Fact]
    public async Task Access_FailsClosed_WhenSessionMissing()
    {
        var session = new FakeCurrentSession { UserId = null };
        var menu = new FakeMenuPolicy(InventoryReconciliationPermissions.MenuKey);
        var feature = new FakeFeaturePolicy(InventoryReconciliationPermissions.ViewFeatureCode, InventoryReconciliationPermissions.AdjustFeatureCode);
        var access = new InventoryReconciliationAccess(session, menu, feature);

        Assert.False(await access.CanViewAsync());
        Assert.False(await access.CanAdjustAsync());
        Assert.Empty(menu.Checked);
        Assert.Empty(feature.Checked);
    }

    [Fact]
    public async Task Access_FailsClosed_WhenMenuPolicyMissingOrDenied()
    {
        var session = new FakeCurrentSession();
        var feature = new FakeFeaturePolicy(InventoryReconciliationPermissions.ViewFeatureCode);

        var missingPolicy = new InventoryReconciliationAccess(session, menuPolicy: null, feature);
        Assert.False(await missingPolicy.CanViewAsync());

        var deniedMenu = new FakeMenuPolicy("othermenu");
        var denied = new InventoryReconciliationAccess(session, deniedMenu, feature);
        Assert.False(await denied.CanViewAsync());
        Assert.Equal([InventoryReconciliationPermissions.MenuKey], deniedMenu.Checked);
        Assert.Empty(feature.Checked);
    }

    [Fact]
    public async Task Access_FailsClosed_WhenViewOrAdjustFeatureDeniedOrPolicyThrows()
    {
        var session = new FakeCurrentSession();
        var menu = new FakeMenuPolicy(InventoryReconciliationPermissions.MenuKey);
        var feature = new FakeFeaturePolicy("other.feature", "other.adjust");
        var access = new InventoryReconciliationAccess(session, menu, feature);

        Assert.False(await access.CanViewAsync());
        Assert.Equal([InventoryReconciliationPermissions.ViewFeatureCode], feature.Checked);
        Assert.False(await access.CanAdjustAsync());
        Assert.Contains(InventoryReconciliationPermissions.AdjustFeatureCode, feature.Checked);

        var throwingFeature = new FakeFeaturePolicy(InventoryReconciliationPermissions.ViewFeatureCode) { Throw = true };
        Assert.False(await new InventoryReconciliationAccess(session, new FakeMenuPolicy(InventoryReconciliationPermissions.MenuKey), throwingFeature).CanViewAsync());
        Assert.False(await new InventoryReconciliationAccess(session, new FakeMenuPolicy(InventoryReconciliationPermissions.MenuKey), throwingFeature).CanAdjustAsync());

        var throwingMenu = new FakeMenuPolicy(InventoryReconciliationPermissions.MenuKey) { Throw = true };
        Assert.False(await new InventoryReconciliationAccess(session, throwingMenu, new FakeFeaturePolicy(InventoryReconciliationPermissions.ViewFeatureCode)).CanViewAsync());
    }

    [Fact]
    public async Task Access_AllowsViewOnlyWhenMenuAndViewFeaturePermitted()
    {
        var session = new FakeCurrentSession();
        var menu = new FakeMenuPolicy(InventoryReconciliationPermissions.MenuKey);
        var feature = new FakeFeaturePolicy(InventoryReconciliationPermissions.ViewFeatureCode);
        var access = new InventoryReconciliationAccess(session, menu, feature);

        Assert.True(await access.CanViewAsync());
        Assert.False(await access.CanAdjustAsync());
        Assert.Equal([InventoryReconciliationPermissions.MenuKey], menu.Checked);
        Assert.Contains(InventoryReconciliationPermissions.ViewFeatureCode, feature.Checked);
        Assert.Contains(InventoryReconciliationPermissions.AdjustFeatureCode, feature.Checked);
    }

    [Fact]
    public async Task View_DesignerSafety_AndDeniedAccess_HidesApplyAndSkipsWorkflow()
    {
        var harness = CreateView(allowViewFeature: false, allowAdjustFeature: true, allowMenu: true);
        using (harness)
        {
            Assert.NotNull(harness.View);
            Assert.True(harness.View.Controls.Count > 0);

            await harness.View.InitializeAsync();

            var applyButton = GetField<SimpleButton>(harness.View, "_applyButton");
            var statusLabel = GetField<LabelControl>(harness.View, "_statusLabel");
            var grid = GetField<GridControl>(harness.View, "_gridControl");

            Assert.False(applyButton.Visible);
            Assert.False(applyButton.Enabled);
            Assert.Contains("denied", statusLabel.Text, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(harness.Workflow.Queries);
            Assert.NotNull(grid.DataSource);
            Assert.Empty(ReadGridRows<InventoryReconciliationRow>(grid));
        }
    }

    [Fact]
    public async Task View_MissingMenuPolicy_FailsClosed()
    {
        var harness = CreateView(includeMenuPolicy: false);
        using (harness)
        {
            await harness.View.InitializeAsync();

            var applyButton = GetField<SimpleButton>(harness.View, "_applyButton");
            Assert.False(applyButton.Visible);
            Assert.Empty(harness.Workflow.Queries);
        }
    }

    [Fact]
    public async Task View_ViewOnlyPermission_HidesApply_AndPassesAllExplicitWarehouseIdsIncludingLedgerOnly()
    {
        var stockedWarehouseId = new WarehouseId(StockedWarehouseId);
        var ledgerOnlyWarehouseId = new WarehouseId(LedgerOnlyWarehouseId);
        var variantId = new ProductVariantId(VariantId);

        var harness = CreateView(
            allowViewFeature: true,
            allowAdjustFeature: false,
            allowMenu: true,
            configureWorkflow: workflow =>
            {
                workflow.Snapshots =
                [
                    new WarehouseInventoryReconciliationDto(stockedWarehouseId, variantId, 8m, 8m, 0m, 0, 1),
                    new WarehouseInventoryReconciliationDto(ledgerOnlyWarehouseId, variantId, 0m, 15m, -15m, 0, 1),
                ];
            });
        using (harness)
        {
            await harness.View.InitializeAsync();

            var query = Assert.Single(harness.Workflow.Queries);
            Assert.NotNull(query.WarehouseIds);
            Assert.Equal(2, query.WarehouseIds!.Count);
            Assert.Contains(StockedWarehouseId, query.WarehouseIds);
            Assert.Contains(LedgerOnlyWarehouseId, query.WarehouseIds);
            Assert.Equal(ReconciliationFilter.All, query.Filter);

            var applyButton = GetField<SimpleButton>(harness.View, "_applyButton");
            var grid = GetField<GridControl>(harness.View, "_gridControl");
            var statusLabel = GetField<LabelControl>(harness.View, "_statusLabel");

            Assert.False(applyButton.Visible);
            Assert.False(applyButton.Enabled);
            Assert.Contains("2 of 2", statusLabel.Text, StringComparison.Ordinal);
            Assert.Equal(2, ReadGridRows<InventoryReconciliationRow>(grid).Count);
        }
    }

    [Fact]
    public async Task View_ViewAndAdjustPermission_LoadsBeforeAfterHistoryRows()
    {
        var harness = CreateView(
            allowViewFeature: true,
            allowAdjustFeature: true,
            allowMenu: true,
            configureWorkflow: workflow =>
            {
                workflow.Snapshots =
                [
                    new WarehouseInventoryReconciliationDto(
                        new WarehouseId(LedgerOnlyWarehouseId),
                        new ProductVariantId(VariantId),
                        0m,
                        12m,
                        -12m,
                        0,
                        2),
                ];
            },
            configureHistory: SeedAudit);
        using (harness)
        {
            await harness.View.InitializeAsync();

            var historyGrid = GetField<GridControl>(harness.View, "_historyGridControl");
            var historyRows = ReadGridRows<InventoryReconciliationHistoryRow>(historyGrid);

            var row = Assert.Single(historyRows);
            Assert.Equal("Ledger Only Warehouse", row.WarehouseName);
            Assert.Equal("NAAN-STD", row.Sku);
            Assert.Equal("Naan", row.ProductName);
            Assert.Equal(15m, row.BeforeRawLedgerSum);
            Assert.Equal(-3m, row.AppliedDelta);
            Assert.Equal(12m, row.AfterRawLedgerSum);
            Assert.Equal(-12m, row.AfterVariance);
            Assert.Equal("Applied", row.Result);
            Assert.Equal("Owner-confirmed count", row.Reason);

            var applyButton = GetField<SimpleButton>(harness.View, "_applyButton");
            Assert.True(applyButton.Visible);
        }
    }
}
