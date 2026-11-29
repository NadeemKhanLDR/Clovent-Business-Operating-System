using System.Data;
using System.Diagnostics;
using System.Text.Json;
using System.Xml.Linq;
using Clovent.Authentication.Infrastructure.Persistence;
using Clovent.Catalog.Application.Barcodes.Queries;
using Clovent.Catalog.Infrastructure.Persistence;
using Clovent.Identity.Infrastructure.Persistence;
using Clovent.Inventory.Application.Reports.Queries;
using Clovent.Inventory.Application.Transactions.Queries;
using Clovent.Inventory.Infrastructure.Persistence;
using Clovent.MasterData.Infrastructure.Persistence;
using Clovent.Platform.Execution;
using Clovent.Restaurant.Application.DayClose.Queries;
using Clovent.Restaurant.Application.EndOfDay.Queries;
using Clovent.Restaurant.Application.KitchenTickets.Queries;
using Clovent.Restaurant.Application.Orders.Commands;
using Clovent.Restaurant.Application.Orders.Queries;
using Clovent.Restaurant.Application.Reports;
using Clovent.Restaurant.Application.RestaurantPulse.Queries;
using Clovent.Restaurant.Application.SmartRecommendations.Queries;
using Clovent.Restaurant.Application.UniversalPosSearch.Queries;
using Clovent.Restaurant.Infrastructure.Persistence;
using Clovent.Restaurant.Orders;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

const string DbName = "Clovent_PerfBenchmark_Task29";
var masterConnStr = "Server=.;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";
var benchConnStr = $"Server=.;Database={DbName};Trusted_Connection=True;TrustServerCertificate=True;";

var doSeed = args.Contains("--seed", StringComparer.OrdinalIgnoreCase);
var doRun = args.Contains("--run", StringComparer.OrdinalIgnoreCase) || !doSeed;
var label = args.FirstOrDefault(a => a.StartsWith("--label=", StringComparison.OrdinalIgnoreCase))?.Split('=')[1] ?? "BASELINE";

Console.WriteLine($"=== CBOS SQL Server Performance & Scalability Benchmark [{label}] ===");
Console.WriteLine($"Target DB: {DbName} (isolated disposable benchmark database)");

var config = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["ConnectionStrings:Default"] = benchConnStr
    })
    .Build();

var services = new ServiceCollection();
services.AddLogging();
Clovent.Authentication.Application.DependencyInjection.ApplicationServiceCollectionExtensions.AddApplication(services, config);
Clovent.Authentication.Infrastructure.DependencyInjection.InfrastructureServiceCollectionExtensions.AddInfrastructure(services, config);
Clovent.Authentication.Infrastructure.DependencyInjection.PersistenceServiceCollectionExtensions.AddPersistence(services, config);

Clovent.Identity.Application.DependencyInjection.ApplicationServiceCollectionExtensions.AddApplication(services, config);
Clovent.Identity.Infrastructure.DependencyInjection.InfrastructureServiceCollectionExtensions.AddInfrastructure(services, config);
Clovent.Identity.Infrastructure.DependencyInjection.PersistenceServiceCollectionExtensions.AddPersistence(services, config);

Clovent.MasterData.Application.DependencyInjection.ApplicationServiceCollectionExtensions.AddApplication(services, config);
Clovent.MasterData.Infrastructure.DependencyInjection.InfrastructureServiceCollectionExtensions.AddInfrastructure(services, config);
Clovent.MasterData.Infrastructure.DependencyInjection.PersistenceServiceCollectionExtensions.AddPersistence(services, config);

Clovent.Catalog.Application.DependencyInjection.ApplicationServiceCollectionExtensions.AddApplication(services, config);
Clovent.Catalog.Infrastructure.DependencyInjection.InfrastructureServiceCollectionExtensions.AddInfrastructure(services, config);
Clovent.Catalog.Infrastructure.DependencyInjection.PersistenceServiceCollectionExtensions.AddPersistence(services, config);

Clovent.Inventory.Application.DependencyInjection.ApplicationServiceCollectionExtensions.AddApplication(services, config);
Clovent.Inventory.Infrastructure.DependencyInjection.InfrastructureServiceCollectionExtensions.AddInfrastructure(services, config);
Clovent.Inventory.Infrastructure.DependencyInjection.PersistenceServiceCollectionExtensions.AddPersistence(services, config);

Clovent.Restaurant.Application.DependencyInjection.ApplicationServiceCollectionExtensions.AddApplication(services, config);
Clovent.Restaurant.Infrastructure.DependencyInjection.InfrastructureServiceCollectionExtensions.AddInfrastructure(services, config);
Clovent.Restaurant.Infrastructure.DependencyInjection.PersistenceServiceCollectionExtensions.AddPersistence(services, config);

await using var provider = services.BuildServiceProvider();

if (doSeed)
{
    await RecreateAndMigrateAsync(masterConnStr, DbName, provider);
    await SeedSyntheticDataAsync(benchConnStr);
}

if (doRun)
{
    await RunBenchmarksAsync(benchConnStr, provider, label);
}

