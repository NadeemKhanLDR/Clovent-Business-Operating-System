using Clovent.Catalog.Variants;
using Clovent.Inventory.Adjustments;
using Clovent.Inventory.Application.Adjustments.Commands;
using Clovent.Inventory.Application.Adjustments.Queries;
using Clovent.Inventory.Application.Tests.TestSupport;
using Clovent.MasterData.Warehouses;
using Xunit;

namespace Clovent.Inventory.Application.Tests.Adjustments;

public class StockAdjustmentHandlerTests
{
    [Fact]
    public async Task CreateStockAdjustmentCommandHandler_ValidRequest_PersistsAndReturnsDto()
    {
        var repository = new FakeStockAdjustmentRepository();
        var handler = new CreateStockAdjustmentCommandHandler(repository);

        var dto = await handler.Handle(
            new CreateStockAdjustmentCommand(Guid.NewGuid(), Guid.NewGuid(), StockAdjustmentType.Increase, 10, "Physical count correction"),
            CancellationToken.None);

        Assert.Equal("Pending", dto.Status);
        Assert.NotNull(await repository.GetByIdAsync(new StockAdjustmentId(dto.StockAdjustmentId)));
    }

    [Fact]
    public async Task ApplyStockAdjustmentCommandHandler_Increase_CreatesStockAndRecordsTransaction()
    {
        var adjustmentRepository = new FakeStockAdjustmentRepository();
        var stockRepository = new FakeWarehouseStockRepository();
        var transactionRepository = new FakeInventoryTransactionRepository();
        var warehouseId = WarehouseId.New();
        var variantId = ProductVariantId.New();
        var adjustment = StockAdjustment.Create(warehouseId, variantId, StockAdjustmentType.Increase, 15, "Physical count correction");
        adjustmentRepository.Add(adjustment);
        var handler = new ApplyStockAdjustmentCommandHandler(adjustmentRepository, stockRepository, transactionRepository);

        var dto = await handler.Handle(new ApplyStockAdjustmentCommand(adjustment.Id.Value), CancellationToken.None);

        Assert.Equal("Applied", dto.Status);
        var stock = await stockRepository.GetByWarehouseAndVariantAsync(warehouseId, variantId);
        Assert.NotNull(stock);
        Assert.Equal(15m, stock!.QuantityOnHand);
        var transactions = await transactionRepository.GetByWarehouseIdAsync(warehouseId);
        Assert.Single(transactions);
        var tx = transactions.Single();
        Assert.Equal(Clovent.Inventory.Transactions.InventoryTransactionType.Adjustment, tx.TransactionType);
        Assert.Equal("StockAdjustment:Increase", tx.ReferenceType);
        Assert.Equal(15m, tx.SignedQuantity);
    }

    [Fact]
    public async Task ApplyStockAdjustmentCommandHandler_Decrease_IssuesFromExistingStock()
    {
        var adjustmentRepository = new FakeStockAdjustmentRepository();
        var stockRepository = new FakeWarehouseStockRepository();
        var transactionRepository = new FakeInventoryTransactionRepository();
        var warehouseId = WarehouseId.New();
        var variantId = ProductVariantId.New();
        var stock = Clovent.Inventory.WarehouseStocks.WarehouseStock.Create(warehouseId, variantId);
        stock.Receive(20);
        stockRepository.Add(stock);
        var adjustment = StockAdjustment.Create(warehouseId, variantId, StockAdjustmentType.Decrease, 5, "Damaged goods");
        adjustmentRepository.Add(adjustment);
        var handler = new ApplyStockAdjustmentCommandHandler(adjustmentRepository, stockRepository, transactionRepository);

        await handler.Handle(new ApplyStockAdjustmentCommand(adjustment.Id.Value), CancellationToken.None);

        Assert.Equal(15m, stock.QuantityOnHand);
        var tx = (await transactionRepository.GetByWarehouseIdAsync(warehouseId)).Single();
        Assert.Equal("StockAdjustment:Decrease", tx.ReferenceType);
        Assert.Equal(-5m, tx.SignedQuantity);
    }

