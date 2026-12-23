using Clovent.Catalog.Application.Prices.Dtos;
using Clovent.Catalog.Application.Prices.Queries;
using Clovent.Catalog.Application.Products.Dtos;
using Clovent.Catalog.Application.Products.Queries;
using Clovent.Catalog.Application.Variants.Dtos;
using Clovent.Catalog.Application.Variants.Queries;
using Clovent.Restaurant.Application.OrderLines.Commands;
using Clovent.Restaurant.Application.OrderLines.Queries;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.KitchenTickets;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Discounts;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.OrderLines;

public class OrderLineHandlerTests
{
    private static FakeMediator CreateCatalogMediator(Guid productVariantId, Guid productId, decimal price, decimal taxRate, bool taxInclusive, bool isAvailable = true, string productStatus = "Active") => new(request =>
    {
        object? response = request switch
        {
            GetProductVariantByIdQuery => new ProductVariantDto(productVariantId, productId, "Standard", "SKU-1", Guid.NewGuid(), "Active", 0, DateTimeOffset.UtcNow, IsAvailable: isAvailable),
            GetProductByIdQuery => new ProductDto(productId, "Cola", "COLA-1", null, null, null, Guid.NewGuid(), taxRate, taxInclusive, productStatus, DateTimeOffset.UtcNow),
            ListProductPricesByVariantQuery => (IReadOnlyCollection<ProductPriceDto>)
                [new ProductPriceDto(Guid.NewGuid(), productVariantId, "Selling", price, Guid.NewGuid(), DateTimeOffset.UtcNow, "Active", DateTimeOffset.UtcNow)],
            _ => throw new NotSupportedException(request.GetType().Name),
        };
        return Task.FromResult<object?>(response);
    });

    [Fact]
    public async Task AddOrderLineCommandHandler_ResolvesPriceAndTaxFromCatalog()
    {
        var orderRepository = new FakeOrderRepository();
        var orderLineRepository = new FakeOrderLineRepository();
        var order = Order.Create(OrderType.TakeAway, MasterData.Warehouses.WarehouseId.New());
        orderRepository.Add(order);

        var productVariantId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var mediator = CreateCatalogMediator(productVariantId, productId, 9.99m, 15m, false);

        var handler = new AddOrderLineCommandHandler(orderRepository, orderLineRepository, mediator);

        var result = await handler.Handle(new AddOrderLineCommand(order.Id.Value, productVariantId, 2, "No ice"), CancellationToken.None);

        Assert.Equal(9.99m, result.UnitPrice);
        Assert.Equal(15m, result.TaxRatePercentage);
        Assert.Equal("No ice", result.Notes);
        Assert.Contains(new OrderLineId(result.OrderLineId), order.OrderLineIds);
    }

    [Theory]
    [InlineData(false, "Active")]
    [InlineData(true, "Inactive")]
    public async Task AddOrderLine_RejectsUnavailableOrInactiveItems(bool available, string productStatus)
    {
        var orders = new FakeOrderRepository();
        var lines = new FakeOrderLineRepository();
        var order = Order.Create(OrderType.TakeAway, MasterData.Warehouses.WarehouseId.New());
        orders.Add(order);
        var variantId = Guid.NewGuid();
        var mediator = CreateCatalogMediator(variantId, Guid.NewGuid(), 180m, 0m, false, available, productStatus);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new AddOrderLineCommandHandler(orders, lines, mediator)
                .Handle(new AddOrderLineCommand(order.Id.Value, variantId, 1m), CancellationToken.None));

