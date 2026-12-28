using Clovent.MasterData.Shared.ValueObjects;
using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Application.Discounts.Commands;
using Clovent.Restaurant.Application.Orders.Commands;
using Clovent.Restaurant.Application.Payments.Commands;
using Clovent.Restaurant.Application.ServiceCharges.Commands;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.ServiceCharges;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.Payments;

/// <summary>
/// RC22 subagent 4 regressions for financial state, tender classification and ledger integrity gaps.
/// </summary>
public sealed class Rc22FinancialIntegrityRegressionTests
{
    private static readonly Guid Drawer = Guid.NewGuid();

    private static Customer CreateCustomer(decimal creditLimit = 1000m)
    {
        return Customer.Create(
            EntityCode.Create("C001"),
            "John Doe",
            "123456",
            "Address",
            "john@example.com",
            0m,
            creditLimit,
            null);
    }

    private static Order CreateOrderWithLine(decimal total, FakeOrderLineRepository lineRepository, Customer? customer = null)
    {
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        if (customer is not null)
            order.SetCustomer(customer.Id);
        var line = OrderLine.Create(order.Id, Clovent.Catalog.Variants.ProductVariantId.New(), 1, total, 0, false);
        order.AddOrderLine(line.Id);
        lineRepository.Add(line);
        return order;
    }

    private static RecordPaymentCommandHandler CreateRecordHandler(
        FakeOrderRepository orderRepository,
        FakePaymentRepository paymentRepository,
        FakeCustomerRepository customerRepository,
        FakeCustomerLedgerEntryRepository ledgerRepository,
        FakePaymentMethodRepository paymentMethodRepository,
        FakeOrderLineRepository lineRepository)
    {
        return new RecordPaymentCommandHandler(
            orderRepository,
            paymentRepository,
            customerRepository,
            ledgerRepository,
            paymentMethodRepository,
            lineRepository,
            new FakeDiscountRepository(),
            new FakeServiceChargeRepository());
    }

    [Theory]
    [InlineData("On Account")]
    [InlineData("Customer Account")]
    [InlineData("Customer Credit")]
    [InlineData("Credit")]
    public async Task VoidPayment_CreditMethodAliases_ReversesCustomerBalanceAndLedger(string methodName)
    {
        var orderRepository = new FakeOrderRepository();
        var paymentRepository = new FakePaymentRepository();
        var customerRepository = new FakeCustomerRepository();
        var ledgerRepository = new FakeCustomerLedgerEntryRepository();
        var paymentMethodRepository = new FakePaymentMethodRepository();
        var lineRepository = new FakeOrderLineRepository();

        var customer = CreateCustomer();
        customerRepository.Add(customer);
        var method = PaymentMethod.Create(PaymentMethodName.Create(methodName));
        paymentMethodRepository.Add(method);
        var order = CreateOrderWithLine(150m, lineRepository, customer);
        orderRepository.Add(order);

        var recordHandler = CreateRecordHandler(
            orderRepository, paymentRepository, customerRepository, ledgerRepository, paymentMethodRepository, lineRepository);
        var recorded = await recordHandler.Handle(
            new RecordPaymentCommand(order.Id.Value, method.Id.Value, 150m, ShiftId: Drawer),
            CancellationToken.None);

        Assert.Equal(150m, customer.OutstandingBalance);

        var voidHandler = new VoidPaymentCommandHandler(
            paymentRepository, orderRepository, customerRepository, ledgerRepository, paymentMethodRepository);
        var voided = await voidHandler.Handle(new VoidPaymentCommand(recorded.PaymentId), CancellationToken.None);

        Assert.True(voided.IsVoided);
        Assert.Equal(0m, customer.OutstandingBalance);

        var entries = await ledgerRepository.GetByCustomerIdAsync(customer.Id, CancellationToken.None);
        Assert.Equal(2, entries.Count);
        var reversal = entries.Last();
        Assert.Equal($"VOID-{recorded.PaymentId}", reversal.Reference);
        Assert.Equal($"Void Credit Sale ({order.OrderNumber.Value})", reversal.Description);
        Assert.Equal(0m, reversal.Debit);
        Assert.Equal(150m, reversal.Credit);
        Assert.Equal(0m, reversal.RunningBalance);
    }

