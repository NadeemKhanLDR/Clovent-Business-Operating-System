using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Catalog.Categories;
using Clovent.Catalog.Categories.ValueObjects;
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
using Clovent.Desktop.Commissioning.Database;
using Clovent.Desktop.Configuration;
using Clovent.Desktop.Tests.TestSupport;
using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Execution;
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
using Clovent.Inventory.Application.Recipes.Commands;
using Clovent.Inventory.Application.Reports.Queries;
using Clovent.Inventory.Application.WarehouseStocks.Commands;
using Clovent.Inventory.Infrastructure.Persistence;
using Clovent.Inventory.Infrastructure.Recipes;
using Clovent.Inventory.Infrastructure.Repositories;
using Clovent.Inventory.Recipes;
using Clovent.Inventory.Transactions;
using Clovent.Inventory.WarehouseStocks;
using Clovent.MasterData.Currencies;
using Clovent.MasterData.Infrastructure.Persistence;
using Clovent.MasterData.Infrastructure.Repositories;
using Clovent.MasterData.Shared.ValueObjects;
using Clovent.MasterData.Terminals;
using Clovent.MasterData.Terminals.ValueObjects;
using Clovent.MasterData.Warehouses;
using Clovent.MasterData.Warehouses.ValueObjects;
using Clovent.Restaurant;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.ActivityLogs.Commands;
using Clovent.Restaurant.Application.ActivityLogs.Queries;
using Clovent.Restaurant.Application.DayClose.Commands;
using Clovent.Restaurant.Application.DayClose.Queries;
using Clovent.Restaurant.Application.Discounts.Commands;
using Clovent.Restaurant.Application.EndOfDay.Queries;
using Clovent.Restaurant.Application.KitchenTickets.Commands;
using Clovent.Restaurant.Application.OrderLines.Commands;
using Clovent.Restaurant.Application.Orders;
using Clovent.Restaurant.Application.Orders.Commands;
using Clovent.Restaurant.Application.Orders.Queries;
using Clovent.Restaurant.Application.Outbox;
using Clovent.Restaurant.Application.Outbox.Handlers;
using Clovent.Restaurant.Application.Payments.Commands;
using Clovent.Restaurant.Application.Refunds.Commands;
using Clovent.Restaurant.Application.Shifts.Commands;
using Clovent.Restaurant.Application.Shifts.Services;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.DayClose;
using Clovent.Restaurant.DiningAreas;
using Clovent.Restaurant.DiningAreas.ValueObjects;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.Infrastructure.Outbox;
using Clovent.Restaurant.Infrastructure.Persistence;
using Clovent.Restaurant.Infrastructure.Repositories;
using Clovent.Restaurant.KitchenTickets;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Outbox;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Refunds;
using Clovent.Restaurant.Sales;
using Clovent.Restaurant.ServiceCharges;
using Clovent.Restaurant.Shifts;
using Clovent.Restaurant.Tables;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;
using Xunit.Abstractions;

namespace Clovent.Desktop.Tests.Restaurant.PilotSimulation;