static async Task RecreateAndMigrateAsync(string masterConnStr, string dbName, ServiceProvider provider)
{
    Console.WriteLine("Recreating benchmark database and applying EF Core migrations...");
    await using (var conn = new SqlConnection(masterConnStr))
    {
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandTimeout = 120;
        cmd.CommandText = $@"
IF DB_ID(N'{dbName}') IS NOT NULL
BEGIN
    ALTER DATABASE [{dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [{dbName}];
END
CREATE DATABASE [{dbName}];";
        await cmd.ExecuteNonQueryAsync();
    }

    using var scope = provider.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AuthenticationDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<MasterDataDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<InventoryDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<RestaurantDbContext>().Database.MigrateAsync();
    Console.WriteLine("All 6 bounded-context migrations applied.");
}

static async Task SeedSyntheticDataAsync(string connStr)
{
    var sw = Stopwatch.StartNew();
    Console.WriteLine("Seeding synthetic scale dataset (100k orders, 500k lines, 100k inv tx, 10k variants, 10k customers)...");

    var now = new DateTimeOffset(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);
    var orgId = DeterministicGuid(1, 1);
    var companyId = DeterministicGuid(2, 1);
    var userId = DeterministicGuid(3, 1);
    var currencyId = DeterministicGuid(4, 1);
    var uomId = DeterministicGuid(5, 1);
    var taxConfigJson = "{\"Mode\":\"Exclusive\",\"RatePercentage\":16.0}";

    var branches = Enumerable.Range(1, 10).Select(i => DeterministicGuid(10, i)).ToArray();
    var warehouses = Enumerable.Range(1, 10).Select(i => DeterministicGuid(11, i)).ToArray();
    var terminals = Enumerable.Range(1, 10).Select(i => DeterministicGuid(12, i)).ToArray();
    var categories = Enumerable.Range(1, 10).Select(i => DeterministicGuid(13, i)).ToArray();
    var paymentMethods = new[]
    {
        (Id: DeterministicGuid(14, 1), Name: "Cash"),
        (Id: DeterministicGuid(14, 2), Name: "Card"),
        (Id: DeterministicGuid(14, 3), Name: "Bank Transfer"),
        (Id: DeterministicGuid(14, 4), Name: "Digital Wallet")
    };

    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();

    // 1. Identity: Organization, Company, Branches
    await BulkInsertAsync(conn, "[Identity].[Organizations]", BuildTable(
        ("Id", typeof(Guid)), ("Name", typeof(string)), ("TaxId", typeof(string)), ("Status", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset)), ("CompanyIds", typeof(string))),
        dt => dt.Rows.Add(orgId, "CBOS Benchmark Org", "TAX-ORG01", "Active", now, $"[\"{companyId}\"]"));

    await BulkInsertAsync(conn, "[Identity].[Companies]", BuildTable(
        ("Id", typeof(Guid)), ("OrganizationId", typeof(Guid)), ("Name", typeof(string)), ("TaxId", typeof(string)), ("Status", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset)), ("BranchIds", typeof(string))),
        dt => dt.Rows.Add(companyId, orgId, "CBOS Benchmark Co", "TAX-COMP01", "Active", now, JsonSerializer.Serialize(branches)));

    await BulkInsertAsync(conn, "[Identity].[Branches]", BuildTable(
        ("Id", typeof(Guid)), ("CompanyId", typeof(Guid)), ("Name", typeof(string)), ("Address", typeof(string)), ("Status", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 0; i < branches.Length; i++)
                dt.Rows.Add(branches[i], companyId, $"Branch {i + 1:D2}", "{\"Street\":\"123 Main St\",\"City\":\"Lahore\",\"State\":\"Punjab\",\"PostalCode\":\"54000\",\"Country\":\"Pakistan\"}", "Active", now);
        });

    // 2. MasterData: Currency, Warehouses, Terminals
    await BulkInsertAsync(conn, "[MasterData].[Currencies]", BuildTable(
        ("Id", typeof(Guid)), ("Code", typeof(string)), ("Name", typeof(string)), ("Symbol", typeof(string)), ("DecimalPlaces", typeof(int)), ("Status", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt => dt.Rows.Add(currencyId, "PKR", "Pakistani Rupee", "Rs", 2, "Active", now));

    await BulkInsertAsync(conn, "[MasterData].[Warehouses]", BuildTable(
        ("Id", typeof(Guid)), ("BranchId", typeof(Guid)), ("Name", typeof(string)), ("Code", typeof(string)), ("Status", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 0; i < warehouses.Length; i++)
                dt.Rows.Add(warehouses[i], branches[i], $"Warehouse {i + 1:D2}", $"WH{i + 1:D2}", "Active", now);
        });

    // 3. Catalog: UoM, Categories, 5,000 Products, 10,000 Variants, 10,000 Barcodes, 20,000 Prices
    await BulkInsertAsync(conn, "[Catalog].[UnitsOfMeasure]", BuildTable(
        ("Id", typeof(Guid)), ("Code", typeof(string)), ("Name", typeof(string)), ("Status", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt => dt.Rows.Add(uomId, "EA", "Each", "Active", now));

    await BulkInsertAsync(conn, "[Catalog].[ProductCategories]", BuildTable(
        ("Id", typeof(Guid)), ("Name", typeof(string)), ("SortOrder", typeof(int)), ("Status", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 0; i < categories.Length; i++)
                dt.Rows.Add(categories[i], i == 0 ? "Beverages" : $"Category {i + 1:D2}", i, "Active", now);
        });

    await BulkInsertAsync(conn, "[Catalog].[Products]", BuildTable(
        ("Id", typeof(Guid)), ("Name", typeof(string)), ("Sku", typeof(string)), ("CategoryId", typeof(Guid)),
        ("BaseUnitOfMeasureId", typeof(Guid)), ("TaxConfiguration", typeof(string)), ("Status", typeof(string)),
        ("ItemType", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 1; i <= 5000; i++)
                dt.Rows.Add(DeterministicGuid(20, i), $"Menu Item {i:D5}", $"SKU-{i:D5}", categories[i % categories.Length],
                    uomId, taxConfigJson, "Active", "Prepared", now);
        });

    var variantIds = new Guid[10000];
    await BulkInsertAsync(conn, "[Catalog].[ProductVariants]", BuildTable(
        ("Id", typeof(Guid)), ("ProductId", typeof(Guid)), ("Name", typeof(string)), ("Sku", typeof(string)),
        ("UnitOfMeasureId", typeof(Guid)), ("Status", typeof(string)), ("IsAvailable", typeof(bool)),
        ("SortOrder", typeof(int)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 1; i <= 10000; i++)
            {
                var vid = DeterministicGuid(21, i);
                variantIds[i - 1] = vid;
                var pid = DeterministicGuid(20, ((i - 1) / 2) + 1);
                dt.Rows.Add(vid, pid, i % 2 == 0 ? "Large" : "Regular", $"VAR-{i:D5}", uomId, "Active", true, i, now);
            }
        });

    await BulkInsertAsync(conn, "[Catalog].[Barcodes]", BuildTable(
        ("Id", typeof(Guid)), ("ProductVariantId", typeof(Guid)), ("Value", typeof(string)), ("IsPrimary", typeof(bool)),
        ("Status", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 1; i <= 10000; i++)
                dt.Rows.Add(DeterministicGuid(22, i), variantIds[i - 1], $"8901000{i:D6}", true, "Active", now);
        });

    await BulkInsertAsync(conn, "[Catalog].[ProductPrices]", BuildTable(
        ("Id", typeof(Guid)), ("ProductVariantId", typeof(Guid)), ("PriceType", typeof(string)), ("Amount", typeof(decimal)),
        ("CurrencyId", typeof(Guid)), ("EffectiveFromUtc", typeof(DateTimeOffset)), ("Status", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 1; i <= 10000; i++)
            {
                dt.Rows.Add(DeterministicGuid(23, i), variantIds[i - 1], "Selling", 250m + (i % 500), currencyId, now.AddDays(-30), "Active", now);
                dt.Rows.Add(DeterministicGuid(24, i), variantIds[i - 1], "Cost", 120m + (i % 200), currencyId, now.AddDays(-30), "Active", now);
            }
        });

    // 4. Inventory: 10,000 WarehouseStocks (1,000 per warehouse) + 100,000 InventoryTransactions
    await BulkInsertAsync(conn, "[Inventory].[WarehouseStocks]", BuildTable(
        ("Id", typeof(Guid)), ("WarehouseId", typeof(Guid)), ("ProductVariantId", typeof(Guid)),
        ("QuantityOnHand", typeof(decimal)), ("QuantityReserved", typeof(decimal)),
        ("MinimumStock", typeof(decimal)), ("MaximumStock", typeof(decimal)),
        ("AllowNegativeStock", typeof(bool)), ("CreatedAtUtc", typeof(DateTimeOffset)), ("UpdatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            int seq = 0;
            for (int w = 0; w < 10; w++)
            {
                for (int v = 0; v < 1000; v++)
                {
                    seq++;
                    dt.Rows.Add(DeterministicGuid(30, seq), warehouses[w], variantIds[v], 500m, 0m, 10m, 1000m, true, now, now);
                }
            }
        });

    await BulkInsertAsync(conn, "[Inventory].[InventoryTransactions]", BuildTable(
        ("Id", typeof(Guid)), ("WarehouseId", typeof(Guid)), ("ProductVariantId", typeof(Guid)),
        ("TransactionType", typeof(string)), ("Quantity", typeof(decimal)), ("ReferenceType", typeof(string)),
        ("ReferenceId", typeof(Guid)), ("Notes", typeof(string)), ("OccurredAtUtc", typeof(long))),
        dt =>
        {
            for (int i = 1; i <= 100000; i++)
            {
                var w = warehouses[i % 10];
                var v = variantIds[i % 1000];
                var occ = now.AddDays(-(i % 365)).AddMinutes(-(i % 1440)).UtcTicks;
                dt.Rows.Add(DeterministicGuid(31, i), w, v, "Issue", -2m, "Order", DeterministicGuid(50, i), "Sale deduction", occ);
                if (i % 25000 == 0) Console.WriteLine($"  Seeded {i:N0} / 100,000 InventoryTransactions...");
            }
        });

    // 5. Restaurant: PaymentMethods, DiningAreas, Tables, 10,000 Customers, 1,000 Shifts
    await BulkInsertAsync(conn, "[Restaurant].[PaymentMethods]", BuildTable(
        ("Id", typeof(Guid)), ("Name", typeof(string)), ("Status", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            foreach (var pm in paymentMethods)
                dt.Rows.Add(pm.Id, pm.Name, "Active", now);
        });

    var areaIds = new Guid[10];
    await BulkInsertAsync(conn, "[Restaurant].[DiningAreas]", BuildTable(
        ("Id", typeof(Guid)), ("BranchId", typeof(Guid)), ("Name", typeof(string)), ("Status", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 0; i < 10; i++)
            {
                areaIds[i] = DeterministicGuid(40, i + 1);
                dt.Rows.Add(areaIds[i], branches[i], $"Main Hall {i + 1:D2}", "Active", now);
            }
        });

    var tableIds = new Guid[200];
    await BulkInsertAsync(conn, "[Restaurant].[Tables]", BuildTable(
        ("Id", typeof(Guid)), ("DiningAreaId", typeof(Guid)), ("Code", typeof(string)), ("Name", typeof(string)),
        ("Capacity", typeof(int)), ("Status", typeof(string)), ("OccupancyStatus", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 1; i <= 200; i++)
            {
                tableIds[i - 1] = DeterministicGuid(41, i);
                dt.Rows.Add(tableIds[i - 1], areaIds[i % 10], $"T{i:D3}", $"Table {i:D3}", 4, "Active", i <= 20 ? "Occupied" : "Available", now);
            }
        });

    var customerIds = new Guid[10000];
    await BulkInsertAsync(conn, "[Restaurant].[Customers]", BuildTable(
        ("Id", typeof(Guid)), ("CompanyId", typeof(Guid)), ("Code", typeof(string)), ("Name", typeof(string)),
        ("MobileNumber", typeof(string)), ("Address", typeof(string)), ("OpeningBalance", typeof(decimal)),
        ("CreditLimit", typeof(decimal)), ("OutstandingBalance", typeof(decimal)), ("IsActive", typeof(bool)),
        ("IsDefault", typeof(bool)), ("IsCreditAllowed", typeof(bool)), ("CreatedAtUtc", typeof(DateTimeOffset)), ("UpdatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 1; i <= 10000; i++)
            {
                customerIds[i - 1] = DeterministicGuid(42, i);
                dt.Rows.Add(customerIds[i - 1], companyId, $"C{i:D5}", $"Customer {i:D5}", $"0300{i:D7}", "Lahore",
                    0m, 50000m, 0m, true, i == 1, true, now, now);
            }
        });

    var shiftIds = new Guid[1000];
    await BulkInsertAsync(conn, "[Restaurant].[Shifts]", BuildTable(
        ("Id", typeof(Guid)), ("ShiftNumber", typeof(int)), ("BranchId", typeof(Guid)), ("WarehouseId", typeof(Guid)),
        ("TerminalId", typeof(Guid)), ("CashierId", typeof(Guid)), ("CashierName", typeof(string)),
        ("OpenedAtUtc", typeof(DateTimeOffset)), ("ClosedAtUtc", typeof(DateTimeOffset)), ("Status", typeof(string)),
        ("StartingCash", typeof(decimal)), ("ExpectedCash", typeof(decimal)), ("CountedCash", typeof(decimal)),
        ("CashVariance", typeof(decimal)), ("CreatedAtUtc", typeof(DateTimeOffset)), ("UpdatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 1; i <= 1000; i++)
            {
                shiftIds[i - 1] = DeterministicGuid(43, i);
                var bIdx = i % 10;
                var opened = now.AddDays(-(i / 10));
                var closed = opened.AddHours(8);
                dt.Rows.Add(shiftIds[i - 1], i, branches[bIdx], warehouses[bIdx], terminals[bIdx], userId, "Cashier 1",
                    opened, closed, "Closed", 5000m, 25000m, 25000m, 0m, opened, closed);
            }
        });

    // 6. 100,000 Orders + 500,000 OrderLines + 100,000 Payments (in batches of 25,000 orders)
    for (int batch = 0; batch < 4; batch++)
    {
        int start = batch * 25000 + 1;
        int end = (batch + 1) * 25000;

        await BulkInsertAsync(conn, "[Restaurant].[Orders]", BuildTable(
            ("Id", typeof(Guid)), ("OrderNumber", typeof(string)), ("DailySalesNumber", typeof(int)),
            ("OrderType", typeof(string)), ("Status", typeof(string)), ("TableId", typeof(Guid)),
            ("CustomerId", typeof(Guid)), ("OrderSource", typeof(string)), ("DeliveryStatus", typeof(string)),
            ("DeliveryFee", typeof(decimal)), ("WarehouseId", typeof(Guid)), ("ReceiptSnapshotJson", typeof(string)),
            ("OrderLineIds", typeof(string)), ("DiscountIds", typeof(string)), ("ServiceChargeIds", typeof(string)),
            ("PaymentIds", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset)), ("UpdatedAtUtc", typeof(DateTimeOffset))),
            dt =>
            {
                for (int i = start; i <= end; i++)
                {
                    var oid = DeterministicGuid(50, i);
                    var bIdx = i % 10;
                    var dayOffset = i % 365;
                    var ts = now.AddDays(-dayOffset).AddMinutes(-(i % 720));
                    var status = i > 99980 ? "Open" : (i > 99960 ? "Held" : (i % 100 == 0 ? "Voided" : "Completed"));
                    var tableId = (status == "Open" || status == "Held") ? (object)tableIds[i % 20] : DBNull.Value;
                    var snap = status == "Completed"
                        ? $"{{\"OrderId\":\"{oid}\",\"CompletedAtUtc\":\"{ts:O}\",\"Subtotal\":1500.00,\"DiscountTotal\":0.00,\"TaxTotal\":240.00,\"TotalTaxableBase\":1500.00,\"TaxBreakdown\":[]}}"
                        : (object)DBNull.Value;

                    dt.Rows.Add(oid, $"ORD-{i:D7}", (i % 500) + 1, "DineIn", status, tableId,
                        customerIds[i % 10000], "WalkIn", "None", 0m, warehouses[bIdx], snap,
                        "[]", "[]", "[]", "[]", ts, ts);
                }
            });

        await BulkInsertAsync(conn, "[Restaurant].[OrderLines]", BuildTable(
            ("Id", typeof(Guid)), ("OrderId", typeof(Guid)), ("ProductVariantId", typeof(Guid)),
            ("Quantity", typeof(decimal)), ("UnitPrice", typeof(decimal)), ("OriginalUnitPrice", typeof(decimal)),
            ("IsPriceOverridden", typeof(bool)), ("TaxRatePercentage", typeof(decimal)), ("TaxIsInclusive", typeof(bool)),
            ("TaxClassification", typeof(string)), ("TaxAuthority", typeof(string)), ("TaxCode", typeof(string)),
            ("TaxableBase", typeof(decimal)), ("AllocatedDiscount", typeof(decimal)), ("TaxAmount", typeof(decimal)),
            ("CalculationPolicyVersion", typeof(string)), ("IsVoided", typeof(bool)), ("CreatedAtUtc", typeof(DateTimeOffset))),
            dt =>
            {
                for (int i = start; i <= end; i++)
                {
                    var oid = DeterministicGuid(50, i);
                    var ts = now.AddDays(-(i % 365)).AddMinutes(-(i % 720));
                    for (int l = 1; l <= 5; l++)
                    {
                        var lid = DeterministicGuid(51, (i - 1) * 5 + l);
                        dt.Rows.Add(lid, oid, variantIds[(i + l) % 1000], 1m, 300m, 300m, false, 16m, false,
                            "Taxable", "PRA", "PK-TAX-16", 300m, 0m, 48m, "1.0", false, ts);
                    }
                }
            });

        await BulkInsertAsync(conn, "[Restaurant].[Payments]", BuildTable(
            ("Id", typeof(Guid)), ("OrderId", typeof(Guid)), ("PaymentMethodId", typeof(Guid)),
            ("ShiftId", typeof(Guid)), ("Amount", typeof(decimal)), ("IsVoided", typeof(bool)),
            ("IdempotencyKey", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
            dt =>
            {
                for (int i = start; i <= end; i++)
                {
                    var oid = DeterministicGuid(50, i);
                    var ts = now.AddDays(-(i % 365)).AddMinutes(-(i % 720));
                    var pm = paymentMethods[i % paymentMethods.Length].Id;
                    var sid = shiftIds[i % 1000];
                    dt.Rows.Add(DeterministicGuid(52, i), oid, pm, sid, 1500m, false, $"pay-{i:D7}", ts);
                }
            });

        Console.WriteLine($"  Seeded batch {batch + 1}/4 ({end:N0} orders, {end * 5:N0} lines, {end:N0} payments)...");
    }

    // 7. 1,000 Refunds + 1,000 RefundLines + 200 KitchenTickets
    await BulkInsertAsync(conn, "[Restaurant].[Refunds]", BuildTable(
        ("Id", typeof(Guid)), ("RefundNumber", typeof(string)), ("OrderId", typeof(Guid)), ("BranchId", typeof(Guid)),
        ("WarehouseId", typeof(Guid)), ("ShiftId", typeof(Guid)), ("TerminalId", typeof(Guid)),
        ("RefundedAtUtc", typeof(DateTimeOffset)), ("CashierId", typeof(Guid)), ("CashierName", typeof(string)),
        ("Reason", typeof(string)), ("IdempotencyKey", typeof(string)), ("SubtotalRefunded", typeof(decimal)),
        ("DiscountReversedTotal", typeof(decimal)), ("TaxReversedTotal", typeof(decimal)), ("GrandTotalRefunded", typeof(decimal)),
        ("SettlementMethod", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 1; i <= 1000; i++)
            {
                var ts = now.AddDays(-(i % 90));
                var bIdx = i % 10;
                dt.Rows.Add(DeterministicGuid(60, i), $"REF-{i:D6}", DeterministicGuid(50, i), branches[bIdx],
                    warehouses[bIdx], shiftIds[i % 1000], terminals[bIdx], ts, userId, "Cashier 1",
                    "Customer request", $"ref-key-{i:D6}", 300m, 0m, 48m, 348m, "CashPayout", ts);
            }
        });

    await BulkInsertAsync(conn, "[Restaurant].[RefundLines]", BuildTable(
        ("Id", typeof(Guid)), ("RefundId", typeof(Guid)), ("OrderLineId", typeof(Guid)), ("ProductVariantId", typeof(Guid)),
        ("Sku", typeof(string)), ("Name", typeof(string)), ("Quantity", typeof(decimal)), ("UnitPrice", typeof(decimal)),
        ("DiscountReversed", typeof(decimal)), ("TaxReversed", typeof(decimal)), ("LineTotalRefunded", typeof(decimal)),
        ("TaxClassification", typeof(string)), ("TaxCode", typeof(string)), ("TaxRatePercentage", typeof(decimal)),
        ("TaxIsInclusive", typeof(bool)), ("InventoryDisposition", typeof(string))),
        dt =>
        {
            for (int i = 1; i <= 1000; i++)
            {
                dt.Rows.Add(DeterministicGuid(61, i), DeterministicGuid(60, i), DeterministicGuid(51, (i - 1) * 5 + 1),
                    variantIds[i % 1000], $"VAR-{i % 1000 + 1:D5}", "Item", 1m, 300m, 0m, 48m, 348m,
                    "Taxable", "PK-TAX-16", 16m, false, "Restock");
            }
        });

    await BulkInsertAsync(conn, "[Restaurant].[KitchenTickets]", BuildTable(
        ("Id", typeof(Guid)), ("OrderId", typeof(Guid)), ("OrderLineIds", typeof(string)),
        ("Status", typeof(string)), ("CreatedAtUtc", typeof(DateTimeOffset))),
        dt =>
        {
            for (int i = 1; i <= 200; i++)
            {
                var status = i <= 20 ? "New" : (i <= 40 ? "InProgress" : "Served");
                dt.Rows.Add(DeterministicGuid(62, i), DeterministicGuid(50, 99800 + i), "[]", status, now.AddMinutes(-i));
            }
        });

    sw.Stop();
    Console.WriteLine($"Synthetic dataset seeded in {sw.Elapsed.TotalSeconds:F1}s.");
}

static async Task RunBenchmarksAsync(string connStr, ServiceProvider provider, string label)
{
    var orgId = DeterministicGuid(1, 1);
    var companyId = DeterministicGuid(2, 1);
    var userId = DeterministicGuid(3, 1);
    var wh1 = DeterministicGuid(11, 1);
    var br1 = DeterministicGuid(10, 1);
    var targetDay = new DateOnly(2026, 11, 28);
    var from30 = targetDay.AddDays(-29);

    var accessor = provider.GetRequiredService<IExecutionContextAccessor>();
    using var execScope = accessor.BeginScope(new PlatformExecutionContext
    {
        OrganizationId = orgId,
        CompanyId = companyId,
        BranchId = br1,
        UserId = userId
    });

    Console.WriteLine();
    Console.WriteLine($"--- Running Controlled Benchmarks [{label}] (1 Cold + 5 Warm Runs) ---");
    Console.WriteLine($"  {"Scenario",-52} | {"Cold",7} | {"Median",7} | {"Min",6} | {"Max",6} | {"EF Trips",8} | {"SQL Exec",8} | {"LogReads",10} | {"PhyReads",8} | {"Top Plan Op"}");
    Console.WriteLine($"  {new string('-', 145)}");

    // Warm up EF Core DbContext model compilation across all contexts before timing scenarios.
    using (var warmScope = provider.CreateScope())
    {
        var warmMediator = warmScope.ServiceProvider.GetRequiredService<IMediator>();
        await warmMediator.Send(new GetBarcodeByValueQuery("8901000000001"));
        await warmMediator.Send(new ListOpenOrdersQuery());
        await warmMediator.Send(new ListActiveKitchenTicketsQuery());
        await warmMediator.Send(new ListInventoryTransactionsByWarehouseQuery(wh1));
    }

    await MeasureControlledAsync(connStr, "1. Barcode Lookup (GetBarcodeByValueQuery)", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new GetBarcodeByValueQuery("8901000005000"));
    });

    await MeasureControlledAsync(connStr, "2. Universal POS Search ('Item 10')", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new UniversalPosSearchQuery("Item 10", 5));
    });

    await MeasureControlledAsync(connStr, "3. Basket Recommendations (PopularToday)", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new GetBasketRecommendationsQuery(null, [DeterministicGuid(21, 1)], new DateTime(2026, 11, 28, 12, 0, 0), 3));
    });

    await MeasureControlledAsync(connStr, "4. Active Kitchen Tickets", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new ListActiveKitchenTicketsQuery());
    });

    await MeasureControlledAsync(connStr, "5. Open Orders (ListOpenOrdersQuery)", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new ListOpenOrdersQuery());
    });

    await MeasureControlledAsync(connStr, "6. Active Table IDs (GetActiveTableIdsAsync)", async () =>
    {
        using var scope = provider.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IOrderRepository>();
        await repo.GetActiveTableIdsAsync();
    });

    await MeasureControlledAsync(connStr, "7. Restaurant Pulse (GetRestaurantPulseQuery)", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new GetRestaurantPulseQuery(targetDay));
    });

    await MeasureControlledAsync(connStr, "8. EndOfDay Report (1 day, WH 1)", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new GetEndOfDayReportQuery(wh1, targetDay, targetDay));
    });

    await MeasureControlledAsync(connStr, "9. EndOfDay Report (30 days, WH 1)", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new GetEndOfDayReportQuery(wh1, from30, targetDay));
    });

    await MeasureControlledAsync(connStr, "10. Tax Summary Report (30 days, WH 1)", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new GetTaxSummaryReportQuery(wh1, from30, targetDay));
    });

    await MeasureControlledAsync(connStr, "11. Refund Report (30 days, WH 1)", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new GetRefundReportQuery(wh1, from30, targetDay));
    });

    await MeasureControlledAsync(connStr, "12. Expanded Sales Summary (1 day, WH 1)", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new GetExpandedSalesSummaryQuery(wh1, targetDay, targetDay));
    });

    await MeasureControlledAsync(connStr, "13. Business Day Summary", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new GetBusinessDaySummaryQuery(br1, targetDay));
    });

    await MeasureControlledAsync(connStr, "14. Inventory Valuation (1,000 SKUs)", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new GetInventoryValuationReportQuery(wh1));
    });

    await MeasureControlledAsync(connStr, "15. Inventory Transactions (10,000 rows)", async () =>
    {
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new ListInventoryTransactionsByWarehouseQuery(wh1));
    });

    await PrintSqlDiagnosticsAsync(connStr);
}