        Assert.Empty(order.OrderLineIds);
        Assert.Empty(await lines.GetByOrderIdAsync(order.Id));
    }

    [Fact]
    public async Task SetOrderLineQuantityCommandHandler_Changes()
    {
        var repository = new FakeOrderLineRepository();
        var line = OrderLine.Create(OrderId.New(), Clovent.Catalog.Variants.ProductVariantId.New(), 1, 5m, 0, false);
        repository.Add(line);

        var result = await new SetOrderLineQuantityCommandHandler(repository).Handle(new SetOrderLineQuantityCommand(line.Id.Value, 3), CancellationToken.None);

        Assert.Equal(3, result.Quantity);
    }

    [Fact]
    public async Task VoidThenUnvoid_RoundTrips()
    {
        var repository = new FakeOrderLineRepository();
        var orders = new FakeOrderRepository();
        var order = Order.Create(OrderType.TakeAway, MasterData.Warehouses.WarehouseId.New());
        var line = OrderLine.Create(order.Id, Clovent.Catalog.Variants.ProductVariantId.New(), 1, 5m, 0, false);
        order.AddOrderLine(line.Id);
        orders.Add(order);
        repository.Add(line);
        var audit = new FakeActivityLogEntryRepository();
        var handler = new VoidOrderLineCommandHandler(repository, orders, new FakeKitchenTicketRepository(),
            new FakePaymentRepository(), audit, new FakeDiscountRepository(), new Operator());
        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.Handle(new VoidOrderLineCommand(line.Id.Value, " "), CancellationToken.None));
        Assert.False(line.IsVoided);
        var voided = await handler.Handle(new VoidOrderLineCommand(line.Id.Value, "QA incorrect item"), default);
        Assert.True(voided.IsVoided);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new VoidOrderLineCommand(line.Id.Value, "QA repeat"), default));
        var entry = Assert.Single(audit.GetAll());
        Assert.Equal("QA operator", entry.PerformedBy);
        Assert.Contains("QA incorrect item", entry.Details);
        Assert.Contains("Amount 5", entry.Details);

        var unvoided = await new UnvoidOrderLineCommandHandler(repository).Handle(new UnvoidOrderLineCommand(line.Id.Value), CancellationToken.None);
        Assert.False(unvoided.IsVoided);
    }

    [Fact]
    public async Task RemoveOrderLineCommandHandler_DetachesFromOrderAndVoids()
    {
        var orderRepository = new FakeOrderRepository();
        var orderLineRepository = new FakeOrderLineRepository();
        var order = Order.Create(OrderType.TakeAway, MasterData.Warehouses.WarehouseId.New());
        var line = OrderLine.Create(order.Id, Clovent.Catalog.Variants.ProductVariantId.New(), 1, 5m, 0, false);
        order.AddOrderLine(line.Id);
        orderRepository.Add(order);
        orderLineRepository.Add(line);

        var result = await new RemoveOrderLineCommandHandler(orderRepository, orderLineRepository, new FakeKitchenTicketRepository(), new FakePaymentRepository(), new FakeActivityLogEntryRepository(), new FakeDiscountRepository(), new Operator())
            .Handle(new RemoveOrderLineCommand(order.Id.Value, line.Id.Value), CancellationToken.None);

        Assert.True(result.IsVoided);
        Assert.DoesNotContain(line.Id, order.OrderLineIds);
    }

    [Fact]
    public async Task ListOrderLinesByOrderQueryHandler_FiltersToOrder()
    {
        var repository = new FakeOrderLineRepository();
        var orderId = OrderId.New();
        repository.Add(OrderLine.Create(orderId, Clovent.Catalog.Variants.ProductVariantId.New(), 1, 5m, 0, false));
        repository.Add(OrderLine.Create(orderId, Clovent.Catalog.Variants.ProductVariantId.New(), 1, 5m, 0, false));
        repository.Add(OrderLine.Create(OrderId.New(), Clovent.Catalog.Variants.ProductVariantId.New(), 1, 5m, 0, false));

        var result = await new ListOrderLinesByOrderQueryHandler(repository).Handle(new ListOrderLinesByOrderQuery(orderId.Value), CancellationToken.None);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task OrderLineMutations_WhenOrderCompleted_AreRejected()
    {
        var orderRepository = new FakeOrderRepository();
        var orderLineRepository = new FakeOrderLineRepository();
        var order = Order.Create(OrderType.TakeAway, MasterData.Warehouses.WarehouseId.New());
        var line = OrderLine.Create(order.Id, Clovent.Catalog.Variants.ProductVariantId.New(), 1, 10m, 0, false);
        order.AddOrderLine(line.Id);
        order.Complete();
        orderRepository.Add(order);
        orderLineRepository.Add(line);

        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            new SetOrderLineQuantityCommandHandler(orderLineRepository, orderRepository)
                .Handle(new SetOrderLineQuantityCommand(line.Id.Value, 5), CancellationToken.None));

        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            new SetOrderLineNotesCommandHandler(orderLineRepository, orderRepository)
                .Handle(new SetOrderLineNotesCommand(line.Id.Value, "Tamper"), CancellationToken.None));

        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            new OverrideOrderLinePriceCommandHandler(orderLineRepository, orderRepository)
                .Handle(new OverrideOrderLinePriceCommand(line.Id.Value, 1m, "Tamper", "cashier"), CancellationToken.None));

        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            new VoidOrderLineCommandHandler(orderLineRepository, orderRepository, new FakeKitchenTicketRepository(), new FakePaymentRepository(), new FakeActivityLogEntryRepository(), new FakeDiscountRepository(), new Operator())
                .Handle(new VoidOrderLineCommand(line.Id.Value, "QA incorrect item"), CancellationToken.None));
    }

    [Fact]
    public async Task VoidOrderLineCommandHandler_CancelsKitchenTicketWhenAllTicketLinesVoided()
    {
        var orderRepository = new FakeOrderRepository();
        var orderLineRepository = new FakeOrderLineRepository();
        var ticketRepository = new FakeKitchenTicketRepository();

        var order = Order.Create(OrderType.TakeAway, MasterData.Warehouses.WarehouseId.New());
        var line = OrderLine.Create(order.Id, Clovent.Catalog.Variants.ProductVariantId.New(), 1, 10m, 0, false);
        order.AddOrderLine(line.Id);
        orderRepository.Add(order);
        orderLineRepository.Add(line);

        var ticket = KitchenTicket.Create(order.Id, [line.Id]);
        ticketRepository.Add(ticket);

        await new VoidOrderLineCommandHandler(orderLineRepository, orderRepository, ticketRepository, new FakePaymentRepository(), new FakeActivityLogEntryRepository(), new FakeDiscountRepository(), new Operator())
            .Handle(new VoidOrderLineCommand(line.Id.Value, "QA incorrect item"), CancellationToken.None);

        Assert.Equal(KitchenTicketStatus.Cancelled, ticket.Status);
    }

    private sealed class Operator : ILineChangeOperator
    {
        public Task<string> RequireVoidPermissionAsync(CancellationToken cancellationToken) =>
            Task.FromResult("QA operator");
    }

    [Fact]
    public async Task MissingOperatorPaymentAndKitchenSubmissionProtectLine()
    {
        var orders = new FakeOrderRepository();
        var lines = new FakeOrderLineRepository();
        var tickets = new FakeKitchenTicketRepository();
        var payments = new FakePaymentRepository();
        var audit = new FakeActivityLogEntryRepository();
        var order = Order.Create(OrderType.TakeAway, MasterData.Warehouses.WarehouseId.New());
        var line = OrderLine.Create(order.Id, Clovent.Catalog.Variants.ProductVariantId.New(), 2, 5m, 0, false);
        order.AddOrderLine(line.Id);
        orders.Add(order);
        lines.Add(line);
        var remove = new RemoveOrderLineCommand(order.Id.Value, line.Id.Value);
        var cancel = new VoidOrderLineCommand(line.Id.Value, "QA");
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new RemoveOrderLineCommandHandler(orders, lines, tickets, payments, audit, new FakeDiscountRepository()).Handle(remove, default));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new VoidOrderLineCommandHandler(lines, orders, tickets, payments, audit, new FakeDiscountRepository()).Handle(cancel, default));
        var discounts = new FakeDiscountRepository();
        discounts.Add(Discount.Create(order.Id, DiscountType.FixedAmount, 2m, "QA fixed discount"));
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            new RemoveOrderLineCommandHandler(orders, lines, tickets, payments, audit, discounts, new Operator()).Handle(remove, default));
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            new VoidOrderLineCommandHandler(lines, orders, tickets, payments, audit, discounts, new Operator()).Handle(cancel, default));
        var handler = new RemoveOrderLineCommandHandler(orders, lines, tickets, payments, audit, new FakeDiscountRepository(), new Operator());
        var ticket = KitchenTicket.Create(order.Id, [line.Id]);
        tickets.Add(ticket);
        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(remove, default));
        payments.Add(Clovent.Restaurant.Payments.Payment.Create(order.Id, Clovent.Restaurant.PaymentMethods.PaymentMethodId.New(), 1m));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new VoidOrderLineCommandHandler(lines, orders, tickets, payments, audit, new FakeDiscountRepository(), new Operator()).Handle(cancel, default));
        Assert.False(line.IsVoided);
        Assert.Contains(line.Id, order.OrderLineIds);
        Assert.Empty(audit.GetAll());
    }
}