    [Theory]
    [InlineData("Customer Advance")]
    [InlineData("Advance")]
    public async Task VoidPayment_AdvanceMethodAliases_RestoresAdvanceBalanceAndLedger(string methodName)
    {
        var orderRepository = new FakeOrderRepository();
        var paymentRepository = new FakePaymentRepository();
        var customerRepository = new FakeCustomerRepository();
        var ledgerRepository = new FakeCustomerLedgerEntryRepository();
        var paymentMethodRepository = new FakePaymentMethodRepository();
        var lineRepository = new FakeOrderLineRepository();

        var customer = CreateCustomer();
        customer.AdjustBalance(-100m);
        customerRepository.Add(customer);
        var method = PaymentMethod.Create(PaymentMethodName.Create(methodName));
        paymentMethodRepository.Add(method);
        var order = CreateOrderWithLine(40m, lineRepository, customer);
        orderRepository.Add(order);

        var recordHandler = CreateRecordHandler(
            orderRepository, paymentRepository, customerRepository, ledgerRepository, paymentMethodRepository, lineRepository);
        var recorded = await recordHandler.Handle(
            new RecordPaymentCommand(order.Id.Value, method.Id.Value, 40m, ShiftId: Drawer),
            CancellationToken.None);

        Assert.Equal(-60m, customer.OutstandingBalance);

        var voidHandler = new VoidPaymentCommandHandler(
            paymentRepository, orderRepository, customerRepository, ledgerRepository, paymentMethodRepository);
        var voided = await voidHandler.Handle(new VoidPaymentCommand(recorded.PaymentId), CancellationToken.None);

        Assert.True(voided.IsVoided);
        Assert.Equal(-100m, customer.OutstandingBalance);

        var entries = await ledgerRepository.GetByCustomerIdAsync(customer.Id, CancellationToken.None);
        Assert.Equal(2, entries.Count);
        var reversal = entries.Last();
        Assert.Equal($"VOID-{recorded.PaymentId}", reversal.Reference);
        Assert.Equal($"Void Customer Advance ({order.OrderNumber.Value})", reversal.Description);
        Assert.Equal(0m, reversal.Debit);
        Assert.Equal(40m, reversal.Credit);
        Assert.Equal(-100m, reversal.RunningBalance);
    }

