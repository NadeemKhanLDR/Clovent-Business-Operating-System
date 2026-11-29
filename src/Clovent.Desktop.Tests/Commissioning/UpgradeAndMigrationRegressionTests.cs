using Clovent.Authentication.Infrastructure.Persistence;
using Clovent.Catalog.Infrastructure.Persistence;
using Clovent.Desktop.Commissioning.Database;
using Clovent.Desktop.Commissioning.Services;
using Clovent.Desktop.Configuration;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Tests.TestSupport;
using Clovent.Identity.Infrastructure.Persistence;
using Clovent.Inventory.Infrastructure.Persistence;
using Clovent.MasterData.Infrastructure.Persistence;
using Clovent.Platform.Configuration;
using Clovent.Restaurant.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace Clovent.Desktop.Tests.Commissioning;

/// <summary>
/// Automated release &amp; upgrade regression suite validating CBOS 1.2.2 -&gt; 1.3.0-rc2
/// database migrations, synthetic restaurant data &amp; financial total preservation,
/// migration failure &amp; backup/restore recovery, downgrade protection, and config preservation.
/// </summary>
public sealed class UpgradeAndMigrationRegressionTests
{
    private const string Auth122Target = "20260727115243_InitialCreate";
    private const string Identity122Target = "20260729051438_AddUserCompanyBranch";
    private const string MasterData122Target = "20260727162427_InitialCreate";
    private const string Catalog122Target = "20260821123728_UpdateMonetaryDecimalPrecision";
    private const string Inventory122Target = "20260727231859_InitialCreate";
    private const string Restaurant122Target = "20261005135025_AddAlwaysOnOutboxAndIdempotency";

    private static string BuildConnectionString(string databaseName)
    {
        var cs = new DatabaseConnectionSettings
        {
            Server = ".",
            Database = databaseName,
            UseWindowsAuthentication = true,
            TrustServerCertificate = true,
            ConnectionTimeout = 15
        }.BuildConnectionString();
        DatabaseIsolationGuard.EnsureIsolated(cs);
        return cs;
    }

    private static string BuildMasterConnectionString() =>
        new DatabaseConnectionSettings
        {
            Server = ".",
            Database = "master",
            UseWindowsAuthentication = true,
            TrustServerCertificate = true,
            ConnectionTimeout = 15
        }.BuildConnectionString();

    private static async Task CreateEmptyDisposableDatabaseAsync(string databaseName)
    {
        var settings = new DatabaseConnectionSettings
        {
            Server = ".",
            Database = databaseName,
            UseWindowsAuthentication = true,
            TrustServerCertificate = true,
            ConnectionTimeout = 15
        };
        var provisioning = new DatabaseProvisioningService();
        var (created, msg) = await provisioning.CreateDatabaseAsync(settings);
        Assert.True(created, msg);
    }

