using Clovent.Catalog.Variants;
using Clovent.Inventory.Application.Adjustments.Reconciliation;
using Clovent.Inventory.Application.Tests.TestSupport;
using Clovent.Inventory.Transactions;
using Clovent.Inventory.WarehouseStocks;
using Clovent.MasterData.Warehouses;
using Xunit;

namespace Clovent.Inventory.Application.Tests.Reconciliation;

public sealed class InventoryReconciliationTests
{
    private static readonly WarehouseId Wh01Main = new(Guid.Parse("64547613-F722-438F-915C-D7C3FC2FA732"));
    private static readonly WarehouseId Wh02Kitchen = new(Guid.Parse("45D4283A-D088-49FE-B255-075E9516E29A"));
    private static readonly ProductVariantId NaanStd = new(Guid.Parse("01CEBD6D-C36B-4C0A-9BC6-0AA9B5F3A9ED"));

    private sealed class RecordingUnitOfWork : IUnitOfWork
    {
        public int LockCallCount { get; private set; }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<TResult> ExecuteStockMovementAtomicallyAsync<TResult>(
            Guid warehouseId,
            Guid productVariantId,
            Func<CancellationToken, Task<TResult>> operation,
            Func<CancellationToken, Task<TResult>> onDuplicateReferenceRecovery,
            CancellationToken cancellationToken = default)
        {
            LockCallCount++;
            return operation(cancellationToken);
        }

        public Task<TResult> ExecuteMultiStockMovementAtomicallyAsync<TResult>(
            IReadOnlyCollection<(Guid WarehouseId, Guid ProductVariantId)> stockKeys,
            Func<CancellationToken, Task<TResult>> operation,
            Func<CancellationToken, Task<TResult>> onDuplicateReferenceRecovery,
            CancellationToken cancellationToken = default) =>
            operation(cancellationToken);
    }

    [Fact]
    public async Task Wh01_TransferOutDrift_ReportsPlusTenVarianceWithNoLegacyAmbiguity()
    {
        var stockRepo = new FakeWarehouseStockRepository();
        var txRepo = new FakeInventoryTransactionRepository();

        // Main Warehouse (WH-01): Stored OnHand = 70
        var stock = WarehouseStock.Create(Wh01Main, NaanStd);
        stock.Receive(70m);
        stockRepo.Add(stock);

        // Receipt +100, 8 Issues totaling -30, 1 unapplied TransferOut -10 => RawLedgerSum = 60
        txRepo.Add(InventoryTransaction.Create(Wh01Main, NaanStd, InventoryTransactionType.Receipt, 100m, "Seed", Guid.NewGuid()));
        decimal[] issueQuantities = [2m, 2m, 4m, 2m, 4m, 12m, 2m, 2m];
        foreach (var qty in issueQuantities)
        {
            txRepo.Add(InventoryTransaction.Create(Wh01Main, NaanStd, InventoryTransactionType.Issue, qty, "Order", Guid.NewGuid()));
        }

        txRepo.Add(InventoryTransaction.Create(
            Wh01Main,
            NaanStd,
            InventoryTransactionType.TransferOut,
            10m,
            "StockTransfer",
            Wh02Kitchen.Value,
            "Internal transfer to Kitchen Backup (-10 Naan) [RUN-20261001-DEV-ACCEPTANCE]"));

        var handler = new GetWarehouseInventoryReconciliationQueryHandler(stockRepo, txRepo);
        var results = await handler.Handle(new GetWarehouseInventoryReconciliationQuery(Wh01Main.Value, NaanStd.Value), CancellationToken.None);

        var summary = Assert.Single(results);
        Assert.Equal(Wh01Main, summary.WarehouseId);
        Assert.Equal(NaanStd, summary.ProductVariantId);
        Assert.Equal(70m, summary.QuantityOnHand);
        Assert.Equal(60m, summary.RawLedgerSum);
        Assert.Equal(10m, summary.Variance);
        Assert.Equal(0, summary.LegacyUnqualifiedAdjustmentCount);
        Assert.Equal(10, summary.TransactionCount);
        Assert.False(summary.IsBalanced);
        Assert.False(summary.HasLegacyAmbiguity);
    }

