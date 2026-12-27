using Clovent.Catalog.Variants;
using Clovent.Inventory.Application.Adjustments.Reconciliation;
using Clovent.Inventory.Application.Tests.TestSupport;
using Clovent.Inventory.Transactions;
using Clovent.Inventory.WarehouseStocks;
using Clovent.MasterData.Warehouses;
using Xunit;

namespace Clovent.Inventory.Application.Tests.Reconciliation;

public sealed class InventoryReconciliationWorkflowTests
{
    private static readonly WarehouseId Wh01Main = new(Guid.Parse("64547613-F722-438F-915C-D7C3FC2FA732"));
    private static readonly WarehouseId Wh02Kitchen = new(Guid.Parse("45D4283A-D088-49FE-B255-075E9516E29A"));
    private static readonly WarehouseId Wh03Clean = new(Guid.Parse("11111111-2222-3333-4444-555555555555"));
    private static readonly ProductVariantId NaanStd = new(Guid.Parse("01CEBD6D-C36B-4C0A-9BC6-0AA9B5F3A9ED"));
    private static readonly ProductVariantId RiceStd = new(Guid.Parse("02CEBD6D-C36B-4C0A-9BC6-0AA9B5F3A9EE"));

    private static (FakeWarehouseStockRepository Stocks, FakeInventoryTransactionRepository Transactions) SeedThreeWarehouses()
    {
        var stockRepo = new FakeWarehouseStockRepository();
        var txRepo = new FakeInventoryTransactionRepository();

        // WH-01: variance +10, no legacy ambiguity
        var wh01Stock = WarehouseStock.Create(Wh01Main, NaanStd);
        wh01Stock.Receive(70m);
        stockRepo.Add(wh01Stock);
        txRepo.Add(InventoryTransaction.Create(Wh01Main, NaanStd, InventoryTransactionType.Receipt, 70m, "Seed", Guid.NewGuid()));
        txRepo.Add(InventoryTransaction.Create(Wh01Main, NaanStd, InventoryTransactionType.TransferOut, 10m, "StockTransfer", Wh02Kitchen.Value));

        // WH-02: zero variance numerically, BUT has a legacy unqualified Adjustment (must be flagged discrepant)
        var wh02Stock = WarehouseStock.Create(Wh02Kitchen, NaanStd);
        wh02Stock.Receive(20m);
        stockRepo.Add(wh02Stock);
        txRepo.Add(InventoryTransaction.Create(Wh02Kitchen, NaanStd, InventoryTransactionType.Receipt, 10m, "GoodsReceipt", Guid.NewGuid()));
        txRepo.Add(InventoryTransaction.Create(Wh02Kitchen, NaanStd, InventoryTransactionType.Adjustment, 10m, "StockAdjustment", null, "Legacy unqualified adjustment"));

        // WH-03: completely clean balanced warehouse with qualified adjustment
        var wh03Stock = WarehouseStock.Create(Wh03Clean, RiceStd);
        wh03Stock.Receive(40m);
        stockRepo.Add(wh03Stock);
        txRepo.Add(InventoryTransaction.Create(Wh03Clean, RiceStd, InventoryTransactionType.OpeningBalance, 35m, "Opening", Guid.NewGuid()));
        txRepo.Add(InventoryTransaction.Create(Wh03Clean, RiceStd, InventoryTransactionType.Adjustment, 5m, "StockAdjustment:Increase", Guid.NewGuid()));

        return (stockRepo, txRepo);
    }

    [Fact]
    public async Task BatchQuery_DiscoversAllWarehousesAndFiltersCorrectly()
    {
        var (stockRepo, txRepo) = SeedThreeWarehouses();
        var workflow = new InventoryReconciliationWorkflow(stockRepo, txRepo);

        var all = await workflow.GetReconciliationsAsync();
        Assert.Equal(3, all.Count);

        var discrepant = await workflow.GetDiscrepanciesAsync();
        Assert.Equal(2, discrepant.Count);
        Assert.Contains(discrepant, r => r.WarehouseId == Wh01Main && r.Variance == 10m && !r.HasLegacyAmbiguity);
        Assert.Contains(discrepant, r => r.WarehouseId == Wh02Kitchen && r.Variance == 0m && r.HasLegacyAmbiguity);

        var balanced = await workflow.GetReconciliationsAsync(filter: ReconciliationFilter.BalancedOnly);
        var onlyBalanced = Assert.Single(balanced);
        Assert.Equal(Wh03Clean, onlyBalanced.WarehouseId);
        Assert.Equal(RiceStd, onlyBalanced.ProductVariantId);
        Assert.True(onlyBalanced.IsBalanced);

        var legacyOnly = await workflow.GetReconciliationsAsync(filter: ReconciliationFilter.LegacyAmbiguityOnly);
        var onlyLegacy = Assert.Single(legacyOnly);
        Assert.Equal(Wh02Kitchen, onlyLegacy.WarehouseId);
        Assert.Equal(1, onlyLegacy.LegacyUnqualifiedAdjustmentCount);
        Assert.False(onlyLegacy.IsBalanced);
    }