    private static async Task MigrateDatabaseTo122Async(string connectionString)
    {
        await using (var auth = new AuthenticationDbContext(
            new DbContextOptionsBuilder<AuthenticationDbContext>()
                .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "Authentication"))
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
                .Options))
        {
            await auth.GetService<IMigrator>().MigrateAsync(Auth122Target);
        }

        await using (var identity = new IdentityDbContext(
            new DbContextOptionsBuilder<IdentityDbContext>()
                .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "Identity"))
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
                .Options))
        {
            await identity.GetService<IMigrator>().MigrateAsync(Identity122Target);
        }

        await using (var master = new MasterDataDbContext(
            new DbContextOptionsBuilder<MasterDataDbContext>()
                .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "MasterData"))
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
                .Options))
        {
            await master.GetService<IMigrator>().MigrateAsync(MasterData122Target);
        }

        await using (var catalog = new CatalogDbContext(
            new DbContextOptionsBuilder<CatalogDbContext>()
                .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "Catalog"))
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
                .Options))
        {
            await catalog.GetService<IMigrator>().MigrateAsync(Catalog122Target);
        }

        await using (var inventory = new InventoryDbContext(
            new DbContextOptionsBuilder<InventoryDbContext>()
                .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "Inventory"))
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
                .Options))
        {
            await inventory.GetService<IMigrator>().MigrateAsync(Inventory122Target);
        }

        await using (var restaurant = new RestaurantDbContext(
            new DbContextOptionsBuilder<RestaurantDbContext>()
                .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "Restaurant"))
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
                .Options))
        {
            await restaurant.GetService<IMigrator>().MigrateAsync(Restaurant122Target);
        }
    }

    private sealed record RestaurantDataSnapshot(
        int Organizations,
        int Companies,
        int Branches,
        int Users,
        int Categories,
        int Products,
        int Variants,
        int InventoryTransactions,
        decimal InventoryQuantitySum,
        int Customers,
        int LedgerEntries,
        decimal LedgerDebitSum,
        decimal LedgerCreditSum,
        int Tables,
        int Shifts,
        int Orders,
        int OrderLines,
        decimal OrderLineGrossSum,
        int Payments,
        decimal PaymentAmountSum,
        int TotalMigrations);

    private static async Task SeedRealistic122RestaurantDataAsync(string connectionString)
    {
        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            DECLARE @now DATETIMEOFFSET = '2026-10-07T12:00:00+00:00';
            DECLARE @orgId UNIQUEIDENTIFIER = '11111111-1111-1111-1111-111111111111';
            DECLARE @compId UNIQUEIDENTIFIER = '22222222-2222-2222-2222-222222222222';
            DECLARE @branchId UNIQUEIDENTIFIER = '33333333-3333-3333-3333-333333333333';
            DECLARE @roleId UNIQUEIDENTIFIER = '44444444-4444-4444-4444-444444444444';
            DECLARE @userId UNIQUEIDENTIFIER = '55555555-5555-5555-5555-555555555555';
            DECLARE @uomId UNIQUEIDENTIFIER = '66666666-6666-6666-6666-666666666666';
            DECLARE @whId UNIQUEIDENTIFIER = '77777777-7777-7777-7777-777777777777';
            DECLARE @catId UNIQUEIDENTIFIER = '88888888-8888-8888-8888-888888888888';
            DECLARE @prod1Id UNIQUEIDENTIFIER = '99999999-9999-9999-9999-999999999901';
            DECLARE @prod2Id UNIQUEIDENTIFIER = '99999999-9999-9999-9999-999999999902';
            DECLARE @var1Id UNIQUEIDENTIFIER = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01';
            DECLARE @var2Id UNIQUEIDENTIFIER = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa02';
            DECLARE @cust1Id UNIQUEIDENTIFIER = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb01';
            DECLARE @cust2Id UNIQUEIDENTIFIER = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb02';
            DECLARE @areaId UNIQUEIDENTIFIER = 'cccccccc-cccc-cccc-cccc-cccccccccccc';
            DECLARE @table1Id UNIQUEIDENTIFIER = 'dddddddd-dddd-dddd-dddd-dddddddddd01';
            DECLARE @shift1Id UNIQUEIDENTIFIER = 'eeeeeeee-eeee-eeee-eeee-eeeeeeeeee01';
            DECLARE @term1Id UNIQUEIDENTIFIER = 'ffffffff-ffff-ffff-ffff-ffffffffff01';
            DECLARE @pmCashId UNIQUEIDENTIFIER = '12121212-1212-1212-1212-121212121201';
            DECLARE @pmCardId UNIQUEIDENTIFIER = '12121212-1212-1212-1212-121212121202';
            DECLARE @order1Id UNIQUEIDENTIFIER = '13131313-1313-1313-1313-131313131301';
            DECLARE @order2Id UNIQUEIDENTIFIER = '13131313-1313-1313-1313-131313131302';

            -- Identity
            INSERT INTO [Identity].[Organizations] ([Id], [Name], [TaxId], [Status], [CompanyIds], [CreatedAtUtc])
            VALUES (@orgId, N'Lahore Hospitality Group', N'NTN-100200', N'Active', N'["22222222-2222-2222-2222-222222222222"]', @now);

            INSERT INTO [Identity].[Companies] ([Id], [OrganizationId], [Name], [TaxId], [Status], [BranchIds], [CreatedAtUtc])
            VALUES (@compId, @orgId, N'Clovent Grill & Kitchen', N'STRN-998877', N'Active', N'["33333333-3333-3333-3333-333333333333"]', @now);

            INSERT INTO [Identity].[Branches] ([Id], [CompanyId], [Name], [Address], [Status], [CreatedAtUtc])
            VALUES (@branchId, @compId, N'Gulberg Flagship', N'MM Alam Road, Lahore', N'Active', @now);

            INSERT INTO [Identity].[Roles] ([Id], [Name], [PermissionIds], [CreatedAtUtc])
            VALUES (@roleId, N'Cashier', N'[]', @now);

            INSERT INTO [Identity].[Users] ([Id], [Email], [UserName], [DisplayName], [Status], [RoleIds], [CreatedAtUtc], [BranchId], [CompanyId])
            VALUES (@userId, N'cashier1@clovent.local', N'cashier1', N'Ayesha Cashier', N'Active', N'["44444444-4444-4444-4444-444444444444"]', @now, @branchId, @compId);

            -- Catalog (1.2.2 schema: no DefaultTaxProfileId, ItemType, IsAvailable)
            INSERT INTO [Catalog].[ProductCategories] ([Id], [Name], [ParentCategoryId], [Status], [CreatedAtUtc], [ColorHex], [SortOrder])
            VALUES (@catId, N'Charcoal Grill', NULL, N'Active', @now, N'#D9534F', 1);

            INSERT INTO [Catalog].[Products] ([Id], [Name], [Sku], [CategoryId], [GroupId], [BrandId], [BaseUnitOfMeasureId], [TaxConfiguration], [Status], [CreatedAtUtc])
            VALUES
                (@prod1Id, N'Chicken Tikka Platter', N'SKU-TIKKA-01', @catId, NULL, NULL, @uomId, N'Standard', N'Active', @now),
                (@prod2Id, N'Mint Margarita', N'SKU-MINT-02', @catId, NULL, NULL, @uomId, N'Standard', N'Active', @now);

            INSERT INTO [Catalog].[ProductVariants] ([Id], [ProductId], [Name], [Sku], [UnitOfMeasureId], [Status], [CreatedAtUtc], [SortOrder])
            VALUES
                (@var1Id, @prod1Id, N'Full Platter', N'SKU-TIKKA-01-F', @uomId, N'Active', @now, 1),
                (@var2Id, @prod2Id, N'Regular Glass', N'SKU-MINT-02-R', @uomId, N'Active', @now, 2);

            -- Inventory
            INSERT INTO [Inventory].[InventoryTransactions] ([Id], [WarehouseId], [ProductVariantId], [TransactionType], [Quantity], [ReferenceType], [ReferenceId], [Notes], [OccurredAtUtc])
            VALUES
                (NEWID(), @whId, @var1Id, N'StockIn', 50.0000, N'OpeningStock', @whId, N'Initial platter stock', 1759838400000),
                (NEWID(), @whId, @var1Id, N'SaleDeduction', -2.0000, N'Order', @order1Id, N'Order 1001 deduction', 1759838500000);

            -- Restaurant (1.2.2 schema: no CompanyId on Customers/CustomerLedgerEntries)
            INSERT INTO [Restaurant].[Customers] ([Id], [Code], [Name], [MobileNumber], [Address], [Email], [OpeningBalance], [CreditLimit], [OutstandingBalance], [IsActive], [Notes], [CreatedAtUtc], [UpdatedAtUtc], [IsDefault], [IsCreditAllowed])
            VALUES
                (@cust1Id, N'CUST-000', N'Walk-In Customer', N'0000-0000000', N'N/A', NULL, 0.00, 0.00, 0.00, 1, N'Default walk-in', @now, @now, 1, 0),
                (@cust2Id, N'CUST-101', N'Ali Khan', N'0300-1234567', N'Model Town, Lahore', N'ali@example.com', 500.00, 10000.00, 1500.00, 1, N'Corporate account', @now, @now, 0, 1);

            INSERT INTO [Restaurant].[CustomerLedgerEntries] ([Id], [CustomerId], [Date], [Reference], [Description], [Debit], [Credit], [RunningBalance], [PaymentMethod], [ShiftId])
            VALUES
                (NEWID(), @cust2Id, @now, N'ORD-1002', N'Credit sale #1002', 1000.00, 0.00, 1500.00, N'On Account', @shift1Id);

            INSERT INTO [Restaurant].[Tables] ([Id], [DiningAreaId], [Code], [Capacity], [Status], [OccupancyStatus], [CreatedAtUtc], [Name])
            VALUES (@table1Id, @areaId, N'T-01', 4, N'Active', N'Available', @now, N'Table 01');

            INSERT INTO [Restaurant].[Shifts] ([Id], [BranchId], [CashierId], [CashierName], [CashVariance], [ClosedAtUtc], [CountedCash], [CreatedAtUtc], [ExpectedCash], [Notes], [OpenedAtUtc], [ShiftNumber], [StartingCash], [Status], [TerminalId], [UpdatedAtUtc], [VarianceReason], [WarehouseId])
            VALUES (@shift1Id, @branchId, @userId, N'Ayesha Cashier', 0.00, NULL, 0.00, @now, 7000.00, N'Morning shift', @now, 1, 5000.00, N'Open', @term1Id, @now, NULL, @whId);

            INSERT INTO [Restaurant].[PaymentMethods] ([Id], [Name], [Status], [CreatedAtUtc])
            VALUES
                (@pmCashId, N'Cash', N'Active', @now),
                (@pmCardId, N'Card', N'Active', @now);

            INSERT INTO [Restaurant].[Orders] ([Id], [OrderNumber], [OrderType], [Status], [TableId], [WarehouseId], [Notes], [CustomerNotes], [OrderLineIds], [DiscountIds], [ServiceChargeIds], [PaymentIds], [CreatedAtUtc], [UpdatedAtUtc], [DailySalesNumber], [CustomerId], [DeliveryFee], [DeliveryStatus], [OrderSource])
            VALUES
                (@order1Id, N'ORD-1001', N'DineIn', N'Completed', @table1Id, @whId, N'Completed dine-in', NULL, N'[]', N'[]', N'[]', N'[]', @now, @now, 1, @cust1Id, 0.00, N'None', N'WalkIn'),
                (@order2Id, N'ORD-1002', N'TakeAway', N'Completed', NULL, @whId, N'Credit takeaway', NULL, N'[]', N'[]', N'[]', N'[]', @now, @now, 2, @cust2Id, 0.00, N'None', N'WalkIn');

            INSERT INTO [Restaurant].[OrderLines] ([Id], [OrderId], [ProductVariantId], [Quantity], [UnitPrice], [TaxRatePercentage], [TaxIsInclusive], [Notes], [IsVoided], [CreatedAtUtc], [IsPriceOverridden], [OriginalUnitPrice])
            VALUES
                (NEWID(), @order1Id, @var1Id, 2.0000, 1000.00, 16.00, 0, NULL, 0, @now, 0, 1000.00),
                (NEWID(), @order2Id, @var2Id, 4.0000, 250.00, 16.00, 1, NULL, 0, @now, 0, 250.00);

            INSERT INTO [Restaurant].[Payments] ([Id], [OrderId], [PaymentMethodId], [Amount], [IsVoided], [CreatedAtUtc], [ShiftId], [IdempotencyKey])
            VALUES
                (NEWID(), @order1Id, @pmCashId, 2320.00, 0, @now, @shift1Id, N'idem-1001'),
                (NEWID(), @order2Id, @pmCardId, 1000.00, 0, @now, @shift1Id, N'idem-1002');
            """;
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<RestaurantDataSnapshot> CaptureSnapshotAsync(string connectionString)
    {
        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT
                (SELECT COUNT(*) FROM [Identity].[Organizations]),
                (SELECT COUNT(*) FROM [Identity].[Companies]),
                (SELECT COUNT(*) FROM [Identity].[Branches]),
                (SELECT COUNT(*) FROM [Identity].[Users]),
                (SELECT COUNT(*) FROM [Catalog].[ProductCategories]),
                (SELECT COUNT(*) FROM [Catalog].[Products]),
                (SELECT COUNT(*) FROM [Catalog].[ProductVariants]),
                (SELECT COUNT(*) FROM [Inventory].[InventoryTransactions]),
                (SELECT COALESCE(SUM([Quantity]), 0.0) FROM [Inventory].[InventoryTransactions]),
                (SELECT COUNT(*) FROM [Restaurant].[Customers]),
                (SELECT COUNT(*) FROM [Restaurant].[CustomerLedgerEntries]),
                (SELECT COALESCE(SUM([Debit]), 0.0) FROM [Restaurant].[CustomerLedgerEntries]),
                (SELECT COALESCE(SUM([Credit]), 0.0) FROM [Restaurant].[CustomerLedgerEntries]),
                (SELECT COUNT(*) FROM [Restaurant].[Tables]),
                (SELECT COUNT(*) FROM [Restaurant].[Shifts]),
                (SELECT COUNT(*) FROM [Restaurant].[Orders]),
                (SELECT COUNT(*) FROM [Restaurant].[OrderLines]),
                (SELECT COALESCE(SUM([Quantity] * [UnitPrice]), 0.0) FROM [Restaurant].[OrderLines] WHERE [IsVoided] = 0),
                (SELECT COUNT(*) FROM [Restaurant].[Payments]),
                (SELECT COALESCE(SUM([Amount]), 0.0) FROM [Restaurant].[Payments] WHERE [IsVoided] = 0),
                (
                    (SELECT COUNT(*) FROM [Authentication].[__EFMigrationsHistory]) +
                    (SELECT COUNT(*) FROM [Identity].[__EFMigrationsHistory]) +
                    (SELECT COUNT(*) FROM [MasterData].[__EFMigrationsHistory]) +
                    (SELECT COUNT(*) FROM [Catalog].[__EFMigrationsHistory]) +
                    (SELECT COUNT(*) FROM [Inventory].[__EFMigrationsHistory]) +
                    (SELECT COUNT(*) FROM [Restaurant].[__EFMigrationsHistory])
                );
            """;
        await using var reader = await cmd.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return new RestaurantDataSnapshot(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetInt32(2),
            reader.GetInt32(3),
            reader.GetInt32(4),
            reader.GetInt32(5),
            reader.GetInt32(6),
            reader.GetInt32(7),
            reader.GetDecimal(8),
            reader.GetInt32(9),
            reader.GetInt32(10),
            reader.GetDecimal(11),
            reader.GetDecimal(12),
            reader.GetInt32(13),
            reader.GetInt32(14),
            reader.GetInt32(15),
            reader.GetInt32(16),
            reader.GetDecimal(17),
            reader.GetInt32(18),
            reader.GetDecimal(19),
            reader.GetInt32(20));
    }

    private static async Task DropDatabaseIfExistsAsync(string dbName)
    {
        try
        {
            SqlConnection.ClearAllPools();
            await using var conn = new SqlConnection(BuildMasterConnectionString());
            await conn.OpenAsync();
            var escaped = dbName.Replace("]", "]]");
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""
                IF DB_ID(@db) IS NOT NULL
                BEGIN
                    ALTER DATABASE [{escaped}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{escaped}];
                END;
                """;
            cmd.Parameters.AddWithValue("@db", dbName);
            await cmd.ExecuteNonQueryAsync();
        }
        catch
        {
            // Best-effort cleanup
        }
    }

    [Fact]
    public async Task Upgrade_From122To130Rc2_WithRealisticRestaurantData_PreservesAllDataAndTotals()
    {
        var suffix = Guid.NewGuid().ToString("N")[..10];
        var dbName = $"CBOS_Disposable_Task32_Upg_{suffix}";
        var cs = BuildConnectionString(dbName);
        var tempHistoryPath = Path.Combine(Path.GetTempPath(), $"cbos-task32-hist-upg-{suffix}.json");
        string? backupPath = null;

        try
        {
            await CreateEmptyDisposableDatabaseAsync(dbName);
            await MigrateDatabaseTo122Async(cs);
            await SeedRealistic122RestaurantDataAsync(cs);

            var validator = new DatabaseSchemaCompatibilityValidator();
            var preCompat = await validator.ValidateCompatibilityAsync(cs);
            Assert.Equal(SchemaCompatibilityStatus.DatabaseTooOld, preCompat.Status);
            Assert.Equal(10, preCompat.PendingMigrations.Count);
            Assert.Contains("20261128180000_AddRecipesTable", preCompat.PendingMigrations);

            var preSnapshot = await CaptureSnapshotAsync(cs);
            Assert.Equal(27, preSnapshot.TotalMigrations);
            Assert.Equal(2, preSnapshot.Orders);
            Assert.Equal(3000.00m, preSnapshot.OrderLineGrossSum);
            Assert.Equal(3320.00m, preSnapshot.PaymentAmountSum);
            Assert.Equal(48.0000m, preSnapshot.InventoryQuantitySum);

            // Create verified pre-upgrade COPY_ONLY backup
            var backupService = new DatabaseBackupService(historyStore: new BackupHistoryStore(tempHistoryPath));
            var (backupOk, createdPath, backupMsg) = await backupService.CreateBackupAsync(cs);
            Assert.True(backupOk, backupMsg);
            backupPath = createdPath;

            // Execute production upgrade path
            var provisioning = new DatabaseProvisioningService();
            var (upgraded, upgradeMsg) = await provisioning.ApplyMigrationsAsync(cs);
            Assert.True(upgraded, upgradeMsg);

            // Verify schema compatibility & migration count
            var postCompat = await validator.ValidateCompatibilityAsync(cs);
            Assert.Equal(SchemaCompatibilityStatus.Compatible, postCompat.Status);
            Assert.Empty(postCompat.PendingMigrations);
            Assert.Empty(postCompat.UnknownMigrations);

            var postSnapshot = await CaptureSnapshotAsync(cs);
            Assert.Equal(37, postSnapshot.TotalMigrations);
            Assert.True(postSnapshot.Customers >= preSnapshot.Customers, "All pre-upgrade customers must be preserved.");
            Assert.Equal(
                preSnapshot with { TotalMigrations = 37, Customers = postSnapshot.Customers },
                postSnapshot);

            // Verify new 1.3.0 tables exist, seeded customers are intact, and legacy customer ownership was NOT invented
            await using (var conn = new SqlConnection(cs))
            {
                await conn.OpenAsync();
                await using var custCheckCmd = conn.CreateCommand();
                custCheckCmd.CommandText = "SELECT COUNT(*) FROM [Restaurant].[Customers] WHERE [Code] IN (N'CUST-000', N'CUST-101') AND [OutstandingBalance] IN (0.00, 1500.00);";
                Assert.Equal(2, Convert.ToInt32(await custCheckCmd.ExecuteScalarAsync()));
                await using var checkCmd = conn.CreateCommand();
                checkCmd.CommandText = """
                    SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES
                    WHERE (TABLE_SCHEMA = 'Catalog' AND TABLE_NAME = 'TaxProfiles')
                       OR (TABLE_SCHEMA = 'MasterData' AND TABLE_NAME = 'SupportScriptExecutionAudit')
                       OR (TABLE_SCHEMA = 'Restaurant' AND TABLE_NAME IN ('Refunds', 'RefundLines', 'QuickBooksSyncMaps', 'SyncInboxRecords', 'SyncConflicts', 'TerminalShiftSyncSummaries', 'CustomerCompanyOwnershipMap'));
                    """;
                Assert.Equal(9, Convert.ToInt32(await checkCmd.ExecuteScalarAsync()));

                await using var nullOwnerCmd = conn.CreateCommand();
                nullOwnerCmd.CommandText = "SELECT COUNT(*) FROM [Restaurant].[Customers] WHERE [CompanyId] IS NOT NULL;";
                Assert.Equal(0, Convert.ToInt32(await nullOwnerCmd.ExecuteScalarAsync()));

                // Verify trigger blocks unapproved legacy ownership assignment
                await using var trigCmd = conn.CreateCommand();
                trigCmd.CommandText = "UPDATE [Restaurant].[Customers] SET [CompanyId] = '22222222-2222-2222-2222-222222222222' WHERE [Code] = N'CUST-101';";
                var sqlEx = await Assert.ThrowsAsync<SqlException>(() => trigCmd.ExecuteNonQueryAsync());
                Assert.Equal(51015, sqlEx.Number);
            }

            // Idempotency: re-running ApplyMigrationsAsync on already-upgraded DB preserves everything
            var (reMigrated, reMsg) = await provisioning.ApplyMigrationsAsync(cs);
            Assert.True(reMigrated, reMsg);
            var idempotentSnapshot = await CaptureSnapshotAsync(cs);
            Assert.Equal(postSnapshot, idempotentSnapshot);
        }
        finally
        {
            await DropDatabaseIfExistsAsync(dbName);
            if (!string.IsNullOrEmpty(backupPath) && File.Exists(backupPath))
            {
                try { File.Delete(backupPath); } catch { }
            }
            if (File.Exists(tempHistoryPath))
            {
                try { File.Delete(tempHistoryPath); } catch { }
            }
        }
    }

    [Fact]
    public async Task Upgrade_FailedMigrationMidway_RestoresExactPreUpgradeStateFromBackup()
    {
        var suffix = Guid.NewGuid().ToString("N")[..10];
        var dbName = $"CBOS_Disposable_Task32_Fail_{suffix}";
        var cs = BuildConnectionString(dbName);
        var tempHistoryPath = Path.Combine(Path.GetTempPath(), $"cbos-task32-hist-fail-{suffix}.json");
        string? backupPath = null;
        string? safetyBackupPath = null;

        try
        {
            await CreateEmptyDisposableDatabaseAsync(dbName);
            await MigrateDatabaseTo122Async(cs);
            await SeedRealistic122RestaurantDataAsync(cs);
            var preSnapshot = await CaptureSnapshotAsync(cs);

            // 1. Pre-upgrade verified COPY_ONLY backup
            var backupService = new DatabaseBackupService(historyStore: new BackupHistoryStore(tempHistoryPath));
            var (backupOk, createdPath, backupMsg) = await backupService.CreateBackupAsync(cs);
            Assert.True(backupOk, backupMsg);
            backupPath = createdPath;

            // 2. Inject conflicting [Restaurant].[Refunds] table to force mid-upgrade failure
            await using (var conn = new SqlConnection(cs))
            {
                await conn.OpenAsync();
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = "CREATE TABLE [Restaurant].[Refunds] ([Id] INT NOT NULL PRIMARY KEY);";
                await cmd.ExecuteNonQueryAsync();
            }

            // 3. Attempt upgrade -> must fail in Restaurant context after Catalog/Inventory/MasterData succeed
            var provisioning = new DatabaseProvisioningService();
            var (migrated, migrateMsg) = await provisioning.ApplyMigrationsAsync(cs);
            Assert.False(migrated);
            Assert.Contains("Refunds", migrateMsg, StringComparison.OrdinalIgnoreCase);

            var partialCompat = await new DatabaseSchemaCompatibilityValidator().ValidateCompatibilityAsync(cs);
            Assert.Equal(SchemaCompatibilityStatus.DatabaseTooOld, partialCompat.Status);

            // 4. Recover via RestoreDatabaseAsync using pre-upgrade backup
            var restoreResult = await backupService.RestoreDatabaseAsync(
                cs,
                backupPath,
                targetDatabaseName: dbName,
                createPreRestoreSafetyBackup: true);
            Assert.True(restoreResult.Success, restoreResult.Message);
            safetyBackupPath = restoreResult.SafetyBackupPath;

            // 5. Verify exact 1.2.2 state restored
            var restoredSnapshot = await CaptureSnapshotAsync(cs);
            Assert.Equal(preSnapshot, restoredSnapshot);
            Assert.Equal(27, restoredSnapshot.TotalMigrations);

            await using (var conn = new SqlConnection(cs))
            {
                await conn.OpenAsync();
                await using var checkCmd = conn.CreateCommand();
                checkCmd.CommandText = "SELECT CASE WHEN OBJECT_ID(N'[Restaurant].[Refunds]', N'U') IS NULL THEN 0 ELSE 1 END;";
                Assert.Equal(0, Convert.ToInt32(await checkCmd.ExecuteScalarAsync()));
            }
        }
        finally
        {
            await DropDatabaseIfExistsAsync(dbName);
            foreach (var p in new[] { backupPath, safetyBackupPath, tempHistoryPath })
            {
                if (!string.IsNullOrEmpty(p) && File.Exists(p))
                {
                    try { File.Delete(p); } catch { }
                }
            }
        }
    }

    [Fact]
    public async Task SchemaCompatibility_DatabaseNewer_DetectsUnknownFutureMigrationAndBlocksDowngrade()
    {
        var suffix = Guid.NewGuid().ToString("N")[..10];
        var dbName = $"CBOS_Disposable_Task32_New_{suffix}";
        var cs = BuildConnectionString(dbName);

        try
        {
            await CreateEmptyDisposableDatabaseAsync(dbName);
            var provisioning = new DatabaseProvisioningService();
            var (ok, msg) = await provisioning.ApplyMigrationsAsync(cs);
            Assert.True(ok, msg);

            await using (var conn = new SqlConnection(cs))
            {
                await conn.OpenAsync();
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = "INSERT INTO [Restaurant].[__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES (N'20990101000000_FutureRelease', N'10.0.10');";
                await cmd.ExecuteNonQueryAsync();
            }

            var validator = new DatabaseSchemaCompatibilityValidator();
            var result = await validator.ValidateCompatibilityAsync(cs);
            Assert.Equal(SchemaCompatibilityStatus.DatabaseNewer, result.Status);
            Assert.False(result.IsCompatible);
            Assert.Contains("20990101000000_FutureRelease", result.UnknownMigrations);
        }
        finally
        {
            await DropDatabaseIfExistsAsync(dbName);
        }
    }

    [Fact]
    public void SettingsAndConfigPreservation_IsolatedScope_PreservesDpapiAndLocalSettings()
    {
        var qaRoot = Path.Combine(Path.GetTempPath(), $"cbos-task32-cfg-{Guid.NewGuid():N}");
        var configDir = Path.Combine(qaRoot, "Config");
        Directory.CreateDirectory(configDir);
        var qaDb = $"CBOS_QA_Cfg_{Guid.NewGuid():N}";
        var connStr = $"Server=.;Database={qaDb};Trusted_Connection=True;TrustServerCertificate=True;";
        var machineCfgPath = Path.Combine(configDir, "machine.database.config.json");
        var userCfgPath = Path.Combine(configDir, "user.database.config.json");

        try
        {
            DatabaseSecretStore.SetTestingOverrides(userCfgPath, machineCfgPath);
            DatabaseSecretStore.Save(new DatabaseConnectionSettings
            {
                Server = ".",
                Database = qaDb,
                UseWindowsAuthentication = false,
                UserId = "cbos_svc",
                PlainTextPassword = "PreservedPassword!2026",
                TrustServerCertificate = true,
                ConnectionTimeout = 20
            }, machineLevel: true);

            var loadedDb = DatabaseSecretStore.Load();
            Assert.NotNull(loadedDb);
            Assert.Equal(".", loadedDb!.Server);
            Assert.Equal(qaDb, loadedDb.Database);
            Assert.False(loadedDb.UseWindowsAuthentication);
            Assert.Equal("cbos_svc", loadedDb.UserId);
            Assert.Equal("PreservedPassword!2026", DatabaseSecretStore.Unprotect(loadedDb.EncryptedPassword));

            using var scope = CbosInstanceScope.EnterQaScopeForTesting(qaRoot, connStr, $".|{qaDb}");

            CompanyDisplaySettingsStore.Save(new CompanyDisplaySettings
            {
                DateFormat = "yyyy-MM-dd",
                TimeFormat = "24 Hour",
                QuantityPrecision = 3
            });

            CommissioningStateService.SaveMarker(new CommissioningMarker
            {
                DatabaseName = qaDb,
                OrganizationName = "Lahore Hospitality Group",
                CompanyName = "Clovent Grill & Kitchen",
                BranchName = "Gulberg Flagship",
                TerminalName = "POS-01"
            });

            var loadedDisplay = CompanyDisplaySettingsStore.Load();
            Assert.Equal("yyyy-MM-dd", loadedDisplay.DateFormat);
            Assert.Equal("24 Hour", loadedDisplay.TimeFormat);
            Assert.Equal(3, loadedDisplay.QuantityPrecision);

            var marker = CommissioningStateService.LoadMarker();
            Assert.NotNull(marker);
            Assert.Equal("Lahore Hospitality Group", marker!.OrganizationName);
            Assert.Equal("POS-01", marker.TerminalName);
        }
        finally
        {
            DatabaseSecretStore.ResetTestingOverrides();
            if (Directory.Exists(qaRoot))
            {
                try { Directory.Delete(qaRoot, true); } catch { }
            }
        }
    }
}
