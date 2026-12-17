using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Application.Orders.Commands;
using Clovent.Restaurant.Application.Orders.Queries;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.Orders;

public class PaidDeliveryTests
{
    [Fact]
    public async Task PaidDeliveryStaysInFulfillmentOnlyUntilDelivered()
    {
        var repo = new FakeOrderRepository();
        var order = Order.Create(OrderType.Delivery, WarehouseId.New());
        order.SetDeliveryDetails(OrderSource.Phone, "QA", "000", "QA", null, 100);
        order.AddOrderLine(OrderLineId.New());
        order.SetReceiptSnapshot("{}");
        order.Complete();
        repo.Add(order);
        var list = new ListOpenOrdersQueryHandler(repo);
        var query = new ListOpenOrdersQuery { IncludePendingPaidDeliveries = true };
        Assert.Empty(await list.Handle(new(), default));
        Assert.Single(await list.Handle(query, default));
        var handler = new AdvanceDeliveryCommandHandler(repo);
        Task Advance(DeliveryStatus next, string? rider = null) =>
            handler.Handle(new(order.Id.Value, next, rider), default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Advance(DeliveryStatus.Delivered));
        await Advance(DeliveryStatus.Preparing);
        await Advance(DeliveryStatus.Ready);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Advance(DeliveryStatus.Preparing));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Advance(DeliveryStatus.OutForDelivery, " "));
        await Advance(DeliveryStatus.OutForDelivery, "QA rider");
        Assert.Single(await list.Handle(query, default));
        await Advance(DeliveryStatus.Delivered);
        Assert.Empty(await list.Handle(query, default));
        Assert.Equal(OrderStatus.Completed, order.Status);
        Assert.Equal(100m, order.DeliveryFee);
        Assert.Equal("{}", order.ReceiptSnapshotJson);
    }
}
