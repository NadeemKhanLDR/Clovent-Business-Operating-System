using System.Text.Json;
using Clovent.Inventory.Application.Transactions.Dtos;
using Clovent.Inventory.Application.Transactions.Queries;
using Clovent.Inventory.Application.WarehouseStocks.Commands;
using Clovent.Restaurant.Application.Outbox.Dtos;
using Clovent.Restaurant.Application.Outbox.Handlers;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.Outbox;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.Outbox;

public class RefundRestockReplayTests
{
    [Theory]
    [InlineData("Receipt")]
    [InlineData("OpeningBalance")]
    public async Task InterruptedRefundRestocksOnlyMissingVariantsOnRetry(string transactionType)
    {
        var warehouse = Guid.NewGuid();
        var refund = Guid.NewGuid();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var payload = new InventoryPostingPayload(refund, "RF-1", warehouse,
            [new(first, "A", "First", 1m), new(first, "A", "First", 2m), new(second, "B", "Second", 4m)],
            IsRestock: true, ReferenceType: "Refund");
        var message = OutboxMessage.Create(OutboxMessageType.InventoryPosting, "Refund",
            refund.ToString(), refund.ToString(), JsonSerializer.Serialize(payload));
        var ledger = new List<InventoryTransactionDto>();
        var interrupt = true;
        var mediator = new FakeMediator(request =>
        {
            if (request is ListInventoryTransactionsByReferenceQuery query)
            {
                Assert.Equal("Refund", query.ReferenceType);
                Assert.Equal(refund, query.ReferenceId);
                return Task.FromResult<object?>(ledger.ToArray());
            }

            var receive = Assert.IsType<OpenOrReceiveStockCommand>(request);
            Assert.Equal(warehouse, receive.WarehouseId);
            Assert.Equal(refund, receive.ReferenceId);
            Assert.Equal("Refund", receive.ReferenceType);
            if (interrupt && receive.ProductVariantId == second)
            {
                interrupt = false;
                throw new TimeoutException("Interrupted after first stock receipt");
            }
            ledger.Add(new InventoryTransactionDto(Guid.NewGuid(), warehouse, receive.ProductVariantId,
                transactionType, receive.Quantity, receive.ReferenceType, receive.ReferenceId, null, DateTimeOffset.UtcNow));
            return Task.FromResult<object?>(null);
        });
        var handler = new InventoryPostingOutboxHandler(mediator, NullLogger<InventoryPostingOutboxHandler>.Instance);

        await Assert.ThrowsAsync<TimeoutException>(() => handler.HandleAsync(message, CancellationToken.None));
        Assert.Equal(3m, Assert.Single(ledger).Quantity);
        await handler.HandleAsync(message, CancellationToken.None);
        await handler.HandleAsync(message, CancellationToken.None);
        Assert.Equal(2, ledger.Count);
        Assert.Equal(3m, ledger.Single(t => t.ProductVariantId == first).Quantity);
        Assert.Equal(4m, ledger.Single(t => t.ProductVariantId == second).Quantity);
    }
}