    [Theory]
    [InlineData("Customer Advance")]
    [InlineData("Advance")]
    public async Task VoidOrder_AdvancePayment_RestoresAdvanceBalanceVoidsPaymentAndWritesLedger(string methodName)
    {
        var orderRepository = new FakeOrderRepository();
        var paymentRepository = new FakePaymentRepository();
        var customerRepository = new FakeCustomerRepository();
        var ledgerRepository = new FakeCustomerLedgerEntryRepository();
        var paymentMethodRepository = new FakePaymentMethodRepository();
        var lineRepository = new FakeOrderLineRepository();

        var customer = CreateCustomer();
        customer.AdjustBalance(-100m);
        customerRepository.Add(customer);
        var method = PaymentMethod.Create(PaymentMethodName.Create(methodName));
        paymentMethodRepository.Add(method);
        var order = CreateOrderWithLine(40m, lineRepository, customer);
        orderRepository.Add(order);

        var recordHandler = CreateRecordHandler(
            orderRepository, paymentRepository, customerRepository, ledgerRepository, paymentMethodRepository, lineRepository);
        await recordHandler.Handle(
            new RecordPaymentCommand(order.Id.Value, method.Id.Value, 40m, ShiftId: Drawer),
            CancellationToken.None);
        Assert.Equal(-60m, customer.OutstandingBalance);

        var voidHandler = new VoidOrderCommandHandler(
            orderRepository,
            new FakeTableRepository(),
            paymentRepository,
            customerRepository,
            ledgerRepository,
            paymentMethodRepository);
        var result = await voidHandler.Handle(new VoidOrderCommand(order.Id.Value, "Mistake"), CancellationToken.None);

        Assert.Equal("Voided", result.Status);
        Assert.Equal(-100m, customer.OutstandingBalance);
        var payment = Assert.Single(await paymentRepository.GetByOrderIdAsync(order.Id, CancellationToken.None));
        Assert.True(payment.IsVoided);

        var entries = await ledgerRepository.GetByCustomerIdAsync(customer.Id, CancellationToken.None);
        Assert.Equal(2, entries.Count);
        var reversal = entries.Last();
        Assert.Equal($"VOID-ORD-{order.Id.Value}", reversal.Reference);
        Assert.Equal($"Void Order Reversal ({order.OrderNumber.Value})", reversal.Description);
        Assert.Equal(0m, reversal.Debit);
        Assert.Equal(40m, reversal.Credit);
        Assert.Equal(-100m, reversal.RunningBalance);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RecordPayment_NonOpenOrder_RejectedBeforeCustomerLedgerOrPaymentMutation(bool completeOrder)
    {
        var orderRepository = new FakeOrderRepository();
        var paymentRepository = new FakePaymentRepository();
        var customerRepository = new FakeCustomerRepository();
        var ledgerRepository = new FakeCustomerLedgerEntryRepository();
        var paymentMethodRepository = new FakePaymentMethodRepository();
        var lineRepository = new FakeOrderLineRepository();

        var customer = CreateCustomer();
        customerRepository.Add(customer);
        var method = PaymentMethod.Create(PaymentMethodName.Create("On Account"));
        paymentMethodRepository.Add(method);
        var order = CreateOrderWithLine(100m, lineRepository, customer);
        orderRepository.Add(order);

        if (completeOrder)
            order.Complete();
        else
            order.Hold();

        var handler = CreateRecordHandler(
            orderRepository, paymentRepository, customerRepository, ledgerRepository, paymentMethodRepository, lineRepository);

        var ex = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            handler.Handle(new RecordPaymentCommand(order.Id.Value, method.Id.Value, 100m, ShiftId: Drawer), CancellationToken.None));

        Assert.Contains("not Open", ex.Message);
        Assert.Equal(0m, customer.OutstandingBalance);
        Assert.Empty(await ledgerRepository.GetByCustomerIdAsync(customer.Id, CancellationToken.None));
        Assert.Empty(await paymentRepository.GetByOrderIdAsync(order.Id, CancellationToken.None));
        Assert.Empty(order.PaymentIds);
    }

