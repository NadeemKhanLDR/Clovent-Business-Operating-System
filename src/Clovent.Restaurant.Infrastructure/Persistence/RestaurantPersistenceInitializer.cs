using Clovent.Platform.Bootstrap;
using Microsoft.EntityFrameworkCore;

namespace Clovent.Restaurant.Infrastructure.Persistence;

/// <summary>Applies pending EF Core migrations for <see cref="RestaurantDbContext"/> at startup.</summary>
public sealed class RestaurantPersistenceInitializer(RestaurantDbContext dbContext) : IPersistenceInitializer
{
    /// <inheritdoc/>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.IsSqlServer())
        {
            await dbContext.Database.MigrateAsync(cancellationToken);

            // 1. Schema DDL: Ensure tables, columns, and indexes exist before compiling and executing DML
            const string schemaSql = """
            IF OBJECT_ID(N'[Restaurant].[MenuPlans]', N'U') IS NULL
                AND OBJECT_ID(N'[Identity].[Companies]', N'U') IS NOT NULL
                AND OBJECT_ID(N'[Identity].[Branches]', N'U') IS NOT NULL
            BEGIN
                CREATE TABLE [Restaurant].[MenuPlans] (
                    [CompanyId] uniqueidentifier NOT NULL,
                    [BranchId] uniqueidentifier NOT NULL,
                    [BusinessDate] date NOT NULL,
                    [Payload] nvarchar(max) NOT NULL,
                    [CreatedBy] uniqueidentifier NOT NULL,
                    [CreatedDate] datetimeoffset NOT NULL CONSTRAINT [DF_MenuPlans_CreatedDate] DEFAULT SYSUTCDATETIME(),
                    [ModifiedBy] uniqueidentifier NOT NULL,
                    [ModifiedDate] datetimeoffset NOT NULL CONSTRAINT [DF_MenuPlans_ModifiedDate] DEFAULT SYSUTCDATETIME(),
                    [Revision] rowversion NOT NULL,
                    CONSTRAINT [PK_MenuPlans] PRIMARY KEY ([CompanyId], [BranchId], [BusinessDate]),
                    CONSTRAINT [CK_MenuPlans_Payload] CHECK (ISJSON([Payload]) = 1),
                    CONSTRAINT [FK_MenuPlans_Companies] FOREIGN KEY ([CompanyId]) REFERENCES [Identity].[Companies] ([Id]),
                    CONSTRAINT [FK_MenuPlans_Branches] FOREIGN KEY ([BranchId]) REFERENCES [Identity].[Branches] ([Id])
                );
            END

            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[Shifts]'))
            BEGIN
                CREATE TABLE [Restaurant].[Shifts] (
                    [Id] uniqueidentifier NOT NULL,
                    [BranchId] uniqueidentifier NOT NULL,
                    [CashierId] uniqueidentifier NOT NULL,
                    [CashierName] nvarchar(150) NOT NULL,
                    [CashVariance] decimal(18,2) NOT NULL,
                    [ClosedAtUtc] datetimeoffset NULL,
                    [CountedCash] decimal(18,2) NOT NULL,
                    [CreatedAtUtc] datetimeoffset NOT NULL,
                    [ExpectedCash] decimal(18,2) NOT NULL,
                    [Notes] nvarchar(1000) NULL,
                    [OpenedAtUtc] datetimeoffset NOT NULL,
                    [ShiftNumber] int NOT NULL,
                    [StartingCash] decimal(18,2) NOT NULL,
                    [Status] nvarchar(20) NOT NULL,
                    [TerminalId] uniqueidentifier NOT NULL,
                    [UpdatedAtUtc] datetimeoffset NOT NULL,
                    [VarianceReason] nvarchar(500) NULL,
                    [WarehouseId] uniqueidentifier NOT NULL,
                    CONSTRAINT [PK_Shifts] PRIMARY KEY ([Id])
                );

                CREATE UNIQUE INDEX [IX_Shifts_ShiftNumber] ON [Restaurant].[Shifts] ([ShiftNumber]);
                CREATE INDEX [IX_Shifts_CashierId] ON [Restaurant].[Shifts] ([CashierId]);
                CREATE INDEX [IX_Shifts_Status] ON [Restaurant].[Shifts] ([Status]);
                CREATE INDEX [IX_Shifts_TerminalId] ON [Restaurant].[Shifts] ([TerminalId]);
            END

            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[CashMovements]'))
            BEGIN
                CREATE TABLE [Restaurant].[CashMovements] (
                    [Id] uniqueidentifier NOT NULL,
                    [Amount] decimal(18,2) NOT NULL,
                    [Notes] nvarchar(500) NULL,
                    [Reason] nvarchar(250) NOT NULL,
                    [ShiftId] uniqueidentifier NOT NULL,
                    [TimestampUtc] datetimeoffset NOT NULL,
                    [Type] nvarchar(20) NOT NULL,
                    [UserId] uniqueidentifier NOT NULL,
                    CONSTRAINT [PK_CashMovements] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_CashMovements_Shifts_ShiftId] FOREIGN KEY ([ShiftId]) REFERENCES [Restaurant].[Shifts] ([Id]) ON DELETE CASCADE
                );

                CREATE INDEX [IX_CashMovements_ShiftId] ON [Restaurant].[CashMovements] ([ShiftId]);
            END

            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[AttendanceSessions]'))
            BEGIN
                CREATE TABLE [Restaurant].[AttendanceSessions] (
                    [Id] uniqueidentifier NOT NULL,
                    [UserId] uniqueidentifier NOT NULL,
                    [UserName] nvarchar(150) NOT NULL,
                    [BranchId] uniqueidentifier NOT NULL,
                    [BranchName] nvarchar(150) NULL,
                    [PunchInTerminalId] uniqueidentifier NULL,
                    [PunchOutTerminalId] uniqueidentifier NULL,
                    [PunchInAtUtc] datetimeoffset NOT NULL,
                    [PunchOutAtUtc] datetimeoffset NULL,
                    [Status] nvarchar(20) NOT NULL,
                    [Notes] nvarchar(1000) NULL,
                    [CreatedAtUtc] datetimeoffset NOT NULL,
                    [UpdatedAtUtc] datetimeoffset NOT NULL,
                    CONSTRAINT [PK_AttendanceSessions] PRIMARY KEY ([Id])
                );

                CREATE UNIQUE INDEX [IX_AttendanceSessions_UserId_Open] ON [Restaurant].[AttendanceSessions] ([UserId]) WHERE [PunchOutAtUtc] IS NULL;
                CREATE INDEX [IX_AttendanceSessions_UserId] ON [Restaurant].[AttendanceSessions] ([UserId]);
                CREATE INDEX [IX_AttendanceSessions_BranchId] ON [Restaurant].[AttendanceSessions] ([BranchId]);
                CREATE INDEX [IX_AttendanceSessions_Status] ON [Restaurant].[AttendanceSessions] ([Status]);
                CREATE INDEX [IX_AttendanceSessions_PunchInAtUtc] ON [Restaurant].[AttendanceSessions] ([PunchInAtUtc]);
            END

            IF EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[Payments]'))
            BEGIN
                IF NOT EXISTS (
                    SELECT 1 FROM sys.columns 
                    WHERE object_id = OBJECT_ID(N'[Restaurant].[Payments]') 
                    AND name = 'ShiftId'
                )
                BEGIN
                    ALTER TABLE [Restaurant].[Payments] ADD [ShiftId] UNIQUEIDENTIFIER NULL;
                END

                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes 
                    WHERE name = 'IX_Payments_ShiftId' 
                    AND object_id = OBJECT_ID(N'[Restaurant].[Payments]')
                )
                BEGIN
                    CREATE INDEX [IX_Payments_ShiftId] ON [Restaurant].[Payments] ([ShiftId]);
                END
            END

            IF EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[Customers]'))
            BEGIN
                IF NOT EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID(N'[Restaurant].[Customers]')
                    AND name = 'IsDefault'
                )
                BEGIN
                    ALTER TABLE [Restaurant].[Customers] ADD [IsDefault] bit NOT NULL CONSTRAINT [DF_Customers_IsDefault] DEFAULT 0;
                END

                IF NOT EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID(N'[Restaurant].[Customers]')
                    AND name = 'IsCreditAllowed'
                )
                BEGIN
                    ALTER TABLE [Restaurant].[Customers] ADD [IsCreditAllowed] bit NOT NULL CONSTRAINT [DF_Customers_IsCreditAllowed] DEFAULT 1;
                END
            END

            -- Ensure CustomerPaymentAllocations table exists
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[CustomerPaymentAllocations]'))
            BEGIN
                CREATE TABLE [Restaurant].[CustomerPaymentAllocations] (
                    [Id] uniqueidentifier NOT NULL,
                    [CustomerId] uniqueidentifier NOT NULL,
                    [OrderId] uniqueidentifier NOT NULL,
                    [CustomerLedgerEntryId] uniqueidentifier NULL,
                    [Amount] decimal(18,2) NOT NULL,
                    [AllocatedAtUtc] datetimeoffset NOT NULL,
                    [Notes] nvarchar(500) NULL,
                    CONSTRAINT [PK_CustomerPaymentAllocations] PRIMARY KEY ([Id])
                );

                CREATE INDEX [IX_CustomerPaymentAllocations_CustomerId] ON [Restaurant].[CustomerPaymentAllocations] ([CustomerId]);
                CREATE INDEX [IX_CustomerPaymentAllocations_OrderId] ON [Restaurant].[CustomerPaymentAllocations] ([OrderId]);
                CREATE INDEX [IX_CustomerPaymentAllocations_CustomerLedgerEntryId] ON [Restaurant].[CustomerPaymentAllocations] ([CustomerLedgerEntryId]);
            END

            -- Ensure ShiftId and PaymentMethod columns exist on CustomerLedgerEntries
            IF EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[CustomerLedgerEntries]'))
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[CustomerLedgerEntries]') AND name = 'ShiftId')
                BEGIN
                    ALTER TABLE [Restaurant].[CustomerLedgerEntries] ADD [ShiftId] uniqueidentifier NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[CustomerLedgerEntries]') AND name = 'PaymentMethod')
                BEGIN
                    ALTER TABLE [Restaurant].[CustomerLedgerEntries] ADD [PaymentMethod] nvarchar(50) NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CustomerLedgerEntries_ShiftId' AND object_id = OBJECT_ID(N'[Restaurant].[CustomerLedgerEntries]'))
                BEGIN
                    CREATE INDEX [IX_CustomerLedgerEntries_ShiftId] ON [Restaurant].[CustomerLedgerEntries] ([ShiftId]);
                END
            END

            -- Ensure Delivery columns exist on Orders
            IF EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[Orders]'))
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[Orders]') AND name = 'OrderSource')
                BEGIN
                    ALTER TABLE [Restaurant].[Orders] ADD [OrderSource] nvarchar(30) NOT NULL CONSTRAINT [DF_Orders_OrderSource] DEFAULT 'WalkIn';
                END

                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[Orders]') AND name = 'DeliveryStatus')
                BEGIN
                    ALTER TABLE [Restaurant].[Orders] ADD [DeliveryStatus] nvarchar(30) NOT NULL CONSTRAINT [DF_Orders_DeliveryStatus] DEFAULT 'None';
                END

                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[Orders]') AND name = 'DeliveryCustomerName')
                BEGIN
                    ALTER TABLE [Restaurant].[Orders] ADD [DeliveryCustomerName] nvarchar(150) NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[Orders]') AND name = 'DeliveryPhone')
                BEGIN
                    ALTER TABLE [Restaurant].[Orders] ADD [DeliveryPhone] nvarchar(50) NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[Orders]') AND name = 'DeliveryAddress')
                BEGIN
                    ALTER TABLE [Restaurant].[Orders] ADD [DeliveryAddress] nvarchar(500) NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[Orders]') AND name = 'DeliveryNotes')
                BEGIN
                    ALTER TABLE [Restaurant].[Orders] ADD [DeliveryNotes] nvarchar(500) NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[Orders]') AND name = 'DeliveryFee')
                BEGIN
                    ALTER TABLE [Restaurant].[Orders] ADD [DeliveryFee] decimal(18,2) NOT NULL CONSTRAINT [DF_Orders_DeliveryFee] DEFAULT 0.00;
                END

                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[Orders]') AND name = 'RiderName')
                BEGIN
                    ALTER TABLE [Restaurant].[Orders] ADD [RiderName] nvarchar(150) NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[Orders]') AND name = 'RiderPhone')
                BEGIN
                    ALTER TABLE [Restaurant].[Orders] ADD [RiderPhone] nvarchar(50) NULL;
                END
            END

            -- Ensure ShiftId and TerminalId columns exist on Refunds
            IF EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[Refunds]'))
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[Refunds]') AND name = 'ShiftId')
                BEGIN
                    ALTER TABLE [Restaurant].[Refunds] ADD [ShiftId] uniqueidentifier NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Restaurant].[Refunds]') AND name = 'TerminalId')
                BEGIN
                    ALTER TABLE [Restaurant].[Refunds] ADD [TerminalId] uniqueidentifier NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Refunds_ShiftId' AND object_id = OBJECT_ID(N'[Restaurant].[Refunds]'))
                BEGIN
                    CREATE INDEX [IX_Refunds_ShiftId] ON [Restaurant].[Refunds] ([ShiftId]);
                END

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Refunds_TerminalId' AND object_id = OBJECT_ID(N'[Restaurant].[Refunds]'))
                BEGIN
                    CREATE INDEX [IX_Refunds_TerminalId] ON [Restaurant].[Refunds] ([TerminalId]);
                END
            END

            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[QuickBooksSyncMaps]'))
            BEGIN
                CREATE TABLE [Restaurant].[QuickBooksSyncMaps] (
                    [Id] uniqueidentifier NOT NULL,
                    [LocalEntityId] uniqueidentifier NOT NULL,
                    [EntityType] nvarchar(50) NOT NULL,
                    [QuickBooksTxnId] nvarchar(100) NULL,
                    [QuickBooksDocNumber] nvarchar(50) NULL,
                    [QuickBooksEditSequence] nvarchar(50) NULL,
                    [Amount] decimal(18,2) NOT NULL,
                    [Currency] nvarchar(10) NOT NULL,
                    [Status] nvarchar(30) NOT NULL,
                    [LastError] nvarchar(2000) NULL,
                    [RetryCount] int NOT NULL,
                    [CreatedAtUtc] datetimeoffset NOT NULL,
                    [SyncedAtUtc] datetimeoffset NULL,
                    [RequestPayloadJson] nvarchar(max) NULL,
                    [ResponsePayloadJson] nvarchar(max) NULL,
                    [BranchId] uniqueidentifier NULL,
                    [TerminalId] uniqueidentifier NULL,
                    [ManagerOverrideNotes] nvarchar(1000) NULL,
                    [ManagerOverrideUserId] uniqueidentifier NULL,
                    [ManagerOverrideAtUtc] datetimeoffset NULL,
                    CONSTRAINT [PK_QuickBooksSyncMaps] PRIMARY KEY ([Id])
                );
            END

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_QuickBooksSyncMaps_EntityType_LocalEntityId' AND object_id = OBJECT_ID(N'[Restaurant].[QuickBooksSyncMaps]'))
                CREATE UNIQUE INDEX [IX_QuickBooksSyncMaps_EntityType_LocalEntityId] ON [Restaurant].[QuickBooksSyncMaps] ([EntityType], [LocalEntityId]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_QuickBooksSyncMaps_QuickBooksTxnId' AND object_id = OBJECT_ID(N'[Restaurant].[QuickBooksSyncMaps]'))
                CREATE INDEX [IX_QuickBooksSyncMaps_QuickBooksTxnId] ON [Restaurant].[QuickBooksSyncMaps] ([QuickBooksTxnId]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_QuickBooksSyncMaps_Status' AND object_id = OBJECT_ID(N'[Restaurant].[QuickBooksSyncMaps]'))
                CREATE INDEX [IX_QuickBooksSyncMaps_Status] ON [Restaurant].[QuickBooksSyncMaps] ([Status]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_QuickBooksSyncMaps_CreatedAtUtc' AND object_id = OBJECT_ID(N'[Restaurant].[QuickBooksSyncMaps]'))
                CREATE INDEX [IX_QuickBooksSyncMaps_CreatedAtUtc] ON [Restaurant].[QuickBooksSyncMaps] ([CreatedAtUtc]);

            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[SyncInboxRecords]'))
            BEGIN
                CREATE TABLE [Restaurant].[SyncInboxRecords] (
                    [IdempotencyKey] nvarchar(200) NOT NULL,
                    [PacketId] uniqueidentifier NOT NULL,
                    [OrganizationId] uniqueidentifier NOT NULL,
                    [BranchId] uniqueidentifier NOT NULL,
                    [SourceTerminalId] uniqueidentifier NOT NULL,
                    [EntityKind] nvarchar(100) NOT NULL,
                    [EntityId] nvarchar(200) NOT NULL,
                    [SchemaVersion] int NOT NULL,
                    [PayloadHash] nvarchar(128) NOT NULL,
                    [PayloadJson] nvarchar(max) NOT NULL,
                    [Status] nvarchar(50) NOT NULL,
                    [ReceivedAtUtc] datetimeoffset NOT NULL,
                    [ProcessedAtUtc] datetimeoffset NULL,
                    [FailureReason] nvarchar(2000) NULL,
                    [StagedConflictId] uniqueidentifier NULL,
                    [ConcurrencyToken] nvarchar(200) NULL,
                    CONSTRAINT [PK_SyncInboxRecords] PRIMARY KEY ([IdempotencyKey])
                );
            END

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SyncInboxRecords_PacketId' AND object_id = OBJECT_ID(N'[Restaurant].[SyncInboxRecords]'))
                CREATE INDEX [IX_SyncInboxRecords_PacketId] ON [Restaurant].[SyncInboxRecords] ([PacketId]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SyncInboxRecords_Status' AND object_id = OBJECT_ID(N'[Restaurant].[SyncInboxRecords]'))
                CREATE INDEX [IX_SyncInboxRecords_Status] ON [Restaurant].[SyncInboxRecords] ([Status]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SyncInboxRecords_EntityKind_EntityId' AND object_id = OBJECT_ID(N'[Restaurant].[SyncInboxRecords]'))
                CREATE INDEX [IX_SyncInboxRecords_EntityKind_EntityId] ON [Restaurant].[SyncInboxRecords] ([EntityKind], [EntityId]);

            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[SyncConflicts]'))
            BEGIN
                CREATE TABLE [Restaurant].[SyncConflicts] (
                    [ConflictId] uniqueidentifier NOT NULL,
                    [PacketId] uniqueidentifier NOT NULL,
                    [OriginalPacketJson] nvarchar(max) NOT NULL,
                    [EntityKind] nvarchar(100) NOT NULL,
                    [EntityId] nvarchar(200) NOT NULL,
                    [SourceBranchId] uniqueidentifier NOT NULL,
                    [SourceTerminalId] uniqueidentifier NOT NULL,
                    [IncomingValue] nvarchar(500) NOT NULL,
                    [CurrentValue] nvarchar(500) NOT NULL,
                    [IncomingConcurrencyToken] nvarchar(200) NULL,
                    [CurrentConcurrencyToken] nvarchar(200) NULL,
                    [ConflictType] nvarchar(50) NOT NULL,
                    [Status] nvarchar(50) NOT NULL,
                    [ConflictReason] nvarchar(1000) NOT NULL,
                    [DetectedAtUtc] datetimeoffset NOT NULL,
                    [ReviewedAtUtc] datetimeoffset NULL,
                    [ReviewedByUserId] uniqueidentifier NULL,
                    [ResolutionNotes] nvarchar(2000) NULL,
                    [ResultingEffect] nvarchar(1000) NULL,
                    CONSTRAINT [PK_SyncConflicts] PRIMARY KEY ([ConflictId])
                );
            END

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SyncConflicts_Status' AND object_id = OBJECT_ID(N'[Restaurant].[SyncConflicts]'))
                CREATE INDEX [IX_SyncConflicts_Status] ON [Restaurant].[SyncConflicts] ([Status]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SyncConflicts_EntityKind_EntityId' AND object_id = OBJECT_ID(N'[Restaurant].[SyncConflicts]'))
                CREATE INDEX [IX_SyncConflicts_EntityKind_EntityId] ON [Restaurant].[SyncConflicts] ([EntityKind], [EntityId]);

            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[TerminalShiftSyncSummaries]'))
            BEGIN
                CREATE TABLE [Restaurant].[TerminalShiftSyncSummaries] (
                    [Id] uniqueidentifier NOT NULL,
                    [BranchId] uniqueidentifier NOT NULL,
                    [TerminalId] uniqueidentifier NOT NULL,
                    [ShiftNumber] int NOT NULL,
                    [CashierId] uniqueidentifier NOT NULL,
                    [CashierName] nvarchar(200) NOT NULL,
                    [OpenedAtUtc] datetimeoffset NOT NULL,
                    [ClosedAtUtc] datetimeoffset NULL,
                    [StartingCash] decimal(18,4) NOT NULL,
                    [CountedCash] decimal(18,4) NOT NULL,
                    [ExpectedCash] decimal(18,4) NOT NULL,
                    [CashVariance] decimal(18,4) NOT NULL,
                    [NetSales] decimal(18,4) NOT NULL,
                    [TotalOrdersCount] int NOT NULL,
                    [TimestampUtc] datetimeoffset NOT NULL,
                    [ReplicatedAtUtc] datetimeoffset NOT NULL,
                    CONSTRAINT [PK_TerminalShiftSyncSummaries] PRIMARY KEY ([Id])
                );
            END

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TerminalShiftSyncSummaries_Branch_Terminal_Shift' AND object_id = OBJECT_ID(N'[Restaurant].[TerminalShiftSyncSummaries]'))
                CREATE UNIQUE INDEX [IX_TerminalShiftSyncSummaries_Branch_Terminal_Shift] ON [Restaurant].[TerminalShiftSyncSummaries] ([BranchId], [TerminalId], [ShiftNumber]);

            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[CashierAuditAlerts]'))
            BEGIN
                CREATE TABLE [Restaurant].[CashierAuditAlerts] (
                    [Id] uniqueidentifier NOT NULL,
                    [ShiftId] uniqueidentifier NULL,
                    [OrderId] uniqueidentifier NULL,
                    [CashierId] uniqueidentifier NULL,
                    [CashierName] nvarchar(200) NOT NULL,
                    [AnomalyType] nvarchar(60) NOT NULL,
                    [Severity] nvarchar(30) NOT NULL,
                    [RiskScore] decimal(5,2) NOT NULL,
                    [Description] nvarchar(1000) NOT NULL,
                    [SuspectDetailsJson] nvarchar(max) NULL,
                    [DetectedAtUtc] datetimeoffset NOT NULL,
                    [Status] nvarchar(30) NOT NULL,
                    [ReviewedBy] nvarchar(200) NULL,
                    [ReviewedAtUtc] datetimeoffset NULL,
                    [ResolutionNotes] nvarchar(1000) NULL,
                    [CreatedAtUtc] datetimeoffset NOT NULL,
                    CONSTRAINT [PK_CashierAuditAlerts] PRIMARY KEY ([Id])
                );
            END

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CashierAuditAlerts_DetectedAtUtc' AND object_id = OBJECT_ID(N'[Restaurant].[CashierAuditAlerts]'))
                CREATE INDEX [IX_CashierAuditAlerts_DetectedAtUtc] ON [Restaurant].[CashierAuditAlerts] ([DetectedAtUtc]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CashierAuditAlerts_CashierName' AND object_id = OBJECT_ID(N'[Restaurant].[CashierAuditAlerts]'))
                CREATE INDEX [IX_CashierAuditAlerts_CashierName] ON [Restaurant].[CashierAuditAlerts] ([CashierName]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CashierAuditAlerts_Status' AND object_id = OBJECT_ID(N'[Restaurant].[CashierAuditAlerts]'))
                CREATE INDEX [IX_CashierAuditAlerts_Status] ON [Restaurant].[CashierAuditAlerts] ([Status]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CashierAuditAlerts_AnomalyType' AND object_id = OBJECT_ID(N'[Restaurant].[CashierAuditAlerts]'))
                CREATE INDEX [IX_CashierAuditAlerts_AnomalyType] ON [Restaurant].[CashierAuditAlerts] ([AnomalyType]);
            """;
        await dbContext.Database.ExecuteSqlRawAsync(schemaSql, cancellationToken);

        // 2. Seed DML: Executes after schema DDL has succeeded and columns are guaranteed to exist
        const string seedSql = """
            IF EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[Customers]'))
            BEGIN
                -- Idempotently seed Walk-in Customer if code C000 does not exist
                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[Customers] WHERE [Code] = 'C000')
                BEGIN
                    EXEC sp_executesql N'
                        INSERT INTO [Restaurant].[Customers] (
                            [Id], [Code], [Name], [MobileNumber], [Address], [Email],
                            [OpeningBalance], [CreditLimit], [OutstandingBalance], [IsActive],
                            [IsDefault], [IsCreditAllowed], [Notes], [CreatedAtUtc], [UpdatedAtUtc], [ShopNo], [Mobile2], [Phone]
                        ) VALUES (
                            NEWID(), ''C000'', ''Walk-in Customer'', ''-'', ''Counter'', NULL,
                            0.00, 0.00, 0.00, 1,
                            1, 0, ''System default counter customer'', SYSUTCDATETIME(), SYSUTCDATETIME(), NULL, NULL, NULL
                        );
                    ';
                END
                ELSE
                BEGIN
                    EXEC sp_executesql N'UPDATE [Restaurant].[Customers] SET [IsCreditAllowed] = 0 WHERE [Code] = ''C000'';';
                END

                -- Idempotently seed CREDIT-DEMO customer
                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[Customers] WHERE [Code] = 'CREDIT-DEMO')
                BEGIN
                    EXEC sp_executesql N'
                        INSERT INTO [Restaurant].[Customers] (
                            [Id], [Code], [Name], [MobileNumber], [Address], [Email],
                            [OpeningBalance], [CreditLimit], [OutstandingBalance], [IsActive],
                            [IsDefault], [IsCreditAllowed], [Notes], [CreatedAtUtc], [UpdatedAtUtc], [ShopNo], [Mobile2], [Phone]
                        ) VALUES (
                            NEWID(), ''CREDIT-DEMO'', ''Corporate Account Demo'', ''0300-1234567'', ''Corporate Plaza, F-7, Islamabad'', ''demo@corporate.com'',
                            0.00, 25000.00, 0.00, 1,
                            0, 1, ''Standard demo customer for On-Account & credit receivables testing'', SYSUTCDATETIME(), SYSUTCDATETIME(), NULL, NULL, NULL
                        );
                    ';
                END

                -- Ensure exactly one active customer is marked default if none is currently marked default
                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[Customers] WHERE [IsDefault] = 1 AND [IsActive] = 1)
                BEGIN
                    IF EXISTS (SELECT 1 FROM [Restaurant].[Customers] WHERE [Code] = 'C000' AND [IsActive] = 1)
                    BEGIN
                        EXEC sp_executesql N'UPDATE [Restaurant].[Customers] SET [IsDefault] = 1 WHERE [Code] = ''C000'';';
                    END
                    ELSE
                    BEGIN
                        EXEC sp_executesql N'UPDATE TOP (1) [Restaurant].[Customers] SET [IsDefault] = 1 WHERE [IsActive] = 1;';
                    END
                END
            END

            -- Ensure standard payment methods exist (Cash, Card, On Account)
            IF EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[PaymentMethods]'))
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[PaymentMethods] WHERE [Name] = 'Cash')
                BEGIN
                    INSERT INTO [Restaurant].[PaymentMethods] ([Id], [Name], [Status], [CreatedAtUtc])
                    VALUES (NEWID(), 'Cash', 'Active', SYSUTCDATETIME());
                END

                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[PaymentMethods] WHERE [Name] = 'Card')
                BEGIN
                    INSERT INTO [Restaurant].[PaymentMethods] ([Id], [Name], [Status], [CreatedAtUtc])
                    VALUES (NEWID(), 'Card', 'Active', SYSUTCDATETIME());
                END

                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[PaymentMethods] WHERE [Name] = 'On Account')
                BEGIN
                    INSERT INTO [Restaurant].[PaymentMethods] ([Id], [Name], [Status], [CreatedAtUtc])
                    VALUES (NEWID(), 'On Account', 'Active', SYSUTCDATETIME());
                END

                -- Deduplicate standard payment methods if duplicates exist from earlier scripts
                ;WITH RankedMethods AS (
                    SELECT [Id], [Name],
                           FIRST_VALUE([Id]) OVER(PARTITION BY [Name] ORDER BY [CreatedAtUtc] ASC) as PrimaryId,
                           ROW_NUMBER() OVER(PARTITION BY [Name] ORDER BY [CreatedAtUtc] ASC) as rn
                    FROM [Restaurant].[PaymentMethods]
                    WHERE [Name] IN ('Cash', 'Card', 'On Account')
                )
                UPDATE p
                SET p.[PaymentMethodId] = rm.PrimaryId
                FROM [Restaurant].[Payments] p
                JOIN RankedMethods rm ON p.[PaymentMethodId] = rm.[Id]
                WHERE rm.rn > 1;

                ;WITH DupCTE AS (
                    SELECT [Id],
                           ROW_NUMBER() OVER(PARTITION BY [Name] ORDER BY [CreatedAtUtc] ASC) as rn
                    FROM [Restaurant].[PaymentMethods]
                    WHERE [Name] IN ('Cash', 'Card', 'On Account')
                )
                DELETE FROM [Restaurant].[PaymentMethods]
                WHERE [Id] IN (SELECT [Id] FROM DupCTE WHERE rn > 1);
            END

            -- Idempotently seed real Pakistani restaurant recommendation rules
            IF EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[RecommendationRules]'))
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[RecommendationRules] WHERE [ProductId] = '7E23EAAD-1BE3-427B-8E0E-0EF152AA49A7' AND [RecommendedVariantId] = 'A6EF7092-DAB1-4E73-A603-27001BD6D85D')
                BEGIN
                    INSERT INTO [Restaurant].[RecommendationRules] ([Id], [ProductId], [RecommendedVariantId], [Priority], [IsActive], [StartTime], [EndTime], [DaysOfWeek], [Notes], [CreatedAtUtc], [UpdatedAtUtc])
                    VALUES (NEWID(), '7E23EAAD-1BE3-427B-8E0E-0EF152AA49A7', 'A6EF7092-DAB1-4E73-A603-27001BD6D85D', 1, 1, NULL, NULL, NULL, N'Suggest fresh salad with Chicken Biryani', SYSUTCDATETIME(), SYSUTCDATETIME());
                END

                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[RecommendationRules] WHERE [ProductId] = '7E23EAAD-1BE3-427B-8E0E-0EF152AA49A7' AND [RecommendedVariantId] = '62B73E75-129E-4489-9AD8-6C8C96FCB527')
                BEGIN
                    INSERT INTO [Restaurant].[RecommendationRules] ([Id], [ProductId], [RecommendedVariantId], [Priority], [IsActive], [StartTime], [EndTime], [DaysOfWeek], [Notes], [CreatedAtUtc], [UpdatedAtUtc])
                    VALUES (NEWID(), '7E23EAAD-1BE3-427B-8E0E-0EF152AA49A7', '62B73E75-129E-4489-9AD8-6C8C96FCB527', 2, 1, NULL, NULL, NULL, N'Suggest cold beverage with Chicken Biryani', SYSUTCDATETIME(), SYSUTCDATETIME());
                END

                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[RecommendationRules] WHERE [ProductId] = 'E4D77145-B5A9-4640-B73C-D0F5E5DD1043' AND [RecommendedVariantId] = 'EA8D8743-D3D2-4E22-A8A7-97524FACE885')
                BEGIN
                    INSERT INTO [Restaurant].[RecommendationRules] ([Id], [ProductId], [RecommendedVariantId], [Priority], [IsActive], [StartTime], [EndTime], [DaysOfWeek], [Notes], [CreatedAtUtc], [UpdatedAtUtc])
                    VALUES (NEWID(), 'E4D77145-B5A9-4640-B73C-D0F5E5DD1043', 'EA8D8743-D3D2-4E22-A8A7-97524FACE885', 1, 1, NULL, NULL, NULL, N'Suggest fresh Garlic Nan with Chicken Karahi', SYSUTCDATETIME(), SYSUTCDATETIME());
                END

                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[RecommendationRules] WHERE [ProductId] = '59CB9E1B-3EDB-4D4A-8F32-2074451C3056' AND [RecommendedVariantId] = 'EA8D8743-D3D2-4E22-A8A7-97524FACE885')
                BEGIN
                    INSERT INTO [Restaurant].[RecommendationRules] ([Id], [ProductId], [RecommendedVariantId], [Priority], [IsActive], [StartTime], [EndTime], [DaysOfWeek], [Notes], [CreatedAtUtc], [UpdatedAtUtc])
                    VALUES (NEWID(), '59CB9E1B-3EDB-4D4A-8F32-2074451C3056', 'EA8D8743-D3D2-4E22-A8A7-97524FACE885', 1, 1, NULL, NULL, NULL, N'Suggest tandoori naan with Haleem', SYSUTCDATETIME(), SYSUTCDATETIME());
                END

                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[RecommendationRules] WHERE [ProductId] = '993F91B9-8295-41BD-9D37-6CB01F5F5F49' AND [RecommendedVariantId] = 'EA8D8743-D3D2-4E22-A8A7-97524FACE885')
                BEGIN
                    INSERT INTO [Restaurant].[RecommendationRules] ([Id], [ProductId], [RecommendedVariantId], [Priority], [IsActive], [StartTime], [EndTime], [DaysOfWeek], [Notes], [CreatedAtUtc], [UpdatedAtUtc])
                    VALUES (NEWID(), '993F91B9-8295-41BD-9D37-6CB01F5F5F49', 'EA8D8743-D3D2-4E22-A8A7-97524FACE885', 1, 1, NULL, NULL, NULL, N'Suggest fresh Garlic Nan with Murgh Chanay breakfast', SYSUTCDATETIME(), SYSUTCDATETIME());
                END

                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[RecommendationRules] WHERE [ProductId] = '51BA892A-2788-4E95-B659-7AD109803E30' AND [RecommendedVariantId] = 'A6EF7092-DAB1-4E73-A603-27001BD6D85D')
                BEGIN
                    INSERT INTO [Restaurant].[RecommendationRules] ([Id], [ProductId], [RecommendedVariantId], [Priority], [IsActive], [StartTime], [EndTime], [DaysOfWeek], [Notes], [CreatedAtUtc], [UpdatedAtUtc])
                    VALUES (NEWID(), '51BA892A-2788-4E95-B659-7AD109803E30', 'A6EF7092-DAB1-4E73-A603-27001BD6D85D', 1, 1, NULL, NULL, NULL, N'Suggest fresh salad with White Daal Mash', SYSUTCDATETIME(), SYSUTCDATETIME());
                END

                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[RecommendationRules] WHERE [ProductId] IS NULL AND [RecommendedVariantId] = 'A6EF7092-DAB1-4E73-A603-27001BD6D85D')
                BEGIN
                    INSERT INTO [Restaurant].[RecommendationRules] ([Id], [ProductId], [RecommendedVariantId], [Priority], [IsActive], [StartTime], [EndTime], [DaysOfWeek], [Notes], [CreatedAtUtc], [UpdatedAtUtc])
                    VALUES (NEWID(), NULL, 'A6EF7092-DAB1-4E73-A603-27001BD6D85D', 10, 1, NULL, NULL, NULL, N'Suggest fresh salad for any meal order', SYSUTCDATETIME(), SYSUTCDATETIME());
                END
            END

            -- Idempotently seed real Pakistani restaurant quick order templates using live catalog SKUs
            -- and NULL TemplateUnitPrice so prices always track the live catalog selling price.
            IF OBJECT_ID(N'[Restaurant].[QuickOrderTemplates]', N'U') IS NOT NULL
                AND OBJECT_ID(N'[Restaurant].[QuickOrderTemplateItems]', N'U') IS NOT NULL
                AND OBJECT_ID(N'[Catalog].[ProductVariants]', N'U') IS NOT NULL
            BEGIN
                DECLARE @BiryaniVariantId UNIQUEIDENTIFIER = (SELECT TOP (1) [Id] FROM [Catalog].[ProductVariants] WHERE [Sku] = N'CHICKEN-BIRYANI-STD' ORDER BY [CreatedAtUtc] ASC);
                DECLARE @KarahiVariantId  UNIQUEIDENTIFIER = (SELECT TOP (1) [Id] FROM [Catalog].[ProductVariants] WHERE [Sku] = N'CHICKEN-KARAHI-STD' ORDER BY [CreatedAtUtc] ASC);
                DECLARE @HaleemVariantId  UNIQUEIDENTIFIER = (SELECT TOP (1) [Id] FROM [Catalog].[ProductVariants] WHERE [Sku] = N'CHICKEN-HALEEM-FULL' ORDER BY [CreatedAtUtc] ASC);
                DECLARE @ChanayVariantId  UNIQUEIDENTIFIER = (SELECT TOP (1) [Id] FROM [Catalog].[ProductVariants] WHERE [Sku] = N'MURGH-CHANAY-FULL' ORDER BY [CreatedAtUtc] ASC);
                DECLARE @NaanVariantId    UNIQUEIDENTIFIER = (SELECT TOP (1) [Id] FROM [Catalog].[ProductVariants] WHERE [Sku] = N'NAAN-STD' ORDER BY [CreatedAtUtc] ASC);
                DECLARE @SaladVariantId   UNIQUEIDENTIFIER = (SELECT TOP (1) [Id] FROM [Catalog].[ProductVariants] WHERE [Sku] = N'SALAD-STD' ORDER BY [CreatedAtUtc] ASC);
                DECLARE @ColaVariantId    UNIQUEIDENTIFIER = (SELECT TOP (1) [Id] FROM [Catalog].[ProductVariants] WHERE [Sku] = N'COLA-500-STD' ORDER BY [CreatedAtUtc] ASC);

                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[QuickOrderTemplates] WHERE [Name] = N'Family Biryani Deal')
                    AND @BiryaniVariantId IS NOT NULL AND @SaladVariantId IS NOT NULL AND @ColaVariantId IS NOT NULL
                BEGIN
                    DECLARE @T1 UNIQUEIDENTIFIER = NEWID();
                    INSERT INTO [Restaurant].[QuickOrderTemplates] ([Id], [Name], [Description], [IsActive], [DisplayOrder], [CreatedAtUtc], [UpdatedAtUtc])
                    VALUES (@T1, N'Family Biryani Deal', N'4 Chicken Biryani + 2 Fresh Salads + 4 Cold Beverages', 1, 1, SYSUTCDATETIME(), SYSUTCDATETIME());

                    INSERT INTO [Restaurant].[QuickOrderTemplateItems] ([Id], [TemplateId], [VariantId], [Quantity], [TemplateUnitPrice])
                    VALUES
                        (NEWID(), @T1, @BiryaniVariantId, 4.000, NULL),
                        (NEWID(), @T1, @SaladVariantId,   2.000, NULL),
                        (NEWID(), @T1, @ColaVariantId,    4.000, NULL);
                END

                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[QuickOrderTemplates] WHERE [Name] = N'Chicken Karahi Feast')
                    AND @KarahiVariantId IS NOT NULL AND @NaanVariantId IS NOT NULL AND @SaladVariantId IS NOT NULL AND @ColaVariantId IS NOT NULL
                BEGIN
                    DECLARE @T2 UNIQUEIDENTIFIER = NEWID();
                    INSERT INTO [Restaurant].[QuickOrderTemplates] ([Id], [Name], [Description], [IsActive], [DisplayOrder], [CreatedAtUtc], [UpdatedAtUtc])
                    VALUES (@T2, N'Chicken Karahi Feast', N'1 Chicken Karahi + 4 Garlic Nan + 2 Fresh Salads + 2 Beverages', 1, 2, SYSUTCDATETIME(), SYSUTCDATETIME());

                    INSERT INTO [Restaurant].[QuickOrderTemplateItems] ([Id], [TemplateId], [VariantId], [Quantity], [TemplateUnitPrice])
                    VALUES
                        (NEWID(), @T2, @KarahiVariantId, 1.000, NULL),
                        (NEWID(), @T2, @NaanVariantId,   4.000, NULL),
                        (NEWID(), @T2, @SaladVariantId,  2.000, NULL),
                        (NEWID(), @T2, @ColaVariantId,   2.000, NULL);
                END

                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[QuickOrderTemplates] WHERE [Name] = N'Special Lunch Deal')
                    AND @HaleemVariantId IS NOT NULL AND @NaanVariantId IS NOT NULL AND @SaladVariantId IS NOT NULL
                BEGIN
                    DECLARE @T3 UNIQUEIDENTIFIER = NEWID();
                    INSERT INTO [Restaurant].[QuickOrderTemplates] ([Id], [Name], [Description], [IsActive], [DisplayOrder], [CreatedAtUtc], [UpdatedAtUtc])
                    VALUES (@T3, N'Special Lunch Deal', N'1 Chicken Haleem Full Plate + 2 Garlic Nan + 1 Fresh Salad', 1, 3, SYSUTCDATETIME(), SYSUTCDATETIME());

                    INSERT INTO [Restaurant].[QuickOrderTemplateItems] ([Id], [TemplateId], [VariantId], [Quantity], [TemplateUnitPrice])
                    VALUES
                        (NEWID(), @T3, @HaleemVariantId, 1.000, NULL),
                        (NEWID(), @T3, @NaanVariantId,   2.000, NULL),
                        (NEWID(), @T3, @SaladVariantId,  1.000, NULL);
                END

                IF NOT EXISTS (SELECT 1 FROM [Restaurant].[QuickOrderTemplates] WHERE [Name] = N'Desi Breakfast Combo')
                    AND @ChanayVariantId IS NOT NULL AND @NaanVariantId IS NOT NULL AND @ColaVariantId IS NOT NULL
                BEGIN
                    DECLARE @T4 UNIQUEIDENTIFIER = NEWID();
                    INSERT INTO [Restaurant].[QuickOrderTemplates] ([Id], [Name], [Description], [IsActive], [DisplayOrder], [CreatedAtUtc], [UpdatedAtUtc])
                    VALUES (@T4, N'Desi Breakfast Combo', N'1 Murgh Chanay Full Plate + 2 Garlic Nan + 1 Cold Beverage', 1, 4, SYSUTCDATETIME(), SYSUTCDATETIME());

                    INSERT INTO [Restaurant].[QuickOrderTemplateItems] ([Id], [TemplateId], [VariantId], [Quantity], [TemplateUnitPrice])
                    VALUES
                        (NEWID(), @T4, @ChanayVariantId, 1.000, NULL),
                        (NEWID(), @T4, @NaanVariantId,   2.000, NULL),
                        (NEWID(), @T4, @ColaVariantId,   1.000, NULL);
                END

                -- Idempotent repair for RC23-DEF-005: clear legacy hardcoded seeded TemplateUnitPrice overrides
                -- back to NULL ONLY when template name, variant SKU, and price match the original legacy seed values,
                -- so intentional manager-configured custom deal prices are never clobbered.
                UPDATE i
                SET i.[TemplateUnitPrice] = NULL
                FROM [Restaurant].[QuickOrderTemplateItems] i
                INNER JOIN [Restaurant].[QuickOrderTemplates] t ON t.[Id] = i.[TemplateId]
                INNER JOIN [Catalog].[ProductVariants] v ON v.[Id] = i.[VariantId]
                WHERE i.[TemplateUnitPrice] IS NOT NULL
                  AND (
                        (t.[Name] = N'Family Biryani Deal'  AND v.[Sku] = N'CHICKEN-BIRYANI-STD' AND i.[TemplateUnitPrice] = 450.0000)
                     OR (t.[Name] = N'Family Biryani Deal'  AND v.[Sku] = N'SALAD-STD'           AND i.[TemplateUnitPrice] = 30.0000)
                     OR (t.[Name] = N'Family Biryani Deal'  AND v.[Sku] = N'COLA-500-STD'        AND i.[TemplateUnitPrice] = 50.0000)
                     OR (t.[Name] = N'Chicken Karahi Feast' AND v.[Sku] = N'CHICKEN-KARAHI-STD'  AND i.[TemplateUnitPrice] = 1200.0000)
                     OR (t.[Name] = N'Chicken Karahi Feast' AND v.[Sku] = N'NAAN-STD'            AND i.[TemplateUnitPrice] = 50.0000)
                     OR (t.[Name] = N'Chicken Karahi Feast' AND v.[Sku] = N'SALAD-STD'           AND i.[TemplateUnitPrice] = 30.0000)
                     OR (t.[Name] = N'Chicken Karahi Feast' AND v.[Sku] = N'COLA-500-STD'        AND i.[TemplateUnitPrice] = 50.0000)
                     OR (t.[Name] = N'Special Lunch Deal'   AND v.[Sku] = N'CHICKEN-HALEEM-FULL' AND i.[TemplateUnitPrice] = 420.0000)
                     OR (t.[Name] = N'Special Lunch Deal'   AND v.[Sku] = N'NAAN-STD'            AND i.[TemplateUnitPrice] = 50.0000)
                     OR (t.[Name] = N'Special Lunch Deal'   AND v.[Sku] = N'SALAD-STD'           AND i.[TemplateUnitPrice] = 30.0000)
                     OR (t.[Name] = N'Desi Breakfast Combo' AND v.[Sku] = N'MURGH-CHANAY-FULL'   AND i.[TemplateUnitPrice] = 400.0000)
                     OR (t.[Name] = N'Desi Breakfast Combo' AND v.[Sku] = N'NAAN-STD'            AND i.[TemplateUnitPrice] = 50.0000)
                     OR (t.[Name] = N'Desi Breakfast Combo' AND v.[Sku] = N'COLA-500-STD'        AND i.[TemplateUnitPrice] = 50.0000)
                  );
            END
            """;
        await dbContext.Database.ExecuteSqlRawAsync(seedSql, cancellationToken);

        const string tableUniquenessSql = """
            IF EXISTS (
                SELECT [DiningAreaId], [Code]
                FROM [Restaurant].[Tables]
                GROUP BY [DiningAreaId], [Code]
                HAVING COUNT(*) > 1
            )
            BEGIN
                ;WITH Duplicates AS (
                    SELECT [Id], [DiningAreaId], [Code],
                           ROW_NUMBER() OVER (PARTITION BY [DiningAreaId], [Code] ORDER BY [CreatedAtUtc] ASC) AS rn,
                           FIRST_VALUE([Id]) OVER (PARTITION BY [DiningAreaId], [Code] ORDER BY [CreatedAtUtc] ASC) AS KeepId
                    FROM [Restaurant].[Tables]
                )
                UPDATE o
                SET o.[TableId] = d.KeepId
                FROM [Restaurant].[Orders] o
                INNER JOIN Duplicates d ON o.[TableId] = d.[Id]
                WHERE d.rn > 1;

                ;WITH Duplicates AS (
                    SELECT [Id],
                           ROW_NUMBER() OVER (PARTITION BY [DiningAreaId], [Code] ORDER BY [CreatedAtUtc] ASC) AS rn
                    FROM [Restaurant].[Tables]
                )
                DELETE FROM [Restaurant].[Tables]
                WHERE [Id] IN (SELECT [Id] FROM Duplicates WHERE rn > 1);
            END

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Tables_DiningAreaId_Code' AND object_id = OBJECT_ID(N'[Restaurant].[Tables]'))
            BEGIN
                CREATE UNIQUE NONCLUSTERED INDEX [IX_Tables_DiningAreaId_Code]
                ON [Restaurant].[Tables] ([DiningAreaId], [Code]);
            END
            """;
        await dbContext.Database.ExecuteSqlRawAsync(tableUniquenessSql, cancellationToken);

        const string dayCloseAndShiftConcurrencySql = """
            IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[BusinessDayCloses]'))
            BEGIN
                CREATE TABLE [Restaurant].[BusinessDayCloses] (
                    [Id] uniqueidentifier NOT NULL,
                    [BranchId] uniqueidentifier NOT NULL,
                    [BusinessDate] date NOT NULL,
                    [ClosedAtUtc] datetimeoffset NOT NULL,
                    [ClosedByUserId] uniqueidentifier NOT NULL,
                    [ClosedByUserName] nvarchar(150) NOT NULL,
                    [Status] nvarchar(20) NOT NULL,
                    [TotalSales] decimal(18,2) NOT NULL,
                    [CashSales] decimal(18,2) NOT NULL,
                    [CardSales] decimal(18,2) NOT NULL,
                    [OtherPayments] decimal(18,2) NOT NULL,
                    [Refunds] decimal(18,2) NOT NULL,
                    [Discounts] decimal(18,2) NOT NULL,
                    [Tax] decimal(18,2) NOT NULL,
                    [CashIn] decimal(18,2) NOT NULL,
                    [CashOut] decimal(18,2) NOT NULL,
                    [ShiftCount] int NOT NULL,
                    [TotalShiftVariance] decimal(18,2) NOT NULL,
                    [OrderCount] int NOT NULL,
                    [Notes] nvarchar(1000) NULL,
                    [CreatedAtUtc] datetimeoffset NOT NULL,
                    CONSTRAINT [PK_BusinessDayCloses] PRIMARY KEY ([Id])
                );

                CREATE UNIQUE NONCLUSTERED INDEX [IX_BusinessDayCloses_BranchId_BusinessDate]
                ON [Restaurant].[BusinessDayCloses] ([BranchId], [BusinessDate]);
            END

            -- Enforce database-level concurrency protection for active shifts (Phase 9)
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Shifts_TerminalId_Active' AND object_id = OBJECT_ID(N'[Restaurant].[Shifts]'))
            BEGIN
                CREATE UNIQUE NONCLUSTERED INDEX [IX_Shifts_TerminalId_Active]
                ON [Restaurant].[Shifts] ([TerminalId])
                WHERE [Status] = 'Open';
            END

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Shifts_CashierId_Active' AND object_id = OBJECT_ID(N'[Restaurant].[Shifts]'))
            BEGIN
                CREATE UNIQUE NONCLUSTERED INDEX [IX_Shifts_CashierId_Active]
                ON [Restaurant].[Shifts] ([CashierId])
                WHERE [Status] = 'Open';
            END
            """;
        await dbContext.Database.ExecuteSqlRawAsync(dayCloseAndShiftConcurrencySql, cancellationToken);

        const string terminalSelfHealSql = """
            SET QUOTED_IDENTIFIER ON;
            IF EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Restaurant].[Shifts]'))
            BEGIN
                DECLARE @DefaultTerminalId uniqueidentifier = NULL;
                IF EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[MasterData].[Terminals]'))
                BEGIN
                    SELECT TOP 1 @DefaultTerminalId = [Id] 
                    FROM [MasterData].[Terminals] 
                    WHERE [Status] = 'Active' 
                    ORDER BY [Code];
                END
                ELSE IF EXISTS (SELECT 1 FROM sys.databases WHERE name = 'Clovent_MasterData')
                BEGIN
                    SELECT TOP 1 @DefaultTerminalId = [Id] 
                    FROM [Clovent_MasterData].[MasterData].[Terminals] 
                    WHERE [Status] = 'Active' 
                    ORDER BY [Code];
                END

                IF @DefaultTerminalId IS NOT NULL
                BEGIN
                    UPDATE [Restaurant].[Shifts]
                    SET [TerminalId] = @DefaultTerminalId
                    WHERE [TerminalId] = '00000000-0000-0000-0000-000000000001'
                       OR [TerminalId] = '00000000-0000-0000-0000-000000000000';
                END
            END
            """;
        await dbContext.Database.ExecuteSqlRawAsync(terminalSelfHealSql, cancellationToken);
    }

    await PaymentMethodSeeder.EnsureCorePaymentMethodsAsync(dbContext, cancellationToken).ConfigureAwait(false);
}
}
