using Clovent.Catalog.Variants;
using Clovent.Inventory.Adjustments;
using Clovent.Inventory.Application.Adjustments.Commands;
using Clovent.Inventory.Application.Tests.TestSupport;
using Clovent.Inventory.Application.Transactions.Dtos;
using Clovent.Inventory.Application.Transactions.Queries;
using Clovent.Inventory.Application.Transfers.Commands;
using Clovent.Inventory.Application.WarehouseStocks.Commands;
using Clovent.Inventory.Transactions;
using Clovent.Inventory.Transfers;
using Clovent.Inventory.WarehouseStocks;
using Clovent.MasterData.Warehouses;
using Xunit;

namespace Clovent.Inventory.Application.Tests;

public class InventoryConcurrencyAndReconciliationTests
{
    private sealed class SpyUnitOfWork : IUnitOfWork
    {
        public List<(Guid WarehouseId, Guid ProductVariantId)> SingleLockCalls { get; } = [];
        public List<IReadOnlyCollection<(Guid WarehouseId, Guid ProductVariantId)>> MultiLockCalls { get; } = [];

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<TResult> ExecuteStockMovementAtomicallyAsync<TResult>(
            Guid warehouseId,
            Guid productVariantId,
            Func<CancellationToken, Task<TResult>> operation,
            Func<CancellationToken, Task<TResult>> onDuplicateReferenceRecovery,
            CancellationToken cancellationToken = default)
        {
            SingleLockCalls.Add((warehouseId, productVariantId));
            return operation(cancellationToken);
        }

        public Task<TResult> ExecuteMultiStockMovementAtomicallyAsync<TResult>(
            IReadOnlyCollection<(Guid WarehouseId, Guid ProductVariantId)> stockKeys,
            Func<CancellationToken, Task<TResult>> operation,
            Func<CancellationToken, Task<TResult>> onDuplicateReferenceRecovery,
            CancellationToken cancellationToken = default)
        {
            MultiLockCalls.Add(stockKeys.ToList());
            return operation(cancellationToken);
        }
    }

    [Theory]
    [InlineData(InventoryTransactionType.OpeningBalance, 10, null, 10)]
    [InlineData(InventoryTransactionType.Receipt, 7.5, null, 7.5)]
    [InlineData(InventoryTransactionType.TransferIn, 4, "StockTransfer", 4)]
    [InlineData(InventoryTransactionType.Issue, 3, "Order", -3)]
    [InlineData(InventoryTransactionType.TransferOut, 4, "StockTransfer", -4)]
    [InlineData(InventoryTransactionType.Adjustment, 6, "StockAdjustment:Increase", 6)]
    [InlineData(InventoryTransactionType.Adjustment, 6, "StockAdjustment:Decrease", -6)]
    [InlineData(InventoryTransactionType.Adjustment, 6, "stockadjustment:decrease", -6)]
    [InlineData(InventoryTransactionType.Adjustment, 5, "StockAdjustment", 5)]
    [InlineData(InventoryTransactionType.Adjustment, 5, null, 5)]
    public void InventoryTransactionDto_SignedQuantity_MatchesDirectionRules(
        InventoryTransactionType type,
        decimal quantity,
        string? referenceType,
        decimal expectedSigned)
    {
        var tx = InventoryTransaction.Create(
            WarehouseId.New(),
            ProductVariantId.New(),
            type,
            quantity,
            referenceType: referenceType,
            referenceId: referenceType is null ? null : Guid.NewGuid());

        var dto = InventoryTransactionDto.FromDomain(tx);

        Assert.Equal(tx.SignedQuantity, dto.SignedQuantity);
        Assert.Equal(expectedSigned, dto.SignedQuantity);
    }

    [Fact]
    public void InventoryTransactionDto_LegacyConstructor_ComputesSignedQuantity()
    {
        var dto = new InventoryTransactionDto(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            nameof(InventoryTransactionType.Adjustment),
            9m,
            "StockAdjustment:Decrease",
            Guid.NewGuid(),
            "Spoilage",
            DateTimeOffset.UtcNow);

        Assert.Equal(-9m, dto.SignedQuantity);
    }