    [Fact]
    public async Task ApplyDiscount_OrderWithNonVoidedPayment_RejectedWithoutMutation()
    {
        var orderRepository = new FakeOrderRepository();
        var discountRepository = new FakeDiscountRepository();
        var paymentRepository = new FakePaymentRepository();
        var lineRepository = new FakeOrderLineRepository();
        var order = CreateOrderWithLine(100m, lineRepository);
        orderRepository.Add(order);
        paymentRepository.Add(Payment.Create(order.Id, PaymentMethodId.New(), 10m));

        var handler = new ApplyDiscountToOrderCommandHandler(orderRepository, discountRepository, lineRepository, paymentRepository);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new ApplyDiscountToOrderCommand(order.Id.Value, DiscountType.FixedAmount, 10m, "Loyalty"), CancellationToken.None));

        Assert.Equal("This order has a payment. Use the payment correction workflow.", ex.Message);
        Assert.Empty(order.DiscountIds);
        Assert.Empty(await discountRepository.GetByOrderIdAsync(order.Id, CancellationToken.None));
    }

    [Fact]
    public async Task RemoveDiscount_OrderWithNonVoidedPayment_RejectedWithoutMutation()
    {
        var orderRepository = new FakeOrderRepository();
        var discountRepository = new FakeDiscountRepository();
        var paymentRepository = new FakePaymentRepository();
        var lineRepository = new FakeOrderLineRepository();
        var order = CreateOrderWithLine(100m, lineRepository);
        var discount = Discount.Create(order.Id, DiscountType.FixedAmount, 10m, "Loyalty");
        order.ApplyDiscount(discount.Id);
        discountRepository.Add(discount);
        orderRepository.Add(order);
        paymentRepository.Add(Payment.Create(order.Id, PaymentMethodId.New(), 10m));

        var handler = new RemoveDiscountFromOrderCommandHandler(orderRepository, discountRepository, paymentRepository);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new RemoveDiscountFromOrderCommand(order.Id.Value, discount.Id.Value), CancellationToken.None));

        Assert.Equal("This order has a payment. Use the payment correction workflow.", ex.Message);
        Assert.Contains(discount.Id, order.DiscountIds);
    }

    [Fact]
    public async Task ApplyServiceCharge_OrderWithNonVoidedPayment_RejectedWithoutMutation()
    {
        var orderRepository = new FakeOrderRepository();
        var chargeRepository = new FakeServiceChargeRepository();
        var paymentRepository = new FakePaymentRepository();
        var lineRepository = new FakeOrderLineRepository();
        var order = CreateOrderWithLine(100m, lineRepository);
        orderRepository.Add(order);
        paymentRepository.Add(Payment.Create(order.Id, PaymentMethodId.New(), 10m));

        var handler = new ApplyServiceChargeToOrderCommandHandler(orderRepository, chargeRepository, paymentRepository);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new ApplyServiceChargeToOrderCommand(order.Id.Value, ServiceChargeType.Percentage, 10m, "Service"), CancellationToken.None));

        Assert.Equal("This order has a payment. Use the payment correction workflow.", ex.Message);
        Assert.Empty(order.ServiceChargeIds);
        Assert.Empty(await chargeRepository.GetByOrderIdAsync(order.Id, CancellationToken.None));
    }

    [Fact]
    public async Task RemoveServiceCharge_OrderWithNonVoidedPayment_RejectedWithoutMutation()
    {
        var orderRepository = new FakeOrderRepository();
        var chargeRepository = new FakeServiceChargeRepository();
        var paymentRepository = new FakePaymentRepository();
        var lineRepository = new FakeOrderLineRepository();
        var order = CreateOrderWithLine(100m, lineRepository);
        var charge = ServiceCharge.Create(order.Id, ServiceChargeType.FixedAmount, 5m, "Fee");
        order.ApplyServiceCharge(charge.Id);
        chargeRepository.Add(charge);
        orderRepository.Add(order);
        paymentRepository.Add(Payment.Create(order.Id, PaymentMethodId.New(), 10m));

        var handler = new RemoveServiceChargeFromOrderCommandHandler(orderRepository, chargeRepository, paymentRepository);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new RemoveServiceChargeFromOrderCommand(order.Id.Value, charge.Id.Value), CancellationToken.None));

        Assert.Equal("This order has a payment. Use the payment correction workflow.", ex.Message);
        Assert.Contains(charge.Id, order.ServiceChargeIds);
    }

    [Fact]
    public async Task ApplyDiscount_OrderWithOnlyVoidedPayment_Allowed()
    {
        var orderRepository = new FakeOrderRepository();
        var discountRepository = new FakeDiscountRepository();
        var paymentRepository = new FakePaymentRepository();
        var lineRepository = new FakeOrderLineRepository();
        var order = CreateOrderWithLine(100m, lineRepository);
        orderRepository.Add(order);
        var payment = Payment.Create(order.Id, PaymentMethodId.New(), 10m);
        payment.Void();
        paymentRepository.Add(payment);

        var handler = new ApplyDiscountToOrderCommandHandler(orderRepository, discountRepository, lineRepository, paymentRepository);
        var result = await handler.Handle(
            new ApplyDiscountToOrderCommand(order.Id.Value, DiscountType.FixedAmount, 10m, "Loyalty"), CancellationToken.None);

        Assert.Equal(10m, result.Value);
        Assert.Contains(new DiscountId(result.DiscountId), order.DiscountIds);
    }
}
