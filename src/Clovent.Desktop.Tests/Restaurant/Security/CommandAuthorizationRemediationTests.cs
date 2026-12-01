using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Catalog.Categories;
using Clovent.Catalog.Infrastructure.Persistence;
using Clovent.Catalog.Infrastructure.Repositories;
using Clovent.Catalog.Prices;
using Clovent.Catalog.Products;
using Clovent.Catalog.Products.ValueObjects;
using Clovent.Catalog.Shared.ValueObjects;
using Clovent.Catalog.TaxProfiles;
using Clovent.Catalog.UnitsOfMeasure;
using Clovent.Catalog.UnitsOfMeasure.ValueObjects;
using Clovent.Catalog.Variants;
using Clovent.Catalog.Variants.ValueObjects;
using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Branches;
using Clovent.Identity.Branches.ValueObjects;
using Clovent.Identity.Companies;
using Clovent.Identity.Companies.ValueObjects;
using Clovent.Identity.Infrastructure.Caching;
using Clovent.Identity.Infrastructure.Persistence;
using Clovent.Identity.Infrastructure.Repositories;
using Clovent.Identity.Organizations;
using Clovent.Identity.Organizations.ValueObjects;
using Clovent.Identity.Permissions;
using Clovent.Identity.Permissions.ValueObjects;
using Clovent.Identity.Roles;
using Clovent.Identity.Roles.ValueObjects;
using Clovent.Identity.Users;
using Clovent.Identity.Users.ValueObjects;
using Clovent.Inventory.Adjustments;
using Clovent.Inventory.Application.Adjustments.Commands;
using Clovent.Inventory.Application.WarehouseStocks.Commands;
using Clovent.Inventory.Infrastructure.Persistence;
using Clovent.Inventory.Infrastructure.Repositories;
using Clovent.Inventory.Transactions;
using Clovent.Inventory.WarehouseStocks;
using Clovent.MasterData.Currencies;
using Clovent.MasterData.Infrastructure.Persistence;
using Clovent.MasterData.Infrastructure.Repositories;
using Clovent.MasterData.Shared.ValueObjects;
using Clovent.MasterData.Warehouses;
using Clovent.MasterData.Warehouses.ValueObjects;
using Clovent.Platform.Execution;
using Clovent.Restaurant;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.DayClose.Commands;
using Clovent.Restaurant.Application.Discounts.Commands;
using Clovent.Restaurant.Application.OrderLines.Commands;
using Clovent.Restaurant.Application.Orders.Commands;
using Clovent.Restaurant.Application.Security;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.DayClose;
using Clovent.Restaurant.DiningAreas;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.Infrastructure.Persistence;
using Clovent.Restaurant.Infrastructure.Repositories;
using Clovent.Restaurant.KitchenTickets;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Refunds;
using Clovent.Restaurant.Sales;
using Clovent.Restaurant.ServiceCharges;
using Clovent.Restaurant.Shifts;
using Clovent.Restaurant.Tables;
using MediatR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Security;