    [Fact]
    public async Task WarehouseReconciliation_SignedAdjustmentSum_MatchesQuantityOnHand()
    {
        var adjustmentRepository = new FakeStockAdjustmentRepository();
        var stockRepository = new FakeWarehouseStockRepository();
        var transactionRepository = new FakeInventoryTransactionRepository();
        var warehouseA = WarehouseId.New();
        var warehouseB = WarehouseId.New();
        var variantId = ProductVariantId.New();

        var inc = StockAdjustment.Create(warehouseA, variantId, StockAdjustmentType.Increase, 20, "Opening count");
        var dec = StockAdjustment.Create(warehouseA, variantId, StockAdjustmentType.Decrease, 7, "Damaged");
        var other = StockAdjustment.Create(warehouseB, variantId, StockAdjustmentType.Increase, 12, "Warehouse B");
        adjustmentRepository.Add(inc);
        adjustmentRepository.Add(dec);
        adjustmentRepository.Add(other);

        var handler = new ApplyStockAdjustmentCommandHandler(adjustmentRepository, stockRepository, transactionRepository);
        await handler.Handle(new ApplyStockAdjustmentCommand(inc.Id.Value), CancellationToken.None);
        await handler.Handle(new ApplyStockAdjustmentCommand(dec.Id.Value), CancellationToken.None);
        await handler.Handle(new ApplyStockAdjustmentCommand(other.Id.Value), CancellationToken.None);

        var stockA = await stockRepository.GetByWarehouseAndVariantAsync(warehouseA, variantId);
        var txA = await transactionRepository.GetByWarehouseIdAsync(warehouseA);
        var stockB = await stockRepository.GetByWarehouseAndVariantAsync(warehouseB, variantId);
        var txB = await transactionRepository.GetByWarehouseIdAsync(warehouseB);

        Assert.Equal(stockA!.QuantityOnHand, txA.Sum(t => t.SignedQuantity));
        Assert.Equal(13m, stockA.QuantityOnHand);
        Assert.Equal(stockB!.QuantityOnHand, txB.Sum(t => t.SignedQuantity));
        Assert.Equal(12m, stockB.QuantityOnHand);
    }

    [Fact]
    public async Task ApplyStockAdjustmentCommandHandler_AlreadyApplied_Throws()
    {
        var adjustmentRepository = new FakeStockAdjustmentRepository();
        var stockRepository = new FakeWarehouseStockRepository();
        var transactionRepository = new FakeInventoryTransactionRepository();
        var adjustment = StockAdjustment.Create(WarehouseId.New(), ProductVariantId.New(), StockAdjustmentType.Increase, 10, "Reason");
        adjustment.Apply();
        adjustmentRepository.Add(adjustment);
        var handler = new ApplyStockAdjustmentCommandHandler(adjustmentRepository, stockRepository, transactionRepository);

        await Assert.ThrowsAsync<Clovent.Inventory.InventoryDomainException>(() =>
            handler.Handle(new ApplyStockAdjustmentCommand(adjustment.Id.Value), CancellationToken.None));
    }

    [Fact]
    public async Task CancelStockAdjustmentCommandHandler_UnknownAdjustment_Throws()
    {
        var handler = new CancelStockAdjustmentCommandHandler(new FakeStockAdjustmentRepository());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new CancelStockAdjustmentCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task ListStockAdjustmentsQueryHandler_ReturnsEveryAdjustment()
    {
        var repository = new FakeStockAdjustmentRepository();
        repository.Add(StockAdjustment.Create(WarehouseId.New(), ProductVariantId.New(), StockAdjustmentType.Increase, 5, "Reason A"));
        repository.Add(StockAdjustment.Create(WarehouseId.New(), ProductVariantId.New(), StockAdjustmentType.Decrease, 3, "Reason B"));
        var handler = new ListStockAdjustmentsQueryHandler(repository);

        var result = await handler.Handle(new ListStockAdjustmentsQuery(), CancellationToken.None);

        Assert.Equal(2, result.Count);
    }
}