    [Fact]
    public async Task BatchQuery_SupportsExplicitWarehouseIdsIncludingLedgerOnlyWarehouse()
    {
        var stockRepo = new FakeWarehouseStockRepository();
        var txRepo = new FakeInventoryTransactionRepository();
        var ledgerOnlyWarehouse = WarehouseId.New();

        txRepo.Add(InventoryTransaction.Create(
            ledgerOnlyWarehouse,
            NaanStd,
            InventoryTransactionType.Receipt,
            15m,
            "GoodsReceipt",
            Guid.NewGuid()));

        var handler = new GetAllWarehouseReconciliationsQueryHandler(stockRepo, txRepo);

        // Without explicit IDs, stockRepo.GetAllAsync() returns empty so ledger-only warehouse is not discovered.
        var discovered = await handler.Handle(new GetAllWarehouseReconciliationsQuery(), CancellationToken.None);
        Assert.Empty(discovered);

        // With explicit WarehouseIds (including duplicate/empty values), ledger-only warehouse is returned.
        var explicitResults = await handler.Handle(
            new GetAllWarehouseReconciliationsQuery([ledgerOnlyWarehouse.Value, ledgerOnlyWarehouse.Value, Guid.Empty]),
            CancellationToken.None);

        var summary = Assert.Single(explicitResults);
        Assert.Equal(ledgerOnlyWarehouse, summary.WarehouseId);
        Assert.Equal(0m, summary.QuantityOnHand);
        Assert.Equal(15m, summary.RawLedgerSum);
        Assert.Equal(-15m, summary.Variance);
        Assert.False(summary.IsBalanced);
    }

    [Fact]
    public async Task ApplyOwnerConfirmedAdjustment_ProducesBeforeAfterAuditAndPreventsDuplicates()
    {
        var (stockRepo, txRepo) = SeedThreeWarehouses();
        var workflow = new InventoryReconciliationWorkflow(stockRepo, txRepo);
        var reconciliationKey = Guid.NewGuid();

        var firstAudit = await workflow.ApplyOwnerConfirmedAdjustmentAsync(
            Wh01Main.Value,
            NaanStd.Value,
            signedDelta: 10m,
            reconciliationKey,
            "Owner-confirmed count reconciliation for WH-01");

        Assert.True(firstAudit.AdjustmentResult.WasApplied);
        Assert.False(firstAudit.AdjustmentResult.DuplicatePrevented);
        Assert.Equal(reconciliationKey, firstAudit.ReconciliationKey);
        Assert.Equal(Wh01Main, firstAudit.WarehouseId);
        Assert.Equal(NaanStd, firstAudit.ProductVariantId);

        Assert.Equal(70m, firstAudit.Before.QuantityOnHand);
        Assert.Equal(60m, firstAudit.Before.RawLedgerSum);
        Assert.Equal(10m, firstAudit.Before.Variance);
        Assert.False(firstAudit.Before.IsBalanced);

        Assert.Equal(70m, firstAudit.After.QuantityOnHand);
        Assert.Equal(70m, firstAudit.After.RawLedgerSum);
        Assert.Equal(0m, firstAudit.After.Variance);
        Assert.True(firstAudit.After.IsBalanced);
        Assert.True(firstAudit.IsNowBalanced);

        // Second execution with the same key must be rejected as a duplicate and leave the ledger unchanged.
        var duplicateAudit = await workflow.ApplyOwnerConfirmedAdjustmentAsync(
            Wh01Main.Value,
            NaanStd.Value,
            signedDelta: 10m,
            reconciliationKey,
            "Duplicate submission retry");

        Assert.False(duplicateAudit.AdjustmentResult.WasApplied);
        Assert.True(duplicateAudit.AdjustmentResult.DuplicatePrevented);
        Assert.Equal(firstAudit.AdjustmentResult.TransactionId, duplicateAudit.AdjustmentResult.TransactionId);
        Assert.Equal(70m, duplicateAudit.Before.RawLedgerSum);
        Assert.Equal(70m, duplicateAudit.After.RawLedgerSum);
        Assert.True(duplicateAudit.Before.IsBalanced);
        Assert.True(duplicateAudit.After.IsBalanced);
        Assert.Equal(firstAudit.After.TransactionCount, duplicateAudit.After.TransactionCount);
    }

    [Fact]
    public async Task BatchQuery_FiltersByProductVariantAcrossWarehouses()
    {
        var (stockRepo, txRepo) = SeedThreeWarehouses();
        var workflow = new InventoryReconciliationWorkflow(stockRepo, txRepo);

        var naanSnapshots = await workflow.GetReconciliationsAsync(productVariantId: NaanStd.Value);
        Assert.Equal(2, naanSnapshots.Count);
        Assert.All(naanSnapshots, r => Assert.Equal(NaanStd, r.ProductVariantId));

        var riceSnapshots = await workflow.GetReconciliationsAsync(productVariantId: RiceStd.Value);
        var onlyRice = Assert.Single(riceSnapshots);
        Assert.Equal(Wh03Clean, onlyRice.WarehouseId);
        Assert.Equal(RiceStd, onlyRice.ProductVariantId);
    }
}