/// <summary>
/// TASK-37B (P0): Verifies application-layer authorization and tenant/branch scope enforcement
/// for ApplyDiscountToOrderCommand, VoidOrderCommand, CloseBusinessDayCommand, and ApplyStockAdjustmentCommand
/// even when invoked directly via MediatR outside the WinForms UI.
/// </summary>
public sealed class CommandAuthorizationRemediationTests
{
    private sealed class SqliteDateTimeOffsetCustomizer(ModelCustomizerDependencies dependencies) : ModelCustomizer(dependencies)
    {
        public override void Customize(ModelBuilder modelBuilder, DbContext context)
        {
            base.Customize(modelBuilder, context);
            foreach (var entity in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entity.GetProperties())
                {
                    if (property.ClrType == typeof(DateTimeOffset))
                    {
                        property.SetValueConverter(new ValueConverter<DateTimeOffset, long>(
                            v => v.UtcTicks,
                            v => new DateTimeOffset(v, TimeSpan.Zero)));
                    }
                    else if (property.ClrType == typeof(DateTimeOffset?))
                    {
                        property.SetValueConverter(new ValueConverter<DateTimeOffset?, long?>(
                            v => v.HasValue ? v.Value.UtcTicks : null,
                            v => v.HasValue ? new DateTimeOffset(v.Value, TimeSpan.Zero) : null));
                    }
                }
            }
        }
    }

    private sealed class TestExecutionContext(Guid? userId, Guid orgId, Guid companyId, Guid branchId) : IExecutionContext
    {
        public Guid? UserId => userId;
        public Guid? TenantId => null;
        public Guid? OrganizationId => orgId;
        public Guid? CompanyId => companyId;
        public Guid? BranchId => branchId;
        public string? Language => "en";
        public string? Currency => "PKR";
        public TimeZoneInfo? TimeZone => TimeZoneInfo.Utc;
        public System.Globalization.CultureInfo? Culture => System.Globalization.CultureInfo.InvariantCulture;
        public Guid CorrelationId { get; } = Guid.NewGuid();
        public Guid RequestId { get; } = Guid.NewGuid();
        public DateTimeOffset ExecutionTimestamp => DateTimeOffset.UtcNow;
    }

    [Fact]
    public async Task ProtectedCommands_DenyUnauthorizedOrCrossBranchCalls_AndAllowAuthorizedManagerCalls()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddDbContext<IdentityDbContext>(o => o.UseSqlite(connection));
        services.AddDbContext<MasterDataDbContext>(o => o.UseSqlite(connection));
        services.AddDbContext<CatalogDbContext>(o => o.UseSqlite(connection));
        services.AddDbContext<InventoryDbContext>(o => o.UseSqlite(connection));
        services.AddDbContext<RestaurantDbContext>(o => o.UseSqlite(connection).ReplaceService<IModelCustomizer, SqliteDateTimeOffsetCustomizer>());

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddMemoryCache();
        services.AddSingleton<IPermissionCache, MemoryPermissionCache>();
        services.AddSingleton<IAuthorizationPolicyProvider, AuthorizationPolicyProvider>();
        services.AddScoped<IAuthorizationService, AuthorizationService>();
        services.AddScoped<IFeatureAuthorizationPolicy, FeatureAuthorizationPolicy>();

        services.AddScoped<ICurrencyRepository, CurrencyRepository>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<IProductCategoryRepository, ProductCategoryRepository>();
        services.AddScoped<IUnitOfMeasureRepository, UnitOfMeasureRepository>();
        services.AddScoped<ITaxProfileRepository, TaxProfileRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductVariantRepository, ProductVariantRepository>();
        services.AddScoped<IProductPriceRepository, ProductPriceRepository>();
        services.AddScoped<Clovent.Catalog.Application.TaxProfiles.Services.ITaxProfileResolver, Clovent.Catalog.Application.TaxProfiles.Services.TaxProfileResolver>();

        services.AddScoped<IWarehouseStockRepository, WarehouseStockRepository>();
        services.AddScoped<IInventoryTransactionRepository, InventoryTransactionRepository>();
        services.AddScoped<IStockAdjustmentRepository, StockAdjustmentRepository>();

        services.AddScoped<IDiningAreaRepository, DiningAreaRepository>();
        services.AddScoped<ITableRepository, TableRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderLineRepository, OrderLineRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IPaymentMethodRepository, PaymentMethodRepository>();
        services.AddScoped<IDiscountRepository, DiscountRepository>();
        services.AddScoped<IServiceChargeRepository, ServiceChargeRepository>();
        services.AddScoped<IKitchenTicketRepository, KitchenTicketRepository>();
        services.AddScoped<IDailySalesSequenceRepository, DailySalesSequenceRepository>();
        services.AddScoped<IOrderNumberSequenceRepository, OrderNumberSequenceRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<ICustomerLedgerEntryRepository, CustomerLedgerEntryRepository>();
        services.AddScoped<ICustomerPaymentAllocationRepository, CustomerPaymentAllocationRepository>();
        services.AddScoped<IShiftRepository, ShiftRepository>();
        services.AddScoped<IRefundRepository, RefundRepository>();
        services.AddScoped<IBusinessDayCloseRepository, BusinessDayCloseRepository>();
        services.AddScoped<IActivityLogEntryRepository, ActivityLogEntryRepository>();

        services.AddSingleton<Clovent.Restaurant.Application.Shifts.Services.IBusinessDateProvider, Clovent.Restaurant.Application.Shifts.Services.BusinessDateProvider>();
        services.AddSingleton<IExecutionContextAccessor, ExecutionContextAccessor>();
        services.AddSingleton<IManagerApprovalTokenService, ManagerApprovalTokenService>();
        services.AddScoped<IOrderScopeValidator, OrderScopeValidator>();
        services.AddScoped<IFinancialCompanyScope, FinancialCompanyScope>();

        services.AddScoped<Clovent.Identity.Application.IUnitOfWork, Clovent.Identity.Infrastructure.Persistence.UnitOfWork>();
        services.AddScoped<Clovent.MasterData.Application.IUnitOfWork, Clovent.MasterData.Infrastructure.Persistence.UnitOfWork>();
        services.AddScoped<Clovent.Catalog.Application.IUnitOfWork, Clovent.Catalog.Infrastructure.Persistence.UnitOfWork>();
        services.AddScoped<Clovent.Inventory.Application.IUnitOfWork, Clovent.Inventory.Infrastructure.Persistence.UnitOfWork>();
        services.AddScoped<Clovent.Restaurant.Application.IUnitOfWork, Clovent.Restaurant.Infrastructure.Persistence.UnitOfWork>();
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(Clovent.Identity.Infrastructure.Persistence.UnitOfWorkBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(Clovent.MasterData.Infrastructure.Persistence.UnitOfWorkBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(Clovent.Catalog.Infrastructure.Persistence.UnitOfWorkBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(Clovent.Inventory.Infrastructure.Persistence.UnitOfWorkBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(Clovent.Restaurant.Infrastructure.Persistence.UnitOfWorkBehavior<,>));

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(
            typeof(AuthorizationService).Assembly,
            typeof(Clovent.MasterData.Application.DependencyInjection.ApplicationServiceCollectionExtensions).Assembly,
            typeof(Clovent.Catalog.Application.DependencyInjection.ApplicationServiceCollectionExtensions).Assembly,
            typeof(Clovent.Inventory.Application.DependencyInjection.ApplicationServiceCollectionExtensions).Assembly,
            typeof(Clovent.Restaurant.Application.DependencyInjection.ApplicationServiceCollectionExtensions).Assembly));

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;

        var restDb = sp.GetRequiredService<RestaurantDbContext>();
        var idDb = sp.GetRequiredService<IdentityDbContext>();
        var mdDb = sp.GetRequiredService<MasterDataDbContext>();
        var catDb = sp.GetRequiredService<CatalogDbContext>();
        var invDb = sp.GetRequiredService<InventoryDbContext>();

        await restDb.Database.EnsureCreatedAsync();
        await idDb.Database.ExecuteSqlRawAsync(idDb.Database.GenerateCreateScript());
        await mdDb.Database.ExecuteSqlRawAsync(mdDb.Database.GenerateCreateScript());
        await catDb.Database.ExecuteSqlRawAsync(catDb.Database.GenerateCreateScript());
        await invDb.Database.ExecuteSqlRawAsync(invDb.Database.GenerateCreateScript());

        var org = Organization.Create(OrganizationName.Create("Org"));
        var company = Company.Create(org.Id, CompanyName.Create("Co"));
        var branch1 = Branch.Create(company.Id, BranchName.Create("Branch 1"));
        var branch2 = Branch.Create(company.Id, BranchName.Create("Branch 2"));
        await idDb.Organizations.AddAsync(org);
        await idDb.Companies.AddAsync(company);
        await idDb.Branches.AddRangeAsync(branch1, branch2);

        var permCodes = new[] { "feature.pos.discount", "feature.pos.void", "feature.endofday.close", "feature.stockadjustments.apply" };
        var mgrRole = Role.Create(RoleName.Create("Manager"));
        foreach (var code in permCodes)
        {
            var perm = Permission.Create(PermissionCode.Create(code), code);
            await idDb.Permissions.AddAsync(perm);
            mgrRole.AddPermission(perm.Id);
        }
        var cashierRole = Role.Create(RoleName.Create("Cashier"));
        await idDb.Roles.AddRangeAsync(mgrRole, cashierRole);

        var manager = User.Create(Email.Create("mgr@co.pk"), UserName.Create("mgr"), DisplayName.Create("Manager"));
        manager.Activate();
        manager.AssignRole(mgrRole.Id);

        var cashier = User.Create(Email.Create("cashier@co.pk"), UserName.Create("cashier"), DisplayName.Create("Cashier"));
        cashier.Activate();
        cashier.AssignRole(cashierRole.Id);
        await idDb.Users.AddRangeAsync(manager, cashier);
        await idDb.SaveChangesAsync();

        var currency = Currency.Create(CurrencyCode.Create("PKR"), "PKR", "Rs", 2);
        var warehouse1 = Warehouse.Create(branch1.Id, WarehouseName.Create("WH1"), EntityCode.Create("WH-1"));
        await mdDb.Currencies.AddAsync(currency);
        await mdDb.Warehouses.AddAsync(warehouse1);
        await mdDb.SaveChangesAsync();

        var uom = UnitOfMeasure.Create(UnitOfMeasureCode.Create("PCS"), "Piece");
        var prod = Product.Create(ProductName.Create("Burger"), Sku.Create("BRG"), uom.Id, TaxConfiguration.None);
        var variant = ProductVariant.Create(prod.Id, VariantName.Create("Reg"), Sku.Create("BRG-REG"), uom.Id);
        var price = ProductPrice.Create(variant.Id, PriceType.Selling, 500m, currency.Id);
        await catDb.UnitsOfMeasure.AddAsync(uom);
        await catDb.Products.AddAsync(prod);
        await catDb.ProductVariants.AddAsync(variant);
        await catDb.ProductPrices.AddAsync(price);
        await catDb.SaveChangesAsync();

        var mediator = sp.GetRequiredService<IMediator>();
        var accessor = sp.GetRequiredService<IExecutionContextAccessor>();

        using var cashierScope = accessor.BeginScope(new TestExecutionContext(cashier.Id.Value, org.Id.Value, company.Id.Value, branch1.Id.Value));

        await mediator.Send(new OpenOrReceiveStockCommand(warehouse1.Id.Value, variant.Id.Value, 10m, "Init"));
        var order = await mediator.Send(new CreateOrderCommand(OrderType.TakeAway, warehouse1.Id.Value));
        await mediator.Send(new AddOrderLineCommand(order.OrderId, variant.Id.Value, 2m));
        var adj = await mediator.Send(new CreateStockAdjustmentCommand(warehouse1.Id.Value, variant.Id.Value, StockAdjustmentType.Decrease, 1m, "Waste"));

        // 1. Negative: missing authenticated identity fails closed
        using (accessor.BeginScope(new TestExecutionContext(null, org.Id.Value, company.Id.Value, branch1.Id.Value)))
        {
            await Assert.ThrowsAsync<RestaurantDomainException>(() =>
                mediator.Send(new ApplyDiscountToOrderCommand(order.OrderId, DiscountType.Percentage, 10m, "NoIdentity")));
            await Assert.ThrowsAsync<RestaurantDomainException>(() =>
                mediator.Send(new VoidOrderCommand(order.OrderId, "NoIdentity")));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new ApplyStockAdjustmentCommand(adj.StockAdjustmentId)));
        }

        // 2. Negative: cashier cannot invoke protected commands directly or forge ApprovingUserId / UserId
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            mediator.Send(new ApplyDiscountToOrderCommand(order.OrderId, DiscountType.Percentage, 10m, "Unauthorized")));
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            mediator.Send(new VoidOrderCommand(order.OrderId, "Unauthorized")));
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            mediator.Send(new CloseBusinessDayCommand(branch1.Id.Value, DateOnly.FromDateTime(DateTime.Today), cashier.Id.Value, "Cashier")));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            mediator.Send(new ApplyStockAdjustmentCommand(adj.StockAdjustmentId)));

        // Impersonation: supplying manager.Id.Value without cryptographic approval token must fail closed
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            mediator.Send(new ApplyDiscountToOrderCommand(order.OrderId, DiscountType.Percentage, 10m, "ForgedApprover", ApprovingUserId: manager.Id.Value)));
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            mediator.Send(new VoidOrderCommand(order.OrderId, "ForgedApprover", ApprovingUserId: manager.Id.Value)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            mediator.Send(new ApplyStockAdjustmentCommand(adj.StockAdjustmentId, ApprovingUserId: manager.Id.Value)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            mediator.Send(new ApplyStockAdjustmentCommand(adj.StockAdjustmentId, UserId: manager.Id.Value)));

        // 3. Negative: manager on wrong branch scope is denied with ScopeMismatchException
        using (accessor.BeginScope(new TestExecutionContext(manager.Id.Value, org.Id.Value, company.Id.Value, branch2.Id.Value)))
        {
            await Assert.ThrowsAsync<ScopeMismatchException>(() =>
                mediator.Send(new CloseBusinessDayCommand(branch1.Id.Value, DateOnly.FromDateTime(DateTime.Today), manager.Id.Value, "Manager")));
            await Assert.ThrowsAsync<ScopeMismatchException>(() =>
                mediator.Send(new ApplyStockAdjustmentCommand(adj.StockAdjustmentId, manager.Id.Value)));
        }

        // 4. Positive: cashier with valid manager approval token succeeds, and audit logs distinguish cashier & approver
        var tokenService = sp.GetRequiredService<IManagerApprovalTokenService>();
        var discToken = tokenService.IssueApprovalToken(cashier.Id.Value, manager.Id.Value, "pos.discount", order.OrderId);
        var adjToken = tokenService.IssueApprovalToken(cashier.Id.Value, manager.Id.Value, "stockadjustments.apply", adj.StockAdjustmentId);
        var voidToken = tokenService.IssueApprovalToken(cashier.Id.Value, manager.Id.Value, "pos.void", order.OrderId);

        var disc = await mediator.Send(new ApplyDiscountToOrderCommand(
            order.OrderId, DiscountType.Percentage, 10m, "Approved",
            ApprovingUserId: manager.Id.Value, UserId: cashier.Id.Value, ApprovingUserName: "Forged approver", ApprovalToken: discToken));
        Assert.Equal(10m, disc.Value);

        var appliedAdj = await mediator.Send(new ApplyStockAdjustmentCommand(
            adj.StockAdjustmentId, UserId: cashier.Id.Value, UserName: "Forged actor",
            ApprovingUserId: manager.Id.Value, ApprovingUserName: "Forged approver", ApprovalToken: adjToken));
        Assert.Equal("Applied", appliedAdj.Status);

        var voided = await mediator.Send(new VoidOrderCommand(
            order.OrderId, "Approved void",
            ApprovingUserId: manager.Id.Value, UserId: cashier.Id.Value, ApprovingUserName: "Forged approver", ApprovalToken: voidToken));
        Assert.Equal("Voided", voided.Status);

        var logs = await restDb.Set<ActivityLogEntry>().AsNoTracking().ToListAsync();
        Assert.Contains(logs, l => l.Action == "DiscountApplied" && l.PerformedBy == cashier.Id.Value.ToString() && l.Details is not null && l.Details.Contains("Approved by: Manager"));
        Assert.Contains(logs, l => l.Action == "OrderVoided" && l.PerformedBy == cashier.Id.Value.ToString() && l.Details is not null && l.Details.Contains("Approved by: Manager"));
        Assert.DoesNotContain(logs, l => l.Details?.Contains("Forged approver", StringComparison.Ordinal) == true);

        var transaction = Assert.Single(await sp.GetRequiredService<IInventoryTransactionRepository>()
            .GetByReferenceAsync(nameof(StockAdjustment), adj.StockAdjustmentId));
        Assert.EndsWith(" [AppliedBy: Cashier; ApprovedBy: Manager]", transaction.Notes);

        var closeToken = tokenService.IssueApprovalToken(cashier.Id.Value, manager.Id.Value, "endofday.close", branch1.Id.Value);
        var dayClose = await mediator.Send(new CloseBusinessDayCommand(
            branch1.Id.Value, DateOnly.FromDateTime(DateTime.Today), cashier.Id.Value, "Forged actor",
            ApprovingUserId: manager.Id.Value, ApprovingUserName: "Forged approver", ApprovalToken: closeToken));
        Assert.Equal(branch1.Id.Value, dayClose.BranchId);
        var closeLog = await restDb.Set<ActivityLogEntry>().AsNoTracking().SingleAsync(l => l.Action == "BusinessDayClosed");
        Assert.Equal("Cashier", closeLog.PerformedBy);
        Assert.EndsWith(" Approved by: Manager.", closeLog.Details);
    }

    [Fact]
    public async Task ApprovalToken_HandlerLevel_TargetOperationReuseAndPermissionInvariants_Enforced()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddDbContext<IdentityDbContext>(o => o.UseSqlite(connection));
        services.AddDbContext<MasterDataDbContext>(o => o.UseSqlite(connection));
        services.AddDbContext<CatalogDbContext>(o => o.UseSqlite(connection));
        services.AddDbContext<InventoryDbContext>(o => o.UseSqlite(connection));
        services.AddDbContext<RestaurantDbContext>(o => o.UseSqlite(connection).ReplaceService<IModelCustomizer, SqliteDateTimeOffsetCustomizer>());

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddMemoryCache();
        services.AddSingleton<IPermissionCache, MemoryPermissionCache>();
        services.AddSingleton<IAuthorizationPolicyProvider, AuthorizationPolicyProvider>();
        services.AddScoped<IAuthorizationService, AuthorizationService>();
        services.AddScoped<IFeatureAuthorizationPolicy, FeatureAuthorizationPolicy>();

        services.AddScoped<ICurrencyRepository, CurrencyRepository>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<IProductCategoryRepository, ProductCategoryRepository>();
        services.AddScoped<IUnitOfMeasureRepository, UnitOfMeasureRepository>();
        services.AddScoped<ITaxProfileRepository, TaxProfileRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductVariantRepository, ProductVariantRepository>();
        services.AddScoped<IProductPriceRepository, ProductPriceRepository>();
        services.AddScoped<Clovent.Catalog.Application.TaxProfiles.Services.ITaxProfileResolver, Clovent.Catalog.Application.TaxProfiles.Services.TaxProfileResolver>();

        services.AddScoped<IWarehouseStockRepository, WarehouseStockRepository>();
        services.AddScoped<IInventoryTransactionRepository, InventoryTransactionRepository>();
        services.AddScoped<IStockAdjustmentRepository, StockAdjustmentRepository>();

        services.AddScoped<IDiningAreaRepository, DiningAreaRepository>();
        services.AddScoped<ITableRepository, TableRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderLineRepository, OrderLineRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IPaymentMethodRepository, PaymentMethodRepository>();
        services.AddScoped<IDiscountRepository, DiscountRepository>();
        services.AddScoped<IServiceChargeRepository, ServiceChargeRepository>();
        services.AddScoped<IKitchenTicketRepository, KitchenTicketRepository>();
        services.AddScoped<IDailySalesSequenceRepository, DailySalesSequenceRepository>();
        services.AddScoped<IOrderNumberSequenceRepository, OrderNumberSequenceRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<ICustomerLedgerEntryRepository, CustomerLedgerEntryRepository>();
        services.AddScoped<ICustomerPaymentAllocationRepository, CustomerPaymentAllocationRepository>();
        services.AddScoped<IShiftRepository, ShiftRepository>();
        services.AddScoped<IRefundRepository, RefundRepository>();
        services.AddScoped<IBusinessDayCloseRepository, BusinessDayCloseRepository>();
        services.AddScoped<IActivityLogEntryRepository, ActivityLogEntryRepository>();

        services.AddSingleton<Clovent.Restaurant.Application.Shifts.Services.IBusinessDateProvider, Clovent.Restaurant.Application.Shifts.Services.BusinessDateProvider>();
        services.AddSingleton<IExecutionContextAccessor, ExecutionContextAccessor>();
        services.AddSingleton<IApprovalSigningKeyProvider, EphemeralApprovalSigningKeyProvider>();
        services.AddSingleton<IManagerApprovalTokenService, ManagerApprovalTokenService>();
        services.AddScoped<IOrderScopeValidator, OrderScopeValidator>();
        services.AddScoped<IFinancialCompanyScope, FinancialCompanyScope>();

        services.AddScoped<Clovent.Identity.Application.IUnitOfWork, Clovent.Identity.Infrastructure.Persistence.UnitOfWork>();
        services.AddScoped<Clovent.MasterData.Application.IUnitOfWork, Clovent.MasterData.Infrastructure.Persistence.UnitOfWork>();
        services.AddScoped<Clovent.Catalog.Application.IUnitOfWork, Clovent.Catalog.Infrastructure.Persistence.UnitOfWork>();
        services.AddScoped<Clovent.Inventory.Application.IUnitOfWork, Clovent.Inventory.Infrastructure.Persistence.UnitOfWork>();
        services.AddScoped<Clovent.Restaurant.Application.IUnitOfWork, Clovent.Restaurant.Infrastructure.Persistence.UnitOfWork>();
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(Clovent.Identity.Infrastructure.Persistence.UnitOfWorkBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(Clovent.MasterData.Infrastructure.Persistence.UnitOfWorkBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(Clovent.Catalog.Infrastructure.Persistence.UnitOfWorkBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(Clovent.Inventory.Infrastructure.Persistence.UnitOfWorkBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(Clovent.Restaurant.Infrastructure.Persistence.UnitOfWorkBehavior<,>));

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(
            typeof(AuthorizationService).Assembly,
            typeof(Clovent.MasterData.Application.DependencyInjection.ApplicationServiceCollectionExtensions).Assembly,
            typeof(Clovent.Catalog.Application.DependencyInjection.ApplicationServiceCollectionExtensions).Assembly,
            typeof(Clovent.Inventory.Application.DependencyInjection.ApplicationServiceCollectionExtensions).Assembly,
            typeof(Clovent.Restaurant.Application.DependencyInjection.ApplicationServiceCollectionExtensions).Assembly));

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;

        var restDb = sp.GetRequiredService<RestaurantDbContext>();
        var idDb = sp.GetRequiredService<IdentityDbContext>();
        var mdDb = sp.GetRequiredService<MasterDataDbContext>();
        var catDb = sp.GetRequiredService<CatalogDbContext>();
        var invDb = sp.GetRequiredService<InventoryDbContext>();

        await restDb.Database.EnsureCreatedAsync();
        await idDb.Database.ExecuteSqlRawAsync(idDb.Database.GenerateCreateScript());
        await mdDb.Database.ExecuteSqlRawAsync(mdDb.Database.GenerateCreateScript());
        await catDb.Database.ExecuteSqlRawAsync(catDb.Database.GenerateCreateScript());
        await invDb.Database.ExecuteSqlRawAsync(invDb.Database.GenerateCreateScript());

        var org = Organization.Create(OrganizationName.Create("Org2"));
        var company = Company.Create(org.Id, CompanyName.Create("Co2"));
        var branch1 = Branch.Create(company.Id, BranchName.Create("Branch 1"));
        await idDb.Organizations.AddAsync(org);
        await idDb.Companies.AddAsync(company);
        await idDb.Branches.AddAsync(branch1);

        var posOnlyRole = Role.Create(RoleName.Create("FloorManager"));
        foreach (var code in new[] { "feature.pos.discount", "feature.pos.void" })
        {
            var perm = Permission.Create(PermissionCode.Create(code), code);
            await idDb.Permissions.AddAsync(perm);
            posOnlyRole.AddPermission(perm.Id);
        }
        var cashierRole = Role.Create(RoleName.Create("Cashier"));
        await idDb.Roles.AddRangeAsync(posOnlyRole, cashierRole);

        var floorManager = User.Create(Email.Create("fm@co.pk"), UserName.Create("floormgr"), DisplayName.Create("Floor Manager"));
        floorManager.Activate();
        floorManager.AssignRole(posOnlyRole.Id);

        var cashier1 = User.Create(Email.Create("c1@co.pk"), UserName.Create("cashier1"), DisplayName.Create("Cashier 1"));
        cashier1.Activate();
        cashier1.AssignRole(cashierRole.Id);

        var cashier2 = User.Create(Email.Create("c2@co.pk"), UserName.Create("cashier2"), DisplayName.Create("Cashier 2"));
        cashier2.Activate();
        cashier2.AssignRole(cashierRole.Id);
        await idDb.Users.AddRangeAsync(floorManager, cashier1, cashier2);
        await idDb.SaveChangesAsync();

        var currency = Currency.Create(CurrencyCode.Create("PKR"), "PKR", "Rs", 2);
        var warehouse1 = Warehouse.Create(branch1.Id, WarehouseName.Create("WH1"), EntityCode.Create("WH-1"));
        await mdDb.Currencies.AddAsync(currency);
        await mdDb.Warehouses.AddAsync(warehouse1);
        await mdDb.SaveChangesAsync();

        var uom = UnitOfMeasure.Create(UnitOfMeasureCode.Create("PCS"), "Piece");
        var prod = Product.Create(ProductName.Create("Burger"), Sku.Create("BRG"), uom.Id, TaxConfiguration.None);
        var variant = ProductVariant.Create(prod.Id, VariantName.Create("Reg"), Sku.Create("BRG-REG"), uom.Id);
        var price = ProductPrice.Create(variant.Id, PriceType.Selling, 500m, currency.Id);
        await catDb.UnitsOfMeasure.AddAsync(uom);
        await catDb.Products.AddAsync(prod);
        await catDb.ProductVariants.AddAsync(variant);
        await catDb.ProductPrices.AddAsync(price);
        await catDb.SaveChangesAsync();

        var mediator = sp.GetRequiredService<IMediator>();
        var accessor = sp.GetRequiredService<IExecutionContextAccessor>();
        var tokenService = sp.GetRequiredService<IManagerApprovalTokenService>();

        using var c1Scope = accessor.BeginScope(new TestExecutionContext(cashier1.Id.Value, org.Id.Value, company.Id.Value, branch1.Id.Value));
        await mediator.Send(new OpenOrReceiveStockCommand(warehouse1.Id.Value, variant.Id.Value, 10m, "Init"));
        var order1 = await mediator.Send(new CreateOrderCommand(OrderType.TakeAway, warehouse1.Id.Value));
        await mediator.Send(new AddOrderLineCommand(order1.OrderId, variant.Id.Value, 2m));
        var order2 = await mediator.Send(new CreateOrderCommand(OrderType.TakeAway, warehouse1.Id.Value));
        await mediator.Send(new AddOrderLineCommand(order2.OrderId, variant.Id.Value, 2m));
        var adj = await mediator.Send(new CreateStockAdjustmentCommand(warehouse1.Id.Value, variant.Id.Value, StockAdjustmentType.Decrease, 1m, "Waste"));

        // 1. Token bound to order1 cannot authorize order2; token for pos.discount cannot authorize pos.void
        var discTokenOrder1 = tokenService.IssueApprovalToken(cashier1.Id.Value, floorManager.Id.Value, "pos.discount", order1.OrderId);
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            mediator.Send(new ApplyDiscountToOrderCommand(
                order2.OrderId, DiscountType.Percentage, 10m, "CrossOrder",
                ApprovingUserId: floorManager.Id.Value, UserId: cashier1.Id.Value, ApprovalToken: discTokenOrder1)));
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            mediator.Send(new VoidOrderCommand(
                order1.OrderId, "CrossOp",
                ApprovingUserId: floorManager.Id.Value, UserId: cashier1.Id.Value, ApprovalToken: discTokenOrder1)));

        // 2. Token issued for cashier1 cannot be transferred to cashier2
        using (accessor.BeginScope(new TestExecutionContext(cashier2.Id.Value, org.Id.Value, company.Id.Value, branch1.Id.Value)))
        {
            await Assert.ThrowsAsync<RestaurantDomainException>(() =>
                mediator.Send(new ApplyDiscountToOrderCommand(
                    order1.OrderId, DiscountType.Percentage, 10m, "WrongCashier",
                    ApprovingUserId: floorManager.Id.Value, UserId: cashier2.Id.Value, ApprovalToken: discTokenOrder1)));
        }

        // 3. Legitimate consumption succeeds once, then replay is rejected
        var appliedDisc = await mediator.Send(new ApplyDiscountToOrderCommand(
            order1.OrderId, DiscountType.Percentage, 10m, "ValidOnce",
            ApprovingUserId: floorManager.Id.Value, UserId: cashier1.Id.Value, ApprovalToken: discTokenOrder1));
        Assert.Equal(10m, appliedDisc.Value);

        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            mediator.Send(new ApplyDiscountToOrderCommand(
                order1.OrderId, DiscountType.Percentage, 5m, "Replay",
                ApprovingUserId: floorManager.Id.Value, UserId: cashier1.Id.Value, ApprovalToken: discTokenOrder1)));

        // 4. Manager without stockadjustments.apply permission cannot approve ApplyStockAdjustmentCommand even with a token
        var adjTokenWithoutPerm = tokenService.IssueApprovalToken(cashier1.Id.Value, floorManager.Id.Value, "stockadjustments.apply", adj.StockAdjustmentId);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            mediator.Send(new ApplyStockAdjustmentCommand(
                adj.StockAdjustmentId, UserId: cashier1.Id.Value,
                ApprovingUserId: floorManager.Id.Value, ApprovalToken: adjTokenWithoutPerm)));
    }
}
