using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Execution;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.PaymentMethods;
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
using Xunit;

namespace Clovent.Restaurant.Application.Tests.OrderLines;

public class OrderLineHandlerTests
{
    private static FakeMediator CreateCatalogMediator(Guid productVariantId, Guid productId, decimal price, decimal taxRate, bool taxInclusive) => new(request =>
    {
        object? response = request switch
        {
            GetProductVariantByIdQuery => new ProductVariantDto(productVariantId, productId, "Standard", "SKU-1", Guid.NewGuid(), "Active", 0, DateTimeOffset.UtcNow),
            GetProductByIdQuery => new ProductDto(productId, "Cola", "COLA-1", null, null, null, Guid.NewGuid(), taxRate, taxInclusive, "Active", DateTimeOffset.UtcNow),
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
        using var voidSession = PrivilegedOperationTestSession.Void.SignIn();
        var repository = new FakeOrderLineRepository();
        var line = OrderLine.Create(OrderId.New(), Clovent.Catalog.Variants.ProductVariantId.New(), 1, 5m, 0, false);
        repository.Add(line);

        var voided = await new VoidOrderLineCommandHandler(repository, featureAuthorizationPolicy: PrivilegedOperationTestSession.Void, executionContextAccessor: PrivilegedOperationTestSession.Void.Context).Handle(new VoidOrderLineCommand(line.Id.Value), CancellationToken.None);
        Assert.True(voided.IsVoided);

        var unvoided = await new UnvoidOrderLineCommandHandler(repository).Handle(new UnvoidOrderLineCommand(line.Id.Value), CancellationToken.None);
        Assert.False(unvoided.IsVoided);
    }

    [Theory]
    [InlineData("direct")]
    [InlineData("manager")]
    [InlineData("forged")]
    [InlineData("void token")]
    [InlineData("no actor")]
    [InlineData("no policy")]
    [InlineData("foreign order")]
    [InlineData("overpaid")]
    public async Task RemoveOrderLineCommandHandler_VerifiesAuthorizationAndPreservesFinancialState(string mode)
    {
        var orders = new FakeOrderRepository();
        var lines = new FakeOrderLineRepository();
        var payments = new FakePaymentRepository();
        var audit = new FakeActivityLogEntryRepository();
        var feature = VoidOrderLineCommand.Feature;
        var manager = Guid.NewGuid();
        var actor = mode == "direct" ? manager : Guid.NewGuid();
        var context = new ExecutionContextAccessor();
        using var session = mode == "no actor" ? null : context.BeginScope(new PlatformExecutionContext { UserId = actor });
        var tokens = new ManagerApprovalTokenService();
        var policy = mode == "no policy" ? null : new RemoveLineFeaturePolicy(manager);
        var order = Order.Create(OrderType.TakeAway, MasterData.Warehouses.WarehouseId.New());
        var line = OrderLine.Create(order.Id, Clovent.Catalog.Variants.ProductVariantId.New(), 1, 5m, 0, false);
        order.AddOrderLine(line.Id);
        orders.Add(order);
        lines.Add(line);
        if (mode == "overpaid")
        {
            var payment = Payment.Create(order.Id, PaymentMethodId.New(), 5m);
            order.RecordPayment(payment.Id);
            await payments.AddAsync(payment);
        }

        var handler = new RemoveOrderLineCommandHandler(
            orders, lines, payments, new FakeDiscountRepository(), new FakeServiceChargeRepository(), audit,
            featureAuthorizationPolicy: policy, executionContextAccessor: context, approvalTokenService: tokens);
        var requestedOrder = mode == "foreign order" ? Guid.NewGuid() : order.Id.Value;
        var target = mode == "void token" ? line.Id.Value : RemoveOrderLineCommand.GetApprovalTarget(requestedOrder, line.Id.Value);
        RemoveOrderLineCommand Command() => new(requestedOrder, line.Id.Value,
            mode == "direct" ? null : manager,
            mode is "direct" or "forged" ? null : tokens.IssueApprovalToken(actor, manager, feature, target));

        if (mode is "direct" or "manager")
        {
            var first = Command();
            var result = await handler.Handle(first, CancellationToken.None);
            if (mode == "manager")
                await Assert.ThrowsAsync<RestaurantDomainException>(() => handler.Handle(first, CancellationToken.None));
            Assert.True(result.IsVoided);
            Assert.DoesNotContain(line.Id, order.OrderLineIds);
            Assert.True((await handler.Handle(Command(), CancellationToken.None)).IsVoided);
            var entry = Assert.Single(audit.GetAll());
            Assert.Equal("OrderLineVoided", entry.Action);
            Assert.Equal(actor.ToString(), entry.PerformedBy);
            if (mode == "manager")
                Assert.Contains($"Approved by user {manager}", entry.Details);

            await Assert.ThrowsAsync<RestaurantDomainException>(() =>
                new UnvoidOrderLineCommandHandler(lines, orders).Handle(new UnvoidOrderLineCommand(line.Id.Value), CancellationToken.None));
        }
        else
        {
            if (mode == "overpaid")
                await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(Command(), CancellationToken.None));
            else
                await Assert.ThrowsAsync<RestaurantDomainException>(() => handler.Handle(Command(), CancellationToken.None));
            Assert.False(line.IsVoided);
            Assert.Contains(line.Id, order.OrderLineIds);
            Assert.Empty(audit.GetAll());
            if (mode == "overpaid")
                Assert.Equal(5m, Assert.Single(await payments.GetByOrderIdAsync(order.Id)).Amount);
        }
    }

    private sealed class RemoveLineFeaturePolicy(Guid manager) : IFeatureAuthorizationPolicy
    {
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken) =>
            Task.FromResult(userId == manager && featureCode == VoidOrderLineCommand.Feature);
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
        using var voidSession = PrivilegedOperationTestSession.Void.SignIn();
        using var priceOverrideSession = PrivilegedOperationTestSession.PriceOverride.SignIn();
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
            new OverrideOrderLinePriceCommandHandler(orderLineRepository, orderRepository, featureAuthorizationPolicy: PrivilegedOperationTestSession.PriceOverride, executionContextAccessor: PrivilegedOperationTestSession.PriceOverride.Context)
                .Handle(new OverrideOrderLinePriceCommand(line.Id.Value, 1m, "Tamper", "cashier"), CancellationToken.None));

        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            new VoidOrderLineCommandHandler(orderLineRepository, orderRepository, featureAuthorizationPolicy: PrivilegedOperationTestSession.Void, executionContextAccessor: PrivilegedOperationTestSession.Void.Context)
                .Handle(new VoidOrderLineCommand(line.Id.Value), CancellationToken.None));
    }

    [Fact]
    public async Task VoidOrderLineCommandHandler_CancelsKitchenTicketWhenAllTicketLinesVoided()
    {
        using var voidSession = PrivilegedOperationTestSession.Void.SignIn();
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

        await new VoidOrderLineCommandHandler(orderLineRepository, orderRepository, ticketRepository, featureAuthorizationPolicy: PrivilegedOperationTestSession.Void, executionContextAccessor: PrivilegedOperationTestSession.Void.Context)
            .Handle(new VoidOrderLineCommand(line.Id.Value), CancellationToken.None);

        Assert.Equal(KitchenTicketStatus.Cancelled, ticket.Status);
    }
}