static async Task MeasureControlledAsync(string connStr, string name, Func<Task> action)
{
    await using (var clearConn = new SqlConnection(connStr))
    {
        await clearConn.OpenAsync();
        await using var clearCmd = clearConn.CreateCommand();
        clearCmd.CommandText = "ALTER DATABASE SCOPED CONFIGURATION CLEAR PROCEDURE_CACHE;";
        await clearCmd.ExecuteNonQueryAsync();
    }

    using var listener = new EfCommandCounter();
    var warmTimes = new List<long>(5);
    long coldMs = 0;
    int roundTrips = 0;

    try
    {
        // Cold (first run after procedure cache clear)
        listener.Reset();
        var sw = Stopwatch.StartNew();
        await action();
        sw.Stop();
        coldMs = sw.ElapsedMilliseconds;
        roundTrips = listener.Count;

        // 5 Warm runs
        for (int i = 0; i < 5; i++)
        {
            listener.Reset();
            sw.Restart();
            await action();
            sw.Stop();
            warmTimes.Add(sw.ElapsedMilliseconds);
            roundTrips = listener.Count;
        }

        warmTimes.Sort();
        var median = warmTimes[warmTimes.Count / 2];
        var min = warmTimes[0];
        var max = warmTimes[^1];

        var (execCount, logicalReads, physicalReads, topOp) = await ReadScenarioSqlStatsAsync(connStr);
        Console.WriteLine($"  {name,-52} | {coldMs,5}ms | {median,5}ms | {min,4}ms | {max,4}ms | {roundTrips,8} | {execCount,8} | {logicalReads,10:N0} | {physicalReads,8:N0} | {topOp}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  [ERR] {name,-46} : {ex.GetType().Name}: {ex.Message}");
    }
}