    [Fact]
    public async Task Wh02_LegacyUnqualifiedAdjustmentDrift_ReportsPlus57RawAndDetectsTwoLegacyRows()
    {
        var stockRepo = new FakeWarehouseStockRepository();
        var txRepo = new FakeInventoryTransactionRepository();

        // Kitchen Backup Warehouse (WH-02): Stored OnHand = 82
        var stock = WarehouseStock.Create(Wh02Kitchen, NaanStd);
        stock.Receive(82m);
        stockRepo.Add(stock);

        // Receipt GRN +100, TransferIn +10, Refund Receipts +3, Issues -29 and -74
        txRepo.Add(InventoryTransaction.Create(Wh02Kitchen, NaanStd, InventoryTransactionType.Receipt, 100m, "GoodsReceipt", Guid.NewGuid()));
        txRepo.Add(InventoryTransaction.Create(Wh02Kitchen, NaanStd, InventoryTransactionType.TransferIn, 10m, "StockTransfer", Wh02Kitchen.Value));
        txRepo.Add(InventoryTransaction.Create(Wh02Kitchen, NaanStd, InventoryTransactionType.Receipt, 3m, "Refund", Guid.NewGuid()));
        txRepo.Add(InventoryTransaction.Create(Wh02Kitchen, NaanStd, InventoryTransactionType.Issue, 29m, "ORD-RPT-S2", Guid.NewGuid()));
        txRepo.Add(InventoryTransaction.Create(Wh02Kitchen, NaanStd, InventoryTransactionType.Issue, 74m, "Order", Guid.NewGuid()));

        // The 2 legacy NULL-ReferenceId unqualified Adjustments from RC19
        var legacyPlus = InventoryTransaction.Create(
            Wh02Kitchen,
            NaanStd,
            InventoryTransactionType.Adjustment,
            10m,
            referenceType: "StockAdjustment",
            referenceId: null,
            notes: "Physical count surplus adjustment (+10 Naan) [RUN-20261001-DEV-ACCEPTANCE]");
        var legacyMinus = InventoryTransaction.Create(
            Wh02Kitchen,
            NaanStd,
            InventoryTransactionType.Adjustment,
            5m,
            referenceType: "StockAdjustment",
            referenceId: null,
            notes: "Damaged packaging write-off (-5 Naan) [RUN-20261001-DEV-ACCEPTANCE]");
        txRepo.Add(legacyPlus);
        txRepo.Add(legacyMinus);

        var handler = new GetWarehouseInventoryReconciliationQueryHandler(stockRepo, txRepo);
        var results = await handler.Handle(new GetWarehouseInventoryReconciliationQuery(Wh02Kitchen.Value, NaanStd.Value), CancellationToken.None);

        var summary = Assert.Single(results);
        Assert.Equal(82m, summary.QuantityOnHand);
        // Raw: +100 +10 +3 -29 -74 +10 +5 = 25
        Assert.Equal(25m, summary.RawLedgerSum);
        Assert.Equal(57m, summary.Variance);
        Assert.Equal(2, summary.LegacyUnqualifiedAdjustmentCount);
        Assert.True(summary.HasLegacyAmbiguity);
        Assert.False(summary.IsBalanced);

        // If the -5 write-off is note-signed instead of raw positive, swing is 2 * 5 = 10 => note-signed sum = 15, variance = +67.
        decimal noteSignedSum = summary.RawLedgerSum - (2m * legacyMinus.Quantity);
        Assert.Equal(15m, noteSignedSum);
        Assert.Equal(67m, summary.QuantityOnHand - noteSignedSum);
    }

    [Fact]
    public async Task CleanBalancedWarehouse_ReportsZeroVarianceAndNoLegacyAmbiguity()
    {
        var stockRepo = new FakeWarehouseStockRepository();
        var txRepo = new FakeInventoryTransactionRepository();
        var warehouse = WarehouseId.New();
        var variant = ProductVariantId.New();

        var stock = WarehouseStock.Create(warehouse, variant);
        stock.Receive(48m);
        stockRepo.Add(stock);

        txRepo.Add(InventoryTransaction.Create(warehouse, variant, InventoryTransactionType.OpeningBalance, 50m, "Opening", Guid.NewGuid()));
        txRepo.Add(InventoryTransaction.Create(warehouse, variant, InventoryTransactionType.Issue, 7m, "Order", Guid.NewGuid()));
        txRepo.Add(InventoryTransaction.Create(warehouse, variant, InventoryTransactionType.Adjustment, 8m, "StockAdjustment:Increase", Guid.NewGuid()));
        txRepo.Add(InventoryTransaction.Create(warehouse, variant, InventoryTransactionType.Adjustment, 3m, "StockAdjustment:Decrease", Guid.NewGuid()));

        var handler = new GetWarehouseInventoryReconciliationQueryHandler(stockRepo, txRepo);
        var results = await handler.Handle(new GetWarehouseInventoryReconciliationQuery(warehouse.Value, variant.Value), CancellationToken.None);

        var summary = Assert.Single(results);
        Assert.Equal(48m, summary.QuantityOnHand);
        Assert.Equal(48m, summary.RawLedgerSum);
        Assert.Equal(0m, summary.Variance);
        Assert.Equal(0, summary.LegacyUnqualifiedAdjustmentCount);
        Assert.Equal(4, summary.TransactionCount);
        Assert.True(summary.IsBalanced);
        Assert.False(summary.HasLegacyAmbiguity);
    }

