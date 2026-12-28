using Clovent.Catalog.Variants;
using Clovent.Inventory.Application.Adjustments.Reconciliation;
using Clovent.Inventory.Application.Tests.TestSupport;
using Clovent.Inventory.Transactions;
using Clovent.Inventory.WarehouseStocks;
using Clovent.MasterData.Warehouses;
using Xunit;

namespace Clovent.Inventory.Application.Tests.Reconciliation;

public sealed class InventoryReconciliationUiIntegrationTests
{
    private static readonly ProductVariantId NaanStd = new(Guid.Parse("01CEBD6D-C36B-4C0A-9BC6-0AA9B5F3A9ED"));

    [Fact]
    public async Task ExplicitWarehouseList_IncludesLedgerOnlyWarehouse_AndSignedDeltaAdjustsItsLedger()
    {
        var stockRepo = new FakeWarehouseStockRepository();
        var txRepo = new FakeInventoryTransactionRepository();
        var stockedWarehouse = new WarehouseId(Guid.Parse("64547613-F722-438F-915C-D7C3FC2FA732"));
        var ledgerOnlyWarehouse = WarehouseId.New();

        var stocked = WarehouseStock.Create(stockedWarehouse, NaanStd);
        stocked.Receive(8m);
        stockRepo.Add(stocked);
        txRepo.Add(InventoryTransaction.Create(stockedWarehouse, NaanStd, InventoryTransactionType.Receipt, 8m, "GoodsReceipt", Guid.NewGuid()));
        txRepo.Add(InventoryTransaction.Create(ledgerOnlyWarehouse, NaanStd, InventoryTransactionType.Receipt, 15m, "GoodsReceipt", Guid.NewGuid()));

        var workflow = new InventoryReconciliationWorkflow(stockRepo, txRepo);

        // The Desktop screen passes every warehouse id from ListAllWarehousesQuery explicitly
        // (including ledger-only warehouses with no stock row) rather than null discovery.
        IReadOnlyCollection<Guid> explicitIds = [stockedWarehouse.Value, ledgerOnlyWarehouse.Value];
        var rows = await workflow.GetReconciliationsAsync(explicitIds);

        Assert.Equal(2, rows.Count);
        var ledgerOnly = rows.Single(r => r.WarehouseId == ledgerOnlyWarehouse);
        Assert.Equal(0m, ledgerOnly.QuantityOnHand);
        Assert.Equal(15m, ledgerOnly.RawLedgerSum);
        Assert.Equal(-15m, ledgerOnly.Variance);
        Assert.False(ledgerOnly.IsBalanced);

        var discrepant = await workflow.GetReconciliationsAsync(explicitIds, filter: ReconciliationFilter.DiscrepantOnly);
        Assert.Single(discrepant, r => r.WarehouseId == ledgerOnlyWarehouse);

        // Physical count 12 vs system ledger 15 => signed delta -3 (Decrease).
        // Ledger-only workflow leaves WarehouseStocks.QuantityOnHand untouched (0).
        const decimal physicalQuantity = 12m;
        var delta = physicalQuantity - ledgerOnly.RawLedgerSum;
        Assert.Equal(-3m, delta);

        var reconciliationKey = Guid.NewGuid();
        var audit = await workflow.ApplyOwnerConfirmedAdjustmentAsync(
            ledgerOnlyWarehouse.Value,
            NaanStd.Value,
            delta,
            reconciliationKey,
            "Owner count 12 vs ledger 15");

        Assert.True(audit.AdjustmentResult.WasApplied);
        Assert.False(audit.AdjustmentResult.DuplicatePrevented);
        Assert.Equal(InventoryReconciliationCalculator.ReconciliationDecreaseReferenceType, audit.AdjustmentResult.ReferenceType);
        Assert.Equal(-3m, audit.AdjustmentResult.SignedDelta);
        Assert.Equal(15m, audit.Before.RawLedgerSum);
        Assert.Equal(12m, audit.After.RawLedgerSum);
        Assert.Equal(0m, audit.After.QuantityOnHand);
        Assert.Equal(-12m, audit.After.Variance);

        // Same deterministic key retried => duplicate prevented and ledger unchanged.
        var duplicate = await workflow.ApplyOwnerConfirmedAdjustmentAsync(
            ledgerOnlyWarehouse.Value,
            NaanStd.Value,
            delta,
            reconciliationKey,
            "Retry of same confirmation");

        Assert.False(duplicate.AdjustmentResult.WasApplied);
        Assert.True(duplicate.AdjustmentResult.DuplicatePrevented);
        Assert.Equal(audit.AdjustmentResult.TransactionId, duplicate.AdjustmentResult.TransactionId);
        Assert.Equal(12m, duplicate.Before.RawLedgerSum);
        Assert.Equal(12m, duplicate.After.RawLedgerSum);
        Assert.Equal(2, duplicate.After.TransactionCount);
    }

    [Fact]
    public async Task ExplicitWarehouseList_PositivePhysicalDelta_RaisesLedgerAndBalancesStockedWarehouse()
    {
        var stockRepo = new FakeWarehouseStockRepository();
        var txRepo = new FakeInventoryTransactionRepository();
        var warehouse = WarehouseId.New();

        var stock = WarehouseStock.Create(warehouse, NaanStd);
        stock.Receive(70m);
        stockRepo.Add(stock);
        txRepo.Add(InventoryTransaction.Create(warehouse, NaanStd, InventoryTransactionType.Receipt, 60m, "GoodsReceipt", Guid.NewGuid()));

        var workflow = new InventoryReconciliationWorkflow(stockRepo, txRepo);
        var rows = await workflow.GetReconciliationsAsync([warehouse.Value]);
        var snapshot = Assert.Single(rows);
        Assert.Equal(70m, snapshot.QuantityOnHand);
        Assert.Equal(60m, snapshot.RawLedgerSum);
        Assert.Equal(10m, snapshot.Variance);

        var delta = 70m - snapshot.RawLedgerSum;
        var audit = await workflow.ApplyOwnerConfirmedAdjustmentAsync(
            warehouse.Value,
            NaanStd.Value,
            delta,
            Guid.NewGuid(),
            "Owner count 70 vs ledger 60");

        Assert.Equal(10m, delta);
        Assert.Equal(InventoryReconciliationCalculator.ReconciliationIncreaseReferenceType, audit.AdjustmentResult.ReferenceType);
        Assert.Equal(10m, audit.AdjustmentResult.SignedDelta);
        Assert.Equal(70m, audit.After.RawLedgerSum);
        Assert.Equal(0m, audit.After.Variance);
        Assert.True(audit.After.IsBalanced);
        Assert.True(audit.IsNowBalanced);
    }
}