static async Task<(long ExecCount, long LogicalReads, long PhysicalReads, string TopOp)> ReadScenarioSqlStatsAsync(string connStr)
{
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = conn.CreateCommand();
    cmd.CommandText = @"
SELECT
    ISNULL(SUM(qs.execution_count), 0) AS TotalExecs,
    ISNULL(SUM(qs.total_logical_reads), 0) AS TotalLogicalReads,
    ISNULL(SUM(qs.total_physical_reads), 0) AS TotalPhysicalReads,
    (SELECT TOP 1 CAST(qp.query_plan AS NVARCHAR(MAX))
     FROM sys.dm_exec_query_stats qs2
     CROSS APPLY sys.dm_exec_sql_text(qs2.sql_handle) st2
     CROSS APPLY sys.dm_exec_query_plan(qs2.plan_handle) qp
     WHERE st2.text NOT LIKE '%dm_exec_%'
       AND st2.text NOT LIKE '%SCOPED CONFIGURATION%'
       AND (st2.text LIKE '%[Restaurant]%' OR st2.text LIKE '%[Catalog]%' OR st2.text LIKE '%[Inventory]%' OR st2.text LIKE '%[MasterData]%' OR st2.text LIKE '%[Identity]%')
     ORDER BY qs2.total_logical_reads DESC) AS TopPlanXml
FROM sys.dm_exec_query_stats qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) st
WHERE st.text NOT LIKE '%dm_exec_%'
  AND st.text NOT LIKE '%SCOPED CONFIGURATION%'
  AND (st.text LIKE '%[Restaurant]%' OR st.text LIKE '%[Catalog]%' OR st.text LIKE '%[Inventory]%' OR st.text LIKE '%[MasterData]%' OR st.text LIKE '%[Identity]%');";

    await using var reader = await cmd.ExecuteReaderAsync();
    if (await reader.ReadAsync())
    {
        var execs = Convert.ToInt64(reader["TotalExecs"]);
        var lReads = Convert.ToInt64(reader["TotalLogicalReads"]);
        var pReads = Convert.ToInt64(reader["TotalPhysicalReads"]);
        var planXml = reader["TopPlanXml"] as string;
        var topOp = SummarizeTopPlanOp(planXml);
        return (execs, lReads, pReads, topOp);
    }
    return (0, 0, 0, "N/A");
}