    [Fact]
    public async Task RecordReconciliationAdjustment_PreventsDuplicateByIdempotencyKey()
    {
        var stockRepo = new FakeWarehouseStockRepository();
        var txRepo = new FakeInventoryTransactionRepository();
        var uow = new RecordingUnitOfWork();

        // Start with WH-01 style drift: OnHand=70, Ledger=60 (Variance=+10)
        var stock = WarehouseStock.Create(Wh01Main, NaanStd);
        stock.Receive(70m);
        stockRepo.Add(stock);
        txRepo.Add(InventoryTransaction.Create(Wh01Main, NaanStd, InventoryTransactionType.Receipt, 70m, "Seed", Guid.NewGuid()));
        txRepo.Add(InventoryTransaction.Create(Wh01Main, NaanStd, InventoryTransactionType.TransferOut, 10m, "StockTransfer", Wh02Kitchen.Value));

        var reconciliationKey = Guid.NewGuid();
        var commandHandler = new RecordReconciliationAdjustmentCommandHandler(txRepo, uow);

        var first = await commandHandler.Handle(
            new RecordReconciliationAdjustmentCommand(Wh01Main.Value, NaanStd.Value, 10m, reconciliationKey, "Owner-approved RC20 physical count reconciliation"),
            CancellationToken.None);

        // Retry with the exact same key (and also verify flipped-sign retry is blocked)
        var duplicate = await commandHandler.Handle(
            new RecordReconciliationAdjustmentCommand(Wh01Main.Value, NaanStd.Value, 10m, reconciliationKey, "Retry"),
            CancellationToken.None);
        var flippedDuplicate = await commandHandler.Handle(
            new RecordReconciliationAdjustmentCommand(Wh01Main.Value, NaanStd.Value, -10m, reconciliationKey, "Flipped retry"),
            CancellationToken.None);

        Assert.True(first.WasApplied);
        Assert.False(first.DuplicatePrevented);
        Assert.Equal(InventoryReconciliationCalculator.ReconciliationIncreaseReferenceType, first.ReferenceType);
        Assert.Equal(10m, first.SignedDelta);

        Assert.False(duplicate.WasApplied);
        Assert.True(duplicate.DuplicatePrevented);
        Assert.Equal(first.TransactionId, duplicate.TransactionId);

        Assert.False(flippedDuplicate.WasApplied);
        Assert.True(flippedDuplicate.DuplicatePrevented);
        Assert.Equal(first.TransactionId, flippedDuplicate.TransactionId);

        Assert.Equal(3, uow.LockCallCount);

        var queryHandler = new GetWarehouseInventoryReconciliationQueryHandler(stockRepo, txRepo);
        var after = Assert.Single(await queryHandler.Handle(new GetWarehouseInventoryReconciliationQuery(Wh01Main.Value, NaanStd.Value), CancellationToken.None));
        Assert.Equal(70m, after.QuantityOnHand);
        Assert.Equal(70m, after.RawLedgerSum);
        Assert.Equal(0m, after.Variance);
        Assert.Equal(0, after.LegacyUnqualifiedAdjustmentCount);
        Assert.True(after.IsBalanced);
        Assert.Equal(3, after.TransactionCount);
    }

    [Fact]
    public async Task RecordReconciliationAdjustment_RejectsZeroDeltaEmptyKeyAndBlankReason()
    {
        var txRepo = new FakeInventoryTransactionRepository();
        var handler = new RecordReconciliationAdjustmentCommandHandler(txRepo);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            handler.Handle(new RecordReconciliationAdjustmentCommand(Wh01Main.Value, NaanStd.Value, 0m, Guid.NewGuid(), "Zero"), CancellationToken.None));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.Handle(new RecordReconciliationAdjustmentCommand(Wh01Main.Value, NaanStd.Value, 5m, Guid.Empty, "Missing key"), CancellationToken.None));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.Handle(new RecordReconciliationAdjustmentCommand(Wh01Main.Value, NaanStd.Value, 5m, Guid.NewGuid(), "   "), CancellationToken.None));
    }
}