    [Fact]
    public async Task SignedReconciliationMath_AcrossAllMovementTypes_MatchesWarehouseStockAndIsolatesWarehouses()
    {
        var stockRepo = new FakeWarehouseStockRepository();
        var txRepo = new FakeInventoryTransactionRepository();
        var adjRepo = new FakeStockAdjustmentRepository();
        var transferRepo = new FakeStockTransferRepository();
        var uow = new SpyUnitOfWork();

        var main = WarehouseId.New();
        var backup = WarehouseId.New();
        var variant = ProductVariantId.New();

        // Main: Opening +50, Receipt +20, Issue -15, Adj:Increase +8, Adj:Decrease -3, TransferOut -12 => 48
        // Backup: TransferIn +12, Adj:Decrease -2 => 10
        var openHandler = new OpenOrReceiveStockCommandHandler(stockRepo, txRepo, uow);
        var receiveHandler = new ReceiveStockCommandHandler(stockRepo, txRepo, uow);
        var issueHandler = new IssueStockCommandHandler(stockRepo, txRepo, uow);
        var adjHandler = new ApplyStockAdjustmentCommandHandler(adjRepo, stockRepo, txRepo, uow);
        var transferHandler = new CompleteStockTransferCommandHandler(transferRepo, stockRepo, txRepo, uow);

        var mainStockDto = await openHandler.Handle(new OpenOrReceiveStockCommand(main.Value, variant.Value, 50m, "Opening"), CancellationToken.None);
        await receiveHandler.Handle(new ReceiveStockCommand(mainStockDto.WarehouseStockId, 20m, "Restock"), CancellationToken.None);
        await issueHandler.Handle(new IssueStockCommand(mainStockDto.WarehouseStockId, 15m, "Sale", "Order", Guid.NewGuid()), CancellationToken.None);

        var inc = StockAdjustment.Create(main, variant, StockAdjustmentType.Increase, 8m, "Found stock");
        var dec = StockAdjustment.Create(main, variant, StockAdjustmentType.Decrease, 3m, "Shrinkage");
        adjRepo.Add(inc);
        adjRepo.Add(dec);
        await adjHandler.Handle(new ApplyStockAdjustmentCommand(inc.Id.Value), CancellationToken.None);
        await adjHandler.Handle(new ApplyStockAdjustmentCommand(dec.Id.Value), CancellationToken.None);

        var transfer = StockTransfer.Create(main, backup, variant, 12m);
        transferRepo.Add(transfer);
        await transferHandler.Handle(new CompleteStockTransferCommand(transfer.Id.Value), CancellationToken.None);

        var backupDec = StockAdjustment.Create(backup, variant, StockAdjustmentType.Decrease, 2m, "Damaged in backup");
        adjRepo.Add(backupDec);
        await adjHandler.Handle(new ApplyStockAdjustmentCommand(backupDec.Id.Value), CancellationToken.None);

        var mainStock = await stockRepo.GetByWarehouseAndVariantAsync(main, variant);
        var backupStock = await stockRepo.GetByWarehouseAndVariantAsync(backup, variant);

        var listQuery = new ListInventoryTransactionsByWarehouseQueryHandler(txRepo);
        var mainDtos = await listQuery.Handle(new ListInventoryTransactionsByWarehouseQuery(main.Value), CancellationToken.None);
        var backupDtos = await listQuery.Handle(new ListInventoryTransactionsByWarehouseQuery(backup.Value), CancellationToken.None);

        Assert.Equal(48m, mainStock!.QuantityOnHand);
        Assert.Equal(mainStock.QuantityOnHand, mainDtos.Sum(t => t.SignedQuantity));

        Assert.Equal(10m, backupStock!.QuantityOnHand);
        Assert.Equal(backupStock.QuantityOnHand, backupDtos.Sum(t => t.SignedQuantity));

        // Warehouse isolation: no cross-warehouse leakage in ledger queries.
        Assert.All(mainDtos, d => Assert.Equal(main.Value, d.WarehouseId));
        Assert.All(backupDtos, d => Assert.Equal(backup.Value, d.WarehouseId));
        Assert.Equal(6, mainDtos.Count);
        Assert.Equal(2, backupDtos.Count);

        // Verify handlers routed through UnitOfWork atomic execution.
        Assert.Equal(5, uow.SingleLockCalls.Count);
        Assert.Single(uow.MultiLockCalls);
        Assert.Equal(2, uow.MultiLockCalls[0].Count);
    }