static string SummarizeTopPlanOp(string? planXml)
{
    if (string.IsNullOrWhiteSpace(planXml)) return "N/A";
    try
    {
        var doc = XDocument.Parse(planXml);
        XNamespace ns = "http://schemas.microsoft.com/sqlserver/2004/07/showplan";
        var ops = doc.Descendants(ns + "RelOp")
            .Select(el =>
            {
                var phys = el.Attribute("PhysicalOp")?.Value ?? "";
                var obj = el.Descendants(ns + "Object").FirstOrDefault()?.Attribute("Table")?.Value ?? "";
                return string.IsNullOrEmpty(obj) ? phys : $"{phys}({obj})";
            })
            .Where(s => s.Contains("Scan", StringComparison.OrdinalIgnoreCase) || s.Contains("Seek", StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .Take(2);
        var joined = string.Join(", ", ops);
        return string.IsNullOrEmpty(joined) ? "PlanOK" : joined;
    }
    catch
    {
        return "PlanParseErr";
    }
}

static async Task PrintSqlDiagnosticsAsync(string connStr)
{
    Console.WriteLine();
    Console.WriteLine("--- SQL Server Missing Index Recommendations (DMVs) ---");
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = conn.CreateCommand();
    cmd.CommandText = @"
SELECT TOP 15
    d.statement AS TableName,
    d.equality_columns,
    d.inequality_columns,
    d.included_columns,
    s.user_seeks,
    s.user_scans,
    CAST(s.avg_total_user_cost * s.avg_user_impact * (s.user_seeks + s.user_scans) AS BIGINT) AS ImpactScore
FROM sys.dm_db_missing_index_details d
JOIN sys.dm_db_missing_index_groups g ON d.index_handle = g.index_handle
JOIN sys.dm_db_missing_index_group_stats s ON g.index_group_handle = s.group_handle
WHERE d.database_id = DB_ID()
ORDER BY ImpactScore DESC;";
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        Console.WriteLine($"  Table: {reader["TableName"]} | Eq: {reader["equality_columns"]} | Ineq: {reader["inequality_columns"]} | Inc: {reader["included_columns"]} | Seeks: {reader["user_seeks"]} | Impact: {reader["ImpactScore"]}");
    }
}

static DataTable BuildTable(params (string Name, Type Type)[] cols)
{
    var dt = new DataTable();
    foreach (var (name, type) in cols)
        dt.Columns.Add(name, type);
    return dt;
}

static async Task BulkInsertAsync(SqlConnection conn, string table, DataTable dt, Action<DataTable> populate)
{
    populate(dt);
    using var bulk = new SqlBulkCopy(conn)
    {
        DestinationTableName = table,
        BatchSize = 10000,
        BulkCopyTimeout = 120
    };
    foreach (DataColumn col in dt.Columns)
        bulk.ColumnMappings.Add(col.ColumnName, col.ColumnName);
    await bulk.WriteToServerAsync(dt);
}

static Guid DeterministicGuid(int kind, int index)
{
    Span<byte> bytes = stackalloc byte[16];
    BitConverter.TryWriteBytes(bytes, kind);
    BitConverter.TryWriteBytes(bytes[4..], index);
    return new Guid(bytes);
}

sealed class EfCommandCounter : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
{
    private readonly IDisposable _subscription;
    private readonly List<IDisposable> _inner = [];
    private int _count;

    public EfCommandCounter() => _subscription = DiagnosticListener.AllListeners.Subscribe(this);
    public int Count => Volatile.Read(ref _count);
    public void Reset() => Interlocked.Exchange(ref _count, 0);

    public void OnNext(DiagnosticListener value)
    {
        if (value.Name == "Microsoft.EntityFrameworkCore")
            _inner.Add(value.Subscribe(this));
    }

    public void OnNext(KeyValuePair<string, object?> value)
    {
        if (value.Key == "Microsoft.EntityFrameworkCore.Database.Command.CommandExecuting")
            Interlocked.Increment(ref _count);
    }

    public void OnCompleted() { }
    public void OnError(Exception error) { }

    public void Dispose()
    {
        foreach (var d in _inner) d.Dispose();
        _subscription.Dispose();
    }
}