/// <summary>
/// TASK-37: Full-Day Restaurant Customer Acceptance &amp; Pilot Simulation.
/// Exercises a complete synthetic restaurant business day across Identity, MasterData,
/// Catalog, Inventory (with recipe explosion &amp; wastage), and Restaurant (POS, KDS,
/// split tender, discounts, refunds, shifts, day close, reporting, audit, RBAC, and SQL Server backup/restore).
/// </summary>
public sealed class FullBusinessDayPilotSimulationTests(ITestOutputHelper output)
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

    private sealed class SyntheticFinancialCompanyScope : Clovent.Restaurant.Application.Security.IFinancialCompanyScope
    {
        public Task<Guid> AuthorizeOrderAsync(Guid order, Guid? branch, CancellationToken ct, Guid? shiftId = null, Guid? organizationId = null) =>
            Task.FromResult(branch ?? Guid.Empty);
        public Task AuthorizeCollectionAsync(Guid customer, Guid? shift, CancellationToken ct) => Task.CompletedTask;
        public Task AuthorizeWarehouseAsync(Guid warehouse, CancellationToken ct) => Task.CompletedTask;
    }

    [Fact]
    public async Task SimulateFullRestaurantBusinessDay_Sqlite_EndToEndReconciliationAndRbac()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"cbos-pilot-sim-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var recipePath = Path.Combine(tempDir, "recipes.json");

        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var identityDb = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseSqlite(connection).Options);
        var masterDb = new MasterDataDbContext(new DbContextOptionsBuilder<MasterDataDbContext>().UseSqlite(connection).Options);
        var catalogDb = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>().UseSqlite(connection).Options);
        var inventoryDb = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlite(connection).Options);
        var restaurantDb = new RestaurantDbContext(
            new DbContextOptionsBuilder<RestaurantDbContext>()
                .UseSqlite(connection)
                .ReplaceService<IModelCustomizer, SqliteDateTimeOffsetCustomizer>()
                .Options);

        try
        {
            await restaurantDb.Database.EnsureCreatedAsync();
            await identityDb.Database.ExecuteSqlRawAsync(identityDb.Database.GenerateCreateScript());
            await masterDb.Database.ExecuteSqlRawAsync(masterDb.Database.GenerateCreateScript());
            await catalogDb.Database.ExecuteSqlRawAsync(catalogDb.Database.GenerateCreateScript());
            await inventoryDb.Database.ExecuteSqlRawAsync(inventoryDb.Database.GenerateCreateScript());

            var provider = BuildServiceProvider(
                o => o.UseSqlite(connection),
                o => o.UseSqlite(connection).ReplaceService<IModelCustomizer, SqliteDateTimeOffsetCustomizer>(),
                recipePath);
            await RunFullBusinessDaySimulationAsync(provider, restaurantDb, inventoryDb, output, useSequentialOutbox: true);
        }
        finally
        {
            await restaurantDb.DisposeAsync();
            await inventoryDb.DisposeAsync();
            await catalogDb.DisposeAsync();
            await masterDb.DisposeAsync();
            await identityDb.DisposeAsync();
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task SimulateFullRestaurantBusinessDay_SqlServer_WithBackupAndRestore()
    {
        var suffix = Guid.NewGuid().ToString("N")[..12];
        var sourceDb = $"CBOS_Disposable_PilotSim_{suffix}";
        var restoreDb = $"CBOS_Disposable_PilotRestore_{suffix}";
        var tempDir = Path.Combine(Path.GetTempPath(), $"cbos-pilot-sql-{suffix}");
        Directory.CreateDirectory(tempDir);
        var recipePath = Path.Combine(tempDir, "recipes.json");
        string? backupFilePath = null;

        var sourceSettings = new DatabaseConnectionSettings
        {
            Server = ".",
            Database = sourceDb,
            UseWindowsAuthentication = true,
            TrustServerCertificate = true,
            ConnectionTimeout = 30
        };
        var sourceCs = sourceSettings.BuildConnectionString();
        DatabaseIsolationGuard.EnsureIsolated(sourceCs);

        var restoreCs = new DatabaseConnectionSettings
        {
            Server = ".",
            Database = restoreDb,
            UseWindowsAuthentication = true,
            TrustServerCertificate = true,
            ConnectionTimeout = 30
        }.BuildConnectionString();
        DatabaseIsolationGuard.EnsureIsolated(restoreCs);

        var masterCs = new DatabaseConnectionSettings
        {
            Server = ".",
            Database = "master",
            UseWindowsAuthentication = true,
            TrustServerCertificate = true,
            ConnectionTimeout = 30
        }.BuildConnectionString();

        try
        {
            var provisioning = new DatabaseProvisioningService();
            var (created, createMsg) = await provisioning.CreateDatabaseAsync(sourceSettings);
            Assert.True(created, createMsg);

            await using var restaurantDb = new RestaurantDbContext(new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlServer(sourceCs).Options);
            await using var identityDb = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseSqlServer(sourceCs).Options);
            await using var masterDb = new MasterDataDbContext(new DbContextOptionsBuilder<MasterDataDbContext>().UseSqlServer(sourceCs).Options);
            await using var catalogDb = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>().UseSqlServer(sourceCs).Options);
            await using var inventoryDb = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlServer(sourceCs).Options);

            await restaurantDb.Database.EnsureCreatedAsync();
            await identityDb.Database.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
            await masterDb.Database.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
            await catalogDb.Database.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
            await inventoryDb.Database.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();

            var provider = BuildServiceProvider(
                o => o.UseSqlServer(sourceCs),
                o => o.UseSqlServer(sourceCs),
                recipePath);
            var simSummary = await RunFullBusinessDaySimulationAsync(provider, restaurantDb, inventoryDb, output, useSequentialOutbox: false);

            // Step 12: Backup & Recovery into isolated SQL Server database
            var historyStore = new BackupHistoryStore(Path.Combine(tempDir, "backup-history.json"));
            var backupService = new DatabaseBackupService(historyStore: historyStore);

            var backupResult = await backupService.CreateBackupAsync(sourceCs, targetDirectory: null);
            Assert.True(backupResult.Success, backupResult.Message);
            Assert.False(string.IsNullOrWhiteSpace(backupResult.BackupPath));
            backupFilePath = backupResult.BackupPath;

            var verifyResult = await backupService.VerifyBackupAsync(sourceCs, backupFilePath!);
            Assert.True(verifyResult.Success, verifyResult.Message);

            var restoreResult = await backupService.RestoreDatabaseAsync(restoreCs, backupFilePath!);
            Assert.True(restoreResult.Success, restoreResult.Message);

            // Verify restored database preserves financial and inventory state identically
            await using var restoredRestDb = new RestaurantDbContext(new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlServer(restoreCs).Options);
            await using var restoredInvDb = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlServer(restoreCs).Options);

            var restoredOrders = await restoredRestDb.Orders.CountAsync();
            var restoredPayments = await restoredRestDb.Payments.CountAsync();
            var restoredRefunds = await restoredRestDb.Refunds.CountAsync();
            var restoredDayCloses = await restoredRestDb.BusinessDayCloses.CountAsync();
            var restoredChickenStock = await restoredInvDb.WarehouseStocks
                .SingleAsync(s => s.ProductVariantId == new ProductVariantId(simSummary.ChickenVariantId));

            Assert.Equal(4, restoredOrders);
            Assert.Equal(5, restoredPayments);
            Assert.Equal(2, restoredRefunds);
            Assert.Equal(1, restoredDayCloses);
            Assert.Equal(simSummary.ExpectedRemainingChickenKg, restoredChickenStock.QuantityOnHand);

            output.WriteLine($"[SQL SERVER BACKUP/RESTORE] Verified & restored to {restoreDb}: Orders={restoredOrders}, Payments={restoredPayments}, Refunds={restoredRefunds}, DayCloses={restoredDayCloses}, ChickenStock={restoredChickenStock.QuantityOnHand}kg");
        }
        finally
        {
            await DropDatabaseIfExistsAsync(masterCs, sourceDb);
            await DropDatabaseIfExistsAsync(masterCs, restoreDb);
            if (!string.IsNullOrWhiteSpace(backupFilePath) && File.Exists(backupFilePath))
            {
                try { File.Delete(backupFilePath); } catch { /* best-effort */ }
            }
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, recursive: true); } catch { /* best-effort */ }
            }
        }
    }

    private sealed record SimulationResult(Guid ChickenVariantId, decimal ExpectedRemainingChickenKg);

    private static async Task<SimulationResult> RunFullBusinessDaySimulationAsync(
        IServiceProvider provider,
        RestaurantDbContext restaurantDb,
        InventoryDbContext inventoryDb,
        ITestOutputHelper output,
        bool useSequentialOutbox)
    {
        using var setupScope = provider.CreateScope();
        var identityDb = setupScope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var masterDb = setupScope.ServiceProvider.GetRequiredService<MasterDataDbContext>();
        var catalogDb = setupScope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var mediator = provider.GetRequiredService<IMediator>();
        var authService = provider.GetRequiredService<IAuthorizationService>();
        var featurePolicy = provider.GetRequiredService<IFeatureAuthorizationPolicy>();
        var outboxProcessor = provider.GetRequiredService<IOutboxProcessor>();
        var today = DateOnly.FromDateTime(DateTime.Today);

        // =========================================================================================
        // 1. RESTAURANT SCENARIO SETUP (Company, Branch, Terminals, Users/Roles, Catalog, Recipes)
        // =========================================================================================
        var org = Organization.Create(OrganizationName.Create("Lahore Hospitality Group"));
        var company = Company.Create(org.Id, CompanyName.Create("Lahore Spice Kitchen Pvt Ltd"));
        var branch = Branch.Create(company.Id, BranchName.Create("Gulberg Flagship Branch"));
        await identityDb.Organizations.AddAsync(org);
        await identityDb.Companies.AddAsync(company);
        await identityDb.Branches.AddAsync(branch);

        // Seed Permissions & Roles (Manager, Cashier, Waiter, KitchenStaff)
        var permMap = new Dictionary<string, Permission>(StringComparer.OrdinalIgnoreCase);
        foreach (var code in SystemPermissionCatalog.GetAllPermissionCodes())
        {
            var perm = Permission.Create(PermissionCode.Create(code), $"Permission {code}");
            await identityDb.Permissions.AddAsync(perm);
            permMap[code] = perm;
        }

        var managerRole = Role.Create(RoleName.Create("Manager"));
        foreach (var code in SystemPermissionCatalog.GetManagerPermissionCodes().Append("feature.stockadjustments.apply"))
        {
            if (permMap.TryGetValue(code, out var p)) managerRole.AddPermission(p.Id);
        }

        var cashierRole = Role.Create(RoleName.Create("Cashier"));
        foreach (var code in new[] { "menu.pos", "menu.runningorders", "menu.shifts", "feature.pos.create", "feature.pos.additem", "feature.pos.pay", "feature.pos.complete", "feature.pos.sendtokitchen", "feature.shifts.open", "feature.shifts.close", "feature.shifts.cashmovement" })
        {
            cashierRole.AddPermission(permMap[code].Id);
        }

        var waiterRole = Role.Create(RoleName.Create("Waiter"));
        foreach (var code in new[] { "menu.pos", "menu.runningorders", "menu.tables", "feature.pos.create", "feature.pos.additem", "feature.pos.sendtokitchen", "feature.pos.notes", "feature.tables.occupy" })
        {
            waiterRole.AddPermission(permMap[code].Id);
        }

        var kitchenRole = Role.Create(RoleName.Create("KitchenStaff"));
        foreach (var code in new[] { "menu.kitchentickets", "feature.kitchentickets.start", "feature.kitchentickets.markready", "feature.kitchentickets.serve", "feature.kitchentickets.cancel" })
        {
            kitchenRole.AddPermission(permMap[code].Id);
        }

        await identityDb.Roles.AddRangeAsync(managerRole, cashierRole, waiterRole, kitchenRole);

        var managerUser = User.Create(Email.Create("ayesha@lahorespice.pk"), UserName.Create("manager1"), DisplayName.Create("Ayesha Khan"));
        managerUser.Activate();
        managerUser.AssignRole(managerRole.Id);
        managerUser.AssignCompany(company.Id);
        managerUser.AssignBranch(branch.Id);

        var cashierUser = User.Create(Email.Create("bilal@lahorespice.pk"), UserName.Create("cashier1"), DisplayName.Create("Bilal Ahmed"));
        cashierUser.Activate();
        cashierUser.AssignRole(cashierRole.Id);
        cashierUser.AssignCompany(company.Id);
        cashierUser.AssignBranch(branch.Id);

        var waiterUser = User.Create(Email.Create("hamza@lahorespice.pk"), UserName.Create("waiter1"), DisplayName.Create("Hamza Ali"));
        waiterUser.Activate();
        waiterUser.AssignRole(waiterRole.Id);
        waiterUser.AssignCompany(company.Id);
        waiterUser.AssignBranch(branch.Id);

        var chefUser = User.Create(Email.Create("tariq@lahorespice.pk"), UserName.Create("chef1"), DisplayName.Create("Chef Tariq"));
        chefUser.Activate();
        chefUser.AssignRole(kitchenRole.Id);
        chefUser.AssignCompany(company.Id);
        chefUser.AssignBranch(branch.Id);

        await identityDb.Users.AddRangeAsync(managerUser, cashierUser, waiterUser, chefUser);
        await identityDb.SaveChangesAsync();

        var executionContext = provider.GetRequiredService<IExecutionContextAccessor>();
        using var cashierScope = executionContext.BeginScope(new PlatformExecutionContext
        {
            UserId = cashierUser.Id.Value,
            OrganizationId = org.Id.Value,
            CompanyId = company.Id.Value,
            BranchId = branch.Id.Value
        });

        // MasterData: Currency, Warehouse, 2 Terminals
        var currency = Currency.Create(CurrencyCode.Create("PKR"), "Pakistani Rupee", "Rs", 2);
        var warehouse = Warehouse.Create(branch.Id, WarehouseName.Create("Main Kitchen Store"), EntityCode.Create("WH-MAIN"));
        var terminal1 = Terminal.Create(branch.Id, TerminalName.Create("Front Counter POS"), EntityCode.Create("TERM-FRONT-01"));
        var terminal2 = Terminal.Create(branch.Id, TerminalName.Create("Dining Hall POS"), EntityCode.Create("TERM-DINE-02"));
        await masterDb.Currencies.AddAsync(currency);
        await masterDb.Warehouses.AddAsync(warehouse);
        await masterDb.Terminals.AddRangeAsync(terminal1, terminal2);
        await masterDb.SaveChangesAsync();

        // Restaurant Master Data: Payment Methods, Dining Area, 3 Tables, 2 Customers
        var cashMethod = PaymentMethod.Create(PaymentMethodName.Create("Cash"));
        var cardMethod = PaymentMethod.Create(PaymentMethodName.Create("Card"));
        var onAccountMethod = PaymentMethod.Create(PaymentMethodName.Create("On Account"));
        await restaurantDb.PaymentMethods.AddRangeAsync(cashMethod, cardMethod, onAccountMethod);

        var diningArea = DiningArea.Create(branch.Id, DiningAreaName.Create("Main Dining Hall"));
        var table1 = Table.Create(diningArea.Id, EntityCode.Create("T-01"), capacity: 4);
        var table2 = Table.Create(diningArea.Id, EntityCode.Create("T-02"), capacity: 6);
        var table3 = Table.Create(diningArea.Id, EntityCode.Create("T-03"), capacity: 2);
        await restaurantDb.DiningAreas.AddAsync(diningArea);
        await restaurantDb.Tables.AddRangeAsync(table1, table2, table3);

        var corpCustomer = Customer.Create(
            EntityCode.Create("CUST-TECHHUB"),
            "TechHub Lahore",
            "+923001112233",
            "Gulberg III, Lahore",
            "ap@techhub.pk",
            openingBalance: 0m,
            creditLimit: 20_000m,
            notes: "Corporate credit account",
            isDefault: false,
            isCreditAllowed: true);
        var deliveryCustomer = Customer.Create(
            EntityCode.Create("CUST-SARA"),
            "Sara Malik",
            "+923214445566",
            "House 14, Block K, Model Town, Lahore",
            "sara@example.pk",
            openingBalance: 0m,
            creditLimit: 0m,
            notes: "Regular delivery customer",
            isDefault: false,
            isCreditAllowed: false);
        corpCustomer.AssignCompany(company.Id.Value);
        deliveryCustomer.AssignCompany(company.Id.Value);
        await restaurantDb.Customers.AddRangeAsync(corpCustomer, deliveryCustomer);
        await restaurantDb.SaveChangesAsync();

        // Catalog: Categories, UoMs, Tax Profiles, Ingredients, Menu Items, Prices
        var catMains = ProductCategory.Create(ProductCategoryName.Create("Mains"));
        var catBreads = ProductCategory.Create(ProductCategoryName.Create("Breads"));
        var catBev = ProductCategory.Create(ProductCategoryName.Create("Beverages"));
        var catIng = ProductCategory.Create(ProductCategoryName.Create("Raw Ingredients"));
        await catalogDb.ProductCategories.AddRangeAsync(catMains, catBreads, catBev, catIng);

        var uomKg = UnitOfMeasure.Create(UnitOfMeasureCode.Create("KG"), "Kilogram");
        var uomPcs = UnitOfMeasure.Create(UnitOfMeasureCode.Create("PCS"), "Piece");
        await catalogDb.UnitsOfMeasure.AddRangeAsync(uomKg, uomPcs);

        var taxExcl = TaxProfile.Create("PK-PRA-16", "PRA 16% Exclusive", "PRA", "Punjab", TaxClassification.Taxable, ItemTaxClassification.Services, 16m, TaxPricingMode.Exclusive);
        var taxIncl = TaxProfile.Create("PK-PRA-16-INC", "PRA 16% Inclusive", "PRA", "Punjab", TaxClassification.Taxable, ItemTaxClassification.Goods, 16m, TaxPricingMode.Inclusive);
        var taxExempt = TaxProfile.Create("PK-EXEMPT", "Exempt 0%", "None", "Federal", TaxClassification.Exempt, ItemTaxClassification.Goods, 0m, TaxPricingMode.Exclusive);
        await catalogDb.TaxProfiles.AddRangeAsync(taxExcl, taxIncl, taxExempt);

        // Ingredients
        var chickenProd = Product.Create(ProductName.Create("Chicken Breast"), Sku.Create("ING-CHICK"), uomKg.Id, TaxConfiguration.Create(0m, false), catIng.Id);
        var chickenVar = ProductVariant.Create(chickenProd.Id, VariantName.Create("Fresh"), Sku.Create("ING-CHICK-KG"), uomKg.Id);

        var riceProd = Product.Create(ProductName.Create("Basmati Rice"), Sku.Create("ING-RICE"), uomKg.Id, TaxConfiguration.Create(0m, false), catIng.Id);
        var riceVar = ProductVariant.Create(riceProd.Id, VariantName.Create("Super Kernel"), Sku.Create("ING-RICE-KG"), uomKg.Id);

        var cheeseProd = Product.Create(ProductName.Create("Cheddar Cheese"), Sku.Create("ING-CHEESE"), uomKg.Id, TaxConfiguration.Create(0m, false), catIng.Id);
        var cheeseVar = ProductVariant.Create(cheeseProd.Id, VariantName.Create("Shredded"), Sku.Create("ING-CHEESE-KG"), uomKg.Id);

        var flourProd = Product.Create(ProductName.Create("Wheat Flour"), Sku.Create("ING-FLOUR"), uomKg.Id, TaxConfiguration.Create(0m, false), catIng.Id);
        var flourVar = ProductVariant.Create(flourProd.Id, VariantName.Create("Fine"), Sku.Create("ING-FLOUR-KG"), uomKg.Id);

        // Menu Items
        var biryaniProd = Product.Create(ProductName.Create("Chicken Biryani"), Sku.Create("MENU-BIRYANI"), uomPcs.Id, TaxConfiguration.Create(16m, isInclusive: false, TaxClassification.Taxable, "PK-PRA-16", "PRA"), catMains.Id);
        var biryaniVar = ProductVariant.Create(biryaniProd.Id, VariantName.Create("Full Plate"), Sku.Create("MENU-BIRYANI-FULL"), uomPcs.Id);

        var naanProd = Product.Create(ProductName.Create("Roghani Naan"), Sku.Create("MENU-NAAN"), uomPcs.Id, TaxConfiguration.Create(0m, isInclusive: false, TaxClassification.Exempt, "PK-EXEMPT", "None"), catBreads.Id);
        var naanVar = ProductVariant.Create(naanProd.Id, VariantName.Create("Standard"), Sku.Create("MENU-NAAN-STD"), uomPcs.Id);

        var colaProd = Product.Create(ProductName.Create("Chilled Cola"), Sku.Create("MENU-COLA"), uomPcs.Id, TaxConfiguration.Create(16m, isInclusive: true, TaxClassification.Taxable, "PK-PRA-16-INC", "PRA"), catBev.Id);
        var colaVar = ProductVariant.Create(colaProd.Id, VariantName.Create("330ml Can"), Sku.Create("MENU-COLA-330"), uomPcs.Id);

        await catalogDb.Products.AddRangeAsync(chickenProd, riceProd, cheeseProd, flourProd, biryaniProd, naanProd, colaProd);
        await catalogDb.ProductVariants.AddRangeAsync(chickenVar, riceVar, cheeseVar, flourVar, biryaniVar, naanVar, colaVar);

        await catalogDb.ProductPrices.AddRangeAsync(
            ProductPrice.Create(chickenVar.Id, PriceType.Cost, 800m, currency.Id),
            ProductPrice.Create(riceVar.Id, PriceType.Cost, 350m, currency.Id),
            ProductPrice.Create(cheeseVar.Id, PriceType.Cost, 1800m, currency.Id),
            ProductPrice.Create(flourVar.Id, PriceType.Cost, 160m, currency.Id),
            ProductPrice.Create(colaVar.Id, PriceType.Cost, 60m, currency.Id),
            ProductPrice.Create(biryaniVar.Id, PriceType.Selling, 650m, currency.Id),
            ProductPrice.Create(naanVar.Id, PriceType.Selling, 60m, currency.Id),
            ProductPrice.Create(colaVar.Id, PriceType.Selling, 120m, currency.Id));
        await catalogDb.SaveChangesAsync();

        // Recipes (Biryani = 0.25kg Chicken + 0.20kg Rice + Modifier "Extra Cheese" -> 0.05kg Cheese; Naan = 0.12kg Flour)
        await mediator.Send(new CreateRecipeCommand(
            biryaniVar.Id.Value,
            "Chicken Biryani Recipe",
            1m,
            "PORTION",
            Ingredients:
            [
                new RecipeIngredientInput(chickenVar.Id.Value, "Chicken Breast", 0.2500m, "KG", 0m),
                new RecipeIngredientInput(riceVar.Id.Value, "Basmati Rice", 0.2000m, "KG", 0m)
            ],
            Modifiers:
            [
                new RecipeModifierInput("Extra Cheese", cheeseVar.Id.Value, "Cheddar Cheese", 0.0500m, "KG")
            ]));

        await mediator.Send(new CreateRecipeCommand(
            naanVar.Id.Value,
            "Roghani Naan Recipe",
            1m,
            "PORTION",
            Ingredients:
            [
                new RecipeIngredientInput(flourVar.Id.Value, "Wheat Flour", 0.1200m, "KG", 0m)
            ]));

        // =========================================================================================
        // STEP 1: Opening Cash & Shift Initialization
        // =========================================================================================
        const decimal openingFloat = 5_000.00m;
        var shift1 = await mediator.Send(new OpenShiftCommand(
            branch.Id.Value,
            warehouse.Id.Value,
            terminal1.Id.Value,
            cashierUser.Id.Value,
            "Bilal Ahmed",
            openingFloat,
            "Morning shift opening float"));
        Assert.Equal("Open", shift1.Status);

        // Guard: cannot open second shift on same terminal
        await Assert.ThrowsAsync<InvalidOperationException>(() => mediator.Send(new OpenShiftCommand(
            branch.Id.Value, warehouse.Id.Value, terminal1.Id.Value, waiterUser.Id.Value, "Hamza Ali", 1000m)));

        await mediator.Send(new RecordCashMovementCommand(shift1.ShiftId, CashMovementType.CashIn, 500.00m, "Change coins top-up", cashierUser.Id.Value));
        await mediator.Send(new RecordCashMovementCommand(shift1.ShiftId, CashMovementType.CashOut, 200.00m, "Ice block purchase", cashierUser.Id.Value));

        // =========================================================================================
        // STEP 2: Opening Inventory & Mid-Day Stock Receipt (Simulated Supplier Delivery)
        // =========================================================================================
        await mediator.Send(new OpenOrReceiveStockCommand(warehouse.Id.Value, chickenVar.Id.Value, 20.0000m, "Opening stock count"));
        await mediator.Send(new OpenOrReceiveStockCommand(warehouse.Id.Value, riceVar.Id.Value, 30.0000m, "Opening stock count"));
        await mediator.Send(new OpenOrReceiveStockCommand(warehouse.Id.Value, cheeseVar.Id.Value, 5.0000m, "Opening stock count"));
        await mediator.Send(new OpenOrReceiveStockCommand(warehouse.Id.Value, flourVar.Id.Value, 25.0000m, "Opening stock count"));
        await mediator.Send(new OpenOrReceiveStockCommand(warehouse.Id.Value, colaVar.Id.Value, 50.0000m, "Opening stock count"));

        // Mid-day supplier delivery (Note: CBOS has no Supplier/PO entity; recorded as stock receipt)
        await mediator.Send(new OpenOrReceiveStockCommand(warehouse.Id.Value, chickenVar.Id.Value, 10.0000m, "Supplier delivery: Fresh Poultry Co INV-8841"));

        // =========================================================================================
        // STEP 3 & 4: Dine-in, Takeaway, and Delivery Orders
        // =========================================================================================
        // Order 1 (Dine-in T-01): 2x Biryani (1 with "Extra Cheese" note), 4x Naan, 2x Cola + 10% Discount
        var order1 = await mediator.Send(new CreateOrderCommand(OrderType.DineIn, warehouse.Id.Value, table1.Id.Value));
        await mediator.Send(new AddOrderLineCommand(order1.OrderId, biryaniVar.Id.Value, 1, Notes: "Extra Cheese"));
        await mediator.Send(new AddOrderLineCommand(order1.OrderId, biryaniVar.Id.Value, 1));
        await mediator.Send(new AddOrderLineCommand(order1.OrderId, naanVar.Id.Value, 4));
        await mediator.Send(new AddOrderLineCommand(order1.OrderId, colaVar.Id.Value, 2));

        var t1Check = await restaurantDb.Tables.AsNoTracking().SingleAsync(t => t.Id == table1.Id);
        Assert.Equal(TableOccupancyStatus.Occupied, t1Check.OccupancyStatus);

        // Order 2 (Dine-in T-02, Corporate Credit): 3x Biryani, 3x Cola
        var order2 = await mediator.Send(new CreateOrderCommand(OrderType.DineIn, warehouse.Id.Value, table2.Id.Value, CustomerId: corpCustomer.Id.Value));
        await mediator.Send(new AddOrderLineCommand(order2.OrderId, biryaniVar.Id.Value, 3));
        await mediator.Send(new AddOrderLineCommand(order2.OrderId, colaVar.Id.Value, 3));

        // Order 3 (Takeaway): 1x Biryani, 2x Naan
        var order3 = await mediator.Send(new CreateOrderCommand(OrderType.TakeAway, warehouse.Id.Value));
        await mediator.Send(new AddOrderLineCommand(order3.OrderId, biryaniVar.Id.Value, 1));
        await mediator.Send(new AddOrderLineCommand(order3.OrderId, naanVar.Id.Value, 2));

        // Order 4 (Delivery): 2x Biryani, 2x Cola + Delivery Fee 150.00
        var order4 = await mediator.Send(new CreateOrderCommand(OrderType.Delivery, warehouse.Id.Value, CustomerId: deliveryCustomer.Id.Value));
        await mediator.Send(new AddOrderLineCommand(order4.OrderId, biryaniVar.Id.Value, 2));
        await mediator.Send(new AddOrderLineCommand(order4.OrderId, colaVar.Id.Value, 2));
        await mediator.Send(new UpdateDeliveryDetailsCommand(
            order4.OrderId,
            OrderSource.Phone,
            "Sara Malik",
            "+923214445566",
            "House 14, Block K, Model Town, Lahore",
            "Ring bell twice",
            DeliveryFee: 150.00m,
            RiderName: "Usman Rider",
            RiderPhone: "+923009998877",
            DeliveryStatus: DeliveryStatus.OutForDelivery));

        // =========================================================================================
        // STEP 5: Kitchen Order Processing (KDS Lifecycle)
        // =========================================================================================
        foreach (var oid in new[] { order1.OrderId, order2.OrderId, order3.OrderId, order4.OrderId })
        {
            var ticket = await mediator.Send(new SendOrderToKitchenCommand(oid));
            Assert.Equal("New", ticket.Status);
            ticket = await mediator.Send(new StartKitchenTicketCommand(ticket.KitchenTicketId));
            Assert.Equal("InProgress", ticket.Status);
            ticket = await mediator.Send(new MarkKitchenTicketReadyCommand(ticket.KitchenTicketId));
            Assert.Equal("Ready", ticket.Status);
            ticket = await mediator.Send(new ServeKitchenTicketCommand(ticket.KitchenTicketId));
            Assert.Equal("Served", ticket.Status);
        }

        // =========================================================================================
        // STEP 7 (Part A): Discounts & Manager Approval + RBAC Checks
        // =========================================================================================
        // Verify RBAC fails closed for non-manager roles
        Assert.False(await featurePolicy.CanUseFeatureAsync(cashierUser.Id.Value, "pos.refund"));
        Assert.False(await featurePolicy.CanUseFeatureAsync(cashierUser.Id.Value, "pos.void"));
        Assert.False(await featurePolicy.CanUseFeatureAsync(cashierUser.Id.Value, "endofday.close"));
        Assert.False(await featurePolicy.CanUseFeatureAsync(waiterUser.Id.Value, "pos.discount"));
        Assert.False(await featurePolicy.CanUseFeatureAsync(chefUser.Id.Value, "pos.pay"));
        Assert.True(await featurePolicy.CanUseFeatureAsync(managerUser.Id.Value, "pos.refund"));
        Assert.True(await authService.HasRoleAsync(chefUser.Id.Value, "KitchenStaff"));

        // Apply 10% manager-approved discount on Order 1 using cryptographic approval token
        var tokenService = provider.GetRequiredService<IManagerApprovalTokenService>();
        var discountToken = tokenService.IssueApprovalToken(cashierUser.Id.Value, managerUser.Id.Value, "pos.discount", order1.OrderId);
        await mediator.Send(new ApplyDiscountToOrderCommand(
            order1.OrderId,
            DiscountType.Percentage,
            10.00m,
            "VIP Guest 10% (Mgr Approved)",
            ApprovingUserId: managerUser.Id.Value,
            UserId: cashierUser.Id.Value,
            ApprovingUserName: "Ayesha Khan",
            ApprovalToken: discountToken));
        await mediator.Send(new RecordActivityCommand("DiscountApproved", $"10% discount on {order1.OrderNumber} approved by manager1", "manager1", "TERM-FRONT-01"));

        var sum1 = await mediator.Send(new GetOrderSummaryQuery(order1.OrderId));
        var sum2 = await mediator.Send(new GetOrderSummaryQuery(order2.OrderId));
        var sum3 = await mediator.Send(new GetOrderSummaryQuery(order3.OrderId));
        var sum4 = await mediator.Send(new GetOrderSummaryQuery(order4.OrderId));

        // =========================================================================================
        // STEP 6: Cash, Card, and Split Payments + Order Completion + Outbox Inventory Explosion
        // =========================================================================================
        // Order 1: Cash
        await mediator.Send(new RecordPaymentCommand(order1.OrderId, cashMethod.Id.Value, sum1.GrandTotal, ShiftId: shift1.ShiftId));
        await mediator.Send(new CompleteOrderCommand(order1.OrderId, BranchId: branch.Id.Value, TerminalId: terminal1.Id.Value));

        // Order 2: Split (Cash 1,000 + On Account remaining)
        const decimal order2CashPart = 1_000.00m;
        var order2CreditPart = sum2.GrandTotal - order2CashPart;
        await mediator.Send(new RecordPaymentCommand(order2.OrderId, cashMethod.Id.Value, order2CashPart, ShiftId: shift1.ShiftId));
        await mediator.Send(new RecordPaymentCommand(order2.OrderId, onAccountMethod.Id.Value, order2CreditPart, ShiftId: shift1.ShiftId));
        await mediator.Send(new CompleteOrderCommand(order2.OrderId, BranchId: branch.Id.Value, TerminalId: terminal1.Id.Value));

        // Order 3: Card
        await mediator.Send(new RecordPaymentCommand(order3.OrderId, cardMethod.Id.Value, sum3.GrandTotal, ShiftId: shift1.ShiftId));
        await mediator.Send(new CompleteOrderCommand(order3.OrderId, BranchId: branch.Id.Value, TerminalId: terminal1.Id.Value));

        // Order 4: Cash (includes delivery fee)
        await mediator.Send(new RecordPaymentCommand(order4.OrderId, cashMethod.Id.Value, sum4.GrandTotal, ShiftId: shift1.ShiftId));
        await mediator.Send(new CompleteOrderCommand(order4.OrderId, BranchId: branch.Id.Value, TerminalId: terminal1.Id.Value));

        // Process outbox to execute recipe-exploded inventory deductions
        await ProcessOutboxAsync(provider, outboxProcessor, useSequentialOutbox);

        // Tables T-01 and T-02 must now be Available
        Assert.Equal(TableOccupancyStatus.Available, (await restaurantDb.Tables.AsNoTracking().SingleAsync(t => t.Id == table1.Id)).OccupancyStatus);
        Assert.Equal(TableOccupancyStatus.Available, (await restaurantDb.Tables.AsNoTracking().SingleAsync(t => t.Id == table2.Id)).OccupancyStatus);

        // =========================================================================================
        // STEP 8: Partial & Full Refunds (plus unauthorized refund guard)
        // =========================================================================================
        var order1Lines = await restaurantDb.OrderLines.AsNoTracking().Where(l => l.OrderId == new OrderId(order1.OrderId)).ToListAsync();
        var order1BiryaniLine = order1Lines.First(l => l.ProductVariantId == biryaniVar.Id && string.IsNullOrWhiteSpace(l.Notes));

        // Unauthorized cashier attempt MUST fail closed
        await Assert.ThrowsAsync<RestaurantDomainException>(() => mediator.Send(new ProcessRefundCommand(
            order1.OrderId,
            [new RefundItemRequest(order1BiryaniLine.Id.Value, 1m, InventoryDisposition.Restock)],
            "Unauthorized cashier attempt",
            RefundSettlementMethod.CashPayout,
            Guid.NewGuid().ToString("N"),
            cashierUser.Id.Value,
            "Bilal Ahmed",
            BranchId: branch.Id.Value,
            ShiftId: shift1.ShiftId,
            TerminalId: terminal1.Id.Value)));

        var refundTokens = provider.GetRequiredService<IManagerApprovalTokenService>();
        ProcessRefundCommand ApproveRefund(ProcessRefundCommand command) => command with
        {
            ApprovalToken = refundTokens.IssueApprovalToken(
                cashierUser.Id.Value, managerUser.Id.Value, ProcessRefundCommand.ApprovalFeature, command.GetApprovalTarget())
        };

        // Authorized partial refund on Order 1 (1x Biryani, CashPayout, manager approved)
        var partialRefund = await mediator.Send(ApproveRefund(new ProcessRefundCommand(
            order1.OrderId,
            [new RefundItemRequest(order1BiryaniLine.Id.Value, 1m, InventoryDisposition.Restock)],
            "Customer returned extra biryani",
            RefundSettlementMethod.CashPayout,
            Guid.NewGuid().ToString("N"),
            cashierUser.Id.Value,
            "Bilal Ahmed",
            BranchId: branch.Id.Value,
            ApprovingUserId: managerUser.Id.Value,
            ApprovingUserName: "Unverified approval label",
            ShiftId: shift1.ShiftId,
            TerminalId: terminal1.Id.Value)));

        var savedRefund = await restaurantDb.Refunds.AsNoTracking().SingleAsync(r => r.Id == new RefundId(partialRefund.RefundId));
        Assert.Equal(cashierUser.Id.Value, savedRefund.CashierId);
        Assert.Equal(cashierUser.DisplayName.Value, savedRefund.CashierName);
        Assert.Equal(managerUser.Id.Value, savedRefund.ApprovedByUserId);
        Assert.Equal(managerUser.DisplayName.Value, savedRefund.ApprovedByUserName);

        // Guard: CashPayout on a Card-paid order MUST fail closed (tender-matching rule)
        var order3Lines = await restaurantDb.OrderLines.AsNoTracking().Where(l => l.OrderId == new OrderId(order3.OrderId)).ToListAsync();
        await Assert.ThrowsAsync<RestaurantDomainException>(() => mediator.Send(ApproveRefund(new ProcessRefundCommand(
            order3.OrderId,
            order3Lines.Select(l => new RefundItemRequest(l.Id.Value, l.Quantity, InventoryDisposition.Restock)).ToList(),
            "Invalid cash refund on card sale",
            RefundSettlementMethod.CashPayout,
            Guid.NewGuid().ToString("N"),
            cashierUser.Id.Value,
            "Bilal Ahmed",
            BranchId: branch.Id.Value,
            ApprovingUserId: managerUser.Id.Value,
            ShiftId: shift1.ShiftId,
            TerminalId: terminal1.Id.Value))));

        // Authorized full refund on Order 3 (Takeaway paid by Card -> ExternalCardRefund, manager approved)
        var fullRefund = await mediator.Send(ApproveRefund(new ProcessRefundCommand(
            order3.OrderId,
            order3Lines.Select(l => new RefundItemRequest(l.Id.Value, l.Quantity, InventoryDisposition.Restock)).ToList(),
            "Takeaway order cancelled at pickup",
            RefundSettlementMethod.ExternalCardRefund,
            Guid.NewGuid().ToString("N"),
            cashierUser.Id.Value,
            "Bilal Ahmed",
            BranchId: branch.Id.Value,
            ApprovingUserId: managerUser.Id.Value,
            ShiftId: shift1.ShiftId,
            TerminalId: terminal1.Id.Value,
            SettlementReference: "CARD-REF-9921")));

        // Process outbox for refund restocks
        await ProcessOutboxAsync(provider, outboxProcessor, useSequentialOutbox);

        // =========================================================================================
        // STEP 9: Wastage & Stock Adjustments (executed in fresh scope, matching UI action scope)
        // =========================================================================================
        using (var adjScope = provider.CreateScope())
        {
            var adjMediator = adjScope.ServiceProvider.GetRequiredService<IMediator>();
            var adjTokenService = adjScope.ServiceProvider.GetRequiredService<IManagerApprovalTokenService>();
            var wastageAdj = await adjMediator.Send(new CreateStockAdjustmentCommand(
                warehouse.Id.Value, chickenVar.Id.Value, StockAdjustmentType.Decrease, 1.5000m, "Kitchen wastage - spoiled chicken"));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                adjMediator.Send(new ApplyStockAdjustmentCommand(wastageAdj.StockAdjustmentId, cashierUser.Id.Value)));
            var adjToken = adjTokenService.IssueApprovalToken(cashierUser.Id.Value, managerUser.Id.Value, "stockadjustments.apply", wastageAdj.StockAdjustmentId);
            await adjMediator.Send(new ApplyStockAdjustmentCommand(
                wastageAdj.StockAdjustmentId,
                UserId: cashierUser.Id.Value,
                UserName: "Bilal Ahmed",
                ApprovingUserId: managerUser.Id.Value,
                ApprovingUserName: "Ayesha Khan",
                ApprovalToken: adjToken));

            var surplusAdj = await adjMediator.Send(new CreateStockAdjustmentCommand(
                warehouse.Id.Value, riceVar.Id.Value, StockAdjustmentType.Increase, 0.5000m, "Physical count surplus"));
            var surplusToken = adjTokenService.IssueApprovalToken(cashierUser.Id.Value, managerUser.Id.Value, "stockadjustments.apply", surplusAdj.StockAdjustmentId);
            await adjMediator.Send(new ApplyStockAdjustmentCommand(
                surplusAdj.StockAdjustmentId,
                UserId: cashierUser.Id.Value,
                UserName: "Bilal Ahmed",
                ApprovingUserId: managerUser.Id.Value,
                ApprovingUserName: "Ayesha Khan",
                ApprovalToken: surplusToken));
        }

        // =========================================================================================
        // STEP 10: Shift Closing & Day Closing
        // =========================================================================================
        // Guard: Day Close MUST fail while Shift #1 is still open
        var dayCloseGuardToken = tokenService.IssueApprovalToken(cashierUser.Id.Value, managerUser.Id.Value, "endofday.close", branch.Id.Value);
        await Assert.ThrowsAsync<InvalidOperationException>(() => mediator.Send(new CloseBusinessDayCommand(
            branch.Id.Value, today, cashierUser.Id.Value, "Bilal Ahmed",
            ApprovingUserId: managerUser.Id.Value, ApprovingUserName: "Ayesha Khan", ApprovalToken: dayCloseGuardToken)));

        var expectedCashInDrawer =
            openingFloat
            + 500.00m // CashIn
            - 200.00m // CashOut
            + sum1.GrandTotal
            + order2CashPart
            + sum4.GrandTotal
            - partialRefund.GrandTotalRefunded; // fullRefund was ExternalCardRefund, so drawer cash is unaffected

        var closedShift = await mediator.Send(new CloseShiftCommand(
            shift1.ShiftId,
            CountedCash: expectedCashInDrawer,
            Notes: "Exact drawer count"));
        Assert.Equal("Closed", closedShift.Shift.Status);
        Assert.Equal(expectedCashInDrawer, closedShift.ExpectedCash);
        Assert.Equal(0.00m, closedShift.Variance);

        var dayCloseToken = tokenService.IssueApprovalToken(cashierUser.Id.Value, managerUser.Id.Value, "endofday.close", branch.Id.Value);
        var dayClose = await mediator.Send(new CloseBusinessDayCommand(
            branch.Id.Value, today, cashierUser.Id.Value, "Bilal Ahmed", "End of pilot day",
            ApprovingUserId: managerUser.Id.Value, ApprovingUserName: "Ayesha Khan", ApprovalToken: dayCloseToken));
        Assert.Equal(4, dayClose.OrderCount);
        Assert.Equal(1, dayClose.ShiftCount);
        Assert.Equal(0.00m, dayClose.TotalShiftVariance);

        // =========================================================================================
        // STEP 11: Sales, Inventory, and Audit Reconciliation Assertions
        // =========================================================================================
        var expandedSales = await mediator.Send(new GetExpandedSalesSummaryQuery(warehouse.Id.Value, today, today));
        var expectedGrossPaid = sum1.GrandTotal + sum2.GrandTotal + sum3.GrandTotal + sum4.GrandTotal;
        Assert.Equal(expectedGrossPaid, expandedSales.Kpis.TotalBillSales);
        Assert.Equal(partialRefund.GrandTotalRefunded + fullRefund.GrandTotalRefunded, expandedSales.Kpis.TotalRefunds);

        // Inventory reconciliation for Chicken Breast:
        // Opening (20) + Receipt (10) - Sold (8 Biryanis * 0.25kg = 2.00kg) + Refunded (2 Biryanis * 0.25kg = 0.50kg) - Wastage (1.50kg) = 27.0000kg
        const decimal expectedChickenKg = 27.0000m;
        using var verifyInvScope = provider.CreateScope();
        var verifyInvDb = verifyInvScope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var chickenStock = await verifyInvDb.WarehouseStocks.AsNoTracking().SingleAsync(s => s.ProductVariantId == chickenVar.Id);
        Assert.Equal(expectedChickenKg, chickenStock.QuantityOnHand);

        // Cheese modifier reconciliation:
        // Opening (5) - 1 Biryani with "Extra Cheese" (0.05kg) = 4.9500kg
        var cheeseStock = await verifyInvDb.WarehouseStocks.AsNoTracking().SingleAsync(s => s.ProductVariantId == cheeseVar.Id);
        Assert.Equal(4.9500m, cheeseStock.QuantityOnHand);

        // Wastage report check
        var wastageReport = await mediator.Send(new GetWastageReportQuery(warehouse.Id.Value));
        Assert.Equal(1, wastageReport.TotalIncidents);
        Assert.Equal(1.5000m, wastageReport.TotalWastageQuantity);
        Assert.Equal(1_200.00m, wastageReport.TotalWastageCost); // 1.5kg * 800 PKR/kg

        // Audit trail check
        var recentLogs = await mediator.Send(new ListRecentActivityQuery(50));
        Assert.Contains(recentLogs, l => l.Action == "DiscountApproved");
        Assert.Contains(recentLogs, l => l.Action == "BusinessDayClosed");
        Assert.Contains(recentLogs, l => l.Action == "OrderRefunded");

        output.WriteLine($"[PILOT SIM RECONCILIATION] GrossBillSales={expandedSales.Kpis.TotalBillSales:N2}, Refunds={expandedSales.Kpis.TotalRefunds:N2}, DrawerCash={closedShift.ExpectedCash:N2}, ChickenRemaining={chickenStock.QuantityOnHand}kg, CheeseRemaining={cheeseStock.QuantityOnHand}kg, WastageCost={wastageReport.TotalWastageCost:N2}");
        return new SimulationResult(chickenVar.Id.Value, expectedChickenKg);
    }

    private static async Task ProcessOutboxAsync(IServiceProvider provider, IOutboxProcessor outboxProcessor, bool sequential)
    {
        if (!sequential)
        {
            await outboxProcessor.ProcessBatchAsync();
            return;
        }

        using var scope = provider.CreateScope();
        var restDb = scope.ServiceProvider.GetRequiredService<RestaurantDbContext>();
        var handler = scope.ServiceProvider.GetRequiredService<IOutboxMessageHandler>();
        var pending = await restDb.OutboxMessages
            .Where(m => m.Status == OutboxMessageStatus.Pending && m.MessageType == OutboxMessageType.InventoryPosting)
            .ToListAsync();
        foreach (var msg in pending)
        {
            await handler.HandleAsync(msg, CancellationToken.None);
            msg.MarkCompleted();
        }
        await restDb.SaveChangesAsync();
    }

    private static IServiceProvider BuildServiceProvider(
        Action<DbContextOptionsBuilder> configureStandardDb,
        Action<DbContextOptionsBuilder> configureRestaurantDb,
        string recipeFilePath)
    {
        var services = new ServiceCollection();
        services.AddExecutionContextAccessor();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));

        services.AddDbContext<IdentityDbContext>(configureStandardDb);
        services.AddDbContext<MasterDataDbContext>(configureStandardDb);
        services.AddDbContext<CatalogDbContext>(configureStandardDb);
        services.AddDbContext<InventoryDbContext>(configureStandardDb);
        services.AddDbContext<RestaurantDbContext>(configureRestaurantDb);

        // Identity & Authorization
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
        services.AddSingleton<IManagerApprovalTokenService, ManagerApprovalTokenService>();

        // MasterData
        services.AddScoped<ICurrencyRepository, CurrencyRepository>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<ITerminalRepository, TerminalRepository>();

        // Catalog
        services.AddScoped<IProductCategoryRepository, ProductCategoryRepository>();
        services.AddScoped<IUnitOfMeasureRepository, UnitOfMeasureRepository>();
        services.AddScoped<ITaxProfileRepository, TaxProfileRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductVariantRepository, ProductVariantRepository>();
        services.AddScoped<IProductPriceRepository, ProductPriceRepository>();
        services.AddScoped<Clovent.Catalog.Application.TaxProfiles.Services.ITaxProfileResolver, Clovent.Catalog.Application.TaxProfiles.Services.TaxProfileResolver>();

        // Inventory
        services.AddScoped<IWarehouseStockRepository, WarehouseStockRepository>();
        services.AddScoped<IInventoryTransactionRepository, InventoryTransactionRepository>();
        services.AddScoped<IStockAdjustmentRepository, StockAdjustmentRepository>();
        services.AddScoped<IRecipeRepository, EfRecipeRepository>();

        // Restaurant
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
        services.AddScoped<IOutboxRepository, OutboxRepository>();

        // Outbox & Platform
        services.AddSingleton<IBusinessDateProvider, BusinessDateProvider>();
        services.AddScoped<Clovent.Restaurant.Application.Security.IFinancialCompanyScope, SyntheticFinancialCompanyScope>();
        services.AddScoped<IOutboxMessageHandler, InventoryPostingOutboxHandler>();
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();

        // Units of Work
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
            typeof(Clovent.Identity.Application.Authorization.AuthorizationService).Assembly,
            typeof(Clovent.MasterData.Application.DependencyInjection.ApplicationServiceCollectionExtensions).Assembly,
            typeof(Clovent.Catalog.Application.DependencyInjection.ApplicationServiceCollectionExtensions).Assembly,
            typeof(Clovent.Inventory.Application.DependencyInjection.ApplicationServiceCollectionExtensions).Assembly,
            typeof(Clovent.Restaurant.Application.DependencyInjection.ApplicationServiceCollectionExtensions).Assembly));

        return services.BuildServiceProvider();
    }

    private static async Task DropDatabaseIfExistsAsync(string masterCs, string dbName)
    {
        try
        {
            await using var conn = new SqlConnection(masterCs);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $@"
                IF DB_ID(N'{dbName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{dbName}];
                END";
            await cmd.ExecuteNonQueryAsync();
        }
        catch
        {
            // Best-effort cleanup
        }
    }
}