    [Fact]
    public async Task NegativeStockGuard_BlocksIssueAndDecreaseAdjustmentWithoutMutatingBalanceOrLedger()
    {
        var stockRepo = new FakeWarehouseStockRepository();
        var txRepo = new FakeInventoryTransactionRepository();
        var adjRepo = new FakeStockAdjustmentRepository();
        var uow = new SpyUnitOfWork();

        var warehouse = WarehouseId.New();
        var variant = ProductVariantId.New();
        var stock = WarehouseStock.Create(warehouse, variant, allowNegativeStock: false);
        stock.Receive(5m);
        stockRepo.Add(stock);

        var issueHandler = new IssueStockCommandHandler(stockRepo, txRepo, uow);
        await Assert.ThrowsAsync<InventoryDomainException>(() =>
            issueHandler.Handle(new IssueStockCommand(stock.Id.Value, 6m, "Over-issue"), CancellationToken.None));

        Assert.Equal(5m, stock.QuantityOnHand);
        Assert.Empty(await txRepo.GetByWarehouseIdAsync(warehouse));

        var dec = StockAdjustment.Create(warehouse, variant, StockAdjustmentType.Decrease, 6m, "Over-adjust");
        adjRepo.Add(dec);
        var adjHandler = new ApplyStockAdjustmentCommandHandler(adjRepo, stockRepo, txRepo, uow);
        await Assert.ThrowsAsync<InventoryDomainException>(() =>
            adjHandler.Handle(new ApplyStockAdjustmentCommand(dec.Id.Value), CancellationToken.None));

        Assert.Equal(5m, stock.QuantityOnHand);
        Assert.Empty(await txRepo.GetByWarehouseIdAsync(warehouse));
    }

    [Fact]
    public async Task DuplicateTransferCompletion_IsPreventedAndLeavesLedgerExact()
    {
        var transferRepo = new FakeStockTransferRepository();
        var stockRepo = new FakeWarehouseStockRepository();
        var txRepo = new FakeInventoryTransactionRepository();
        var uow = new SpyUnitOfWork();

        var source = WarehouseId.New();
        var destination = WarehouseId.New();
        var variant = ProductVariantId.New();

        var sourceStock = WarehouseStock.Create(source, variant);
        sourceStock.Receive(25m);
        stockRepo.Add(sourceStock);

        var transfer = StockTransfer.Create(source, destination, variant, 10m);
        transferRepo.Add(transfer);

        var handler = new CompleteStockTransferCommandHandler(transferRepo, stockRepo, txRepo, uow);

        var first = await handler.Handle(new CompleteStockTransferCommand(transfer.Id.Value), CancellationToken.None);
        Assert.Equal("Completed", first.Status);

        await Assert.ThrowsAsync<InventoryDomainException>(() =>
            handler.Handle(new CompleteStockTransferCommand(transfer.Id.Value), CancellationToken.None));

        var destinationStock = await stockRepo.GetByWarehouseAndVariantAsync(destination, variant);
        Assert.Equal(15m, sourceStock.QuantityOnHand);
        Assert.Equal(10m, destinationStock!.QuantityOnHand);

        var sourceTx = await txRepo.GetByWarehouseIdAsync(source);
        var destTx = await txRepo.GetByWarehouseIdAsync(destination);
        Assert.Single(sourceTx);
        Assert.Single(destTx);
        Assert.Equal(nameof(InventoryTransactionType.TransferOut), sourceTx.Single().TransactionType.ToString());
        Assert.Equal(nameof(InventoryTransactionType.TransferIn), destTx.Single().TransactionType.ToString());
        Assert.Equal(2, uow.MultiLockCalls.Count);
    }

    [Fact]
    public async Task IssueStockCommandHandler_DuplicateReferencedIssue_IsIdempotent()
    {
        var stockRepo = new FakeWarehouseStockRepository();
        var txRepo = new FakeInventoryTransactionRepository();
        var uow = new SpyUnitOfWork();

        var stock = WarehouseStock.Create(WarehouseId.New(), ProductVariantId.New());
        stock.Receive(20m);
        stockRepo.Add(stock);

        var handler = new IssueStockCommandHandler(stockRepo, txRepo, uow);
        var orderId = Guid.NewGuid();
        var command = new IssueStockCommand(stock.Id.Value, 4m, "Order deduction", "Order", orderId);

        var first = await handler.Handle(command, CancellationToken.None);
        var second = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(16m, first.QuantityOnHand);
        Assert.Equal(16m, second.QuantityOnHand);
        Assert.Single(await txRepo.GetByReferenceAsync("Order", orderId));
        Assert.Equal(2, uow.SingleLockCalls.Count);
    }
}
