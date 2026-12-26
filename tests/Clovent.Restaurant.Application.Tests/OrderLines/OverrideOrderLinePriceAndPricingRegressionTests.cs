using Clovent.Catalog.Variants;
using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Application.Discounts.Dtos;
using Clovent.Restaurant.Application.OrderLines.Commands;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.Application.Orders;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.DomainServices;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.OrderLines;

/// <summary>
/// Independent expected-value regression tests for RC18 price override hardening
/// and order/tax calculation integrity.
/// </summary>
public sealed class OverrideOrderLinePriceAndPricingRegressionTests
{
    [Fact]
    public async Task OverridePrice_TwoUnitsFrom100To125_Totals250AndRecordsAudit()
    {
        var orders = new FakeOrderRepository();
        var lines = new FakeOrderLineRepository();
        var payments = new FakePaymentRepository();
        var audit = new FakeActivityLogEntryRepository();

        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), quantity: 2m, unitPrice: 100m, taxRatePercentage: 0m, taxIsInclusive: false);
        order.AddOrderLine(line.Id);
        orders.Add(order);
        lines.Add(line);

        var handler = new OverrideOrderLinePriceCommandHandler(lines, orders, payments, audit);
        var updated = await handler.Handle(
            new OverrideOrderLinePriceCommand(line.Id.Value, 125m, "  Special catering price  ", "  manager.qa  "),
            CancellationToken.None);

        Assert.True(updated.IsPriceOverridden);
        Assert.Equal(100m, updated.OriginalUnitPrice);
        Assert.Equal(125m, updated.UnitPrice);
        Assert.Equal(250m, updated.LineTotal);
        Assert.Equal("Special catering price", updated.PriceOverrideReason);
        Assert.Equal("manager.qa", updated.PriceOverriddenBy);

        var totals = OrderTotalsCalculator.Calculate([updated], [], [], [], TaxCalculationPolicy.NetOfDiscount);
        Assert.Equal(250.00m, totals.Subtotal);
        Assert.Equal(0.00m, totals.TaxTotal);
        Assert.Equal(250.00m, totals.GrandTotal);
        Assert.Equal(250.00m, totals.Balance);

        var entry = Assert.Single(audit.GetAll());
        Assert.Equal("Override Price", entry.Action);
        Assert.Equal("manager.qa", entry.PerformedBy);
        Assert.Contains("OldPrice 100", entry.Details);
        Assert.Contains("NewPrice 125", entry.Details);
        Assert.Contains("Special catering price", entry.Details);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task OverridePrice_BlankReason_IsRejected(string reason)
    {
        var orders = new FakeOrderRepository();
        var lines = new FakeOrderLineRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 100m, 0m, false);
        order.AddOrderLine(line.Id);
        orders.Add(order);
        lines.Add(line);

        var handler = new OverrideOrderLinePriceCommandHandler(lines, orders, new FakePaymentRepository());
        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.Handle(new OverrideOrderLinePriceCommand(line.Id.Value, 125m, reason, "manager.qa"), CancellationToken.None));

        Assert.False(line.IsPriceOverridden);
        Assert.Equal(100m, line.UnitPrice);
    }

    [Fact]
    public async Task OverridePrice_BlankPerformedBy_IsRejected()
    {
        var orders = new FakeOrderRepository();
        var lines = new FakeOrderLineRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 100m, 0m, false);
        order.AddOrderLine(line.Id);
        orders.Add(order);
        lines.Add(line);

        var handler = new OverrideOrderLinePriceCommandHandler(lines, orders, new FakePaymentRepository());
        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.Handle(new OverrideOrderLinePriceCommand(line.Id.Value, 90m, "Approved discount", "   "), CancellationToken.None));

        Assert.False(line.IsPriceOverridden);
        Assert.Equal(100m, line.UnitPrice);
    }

    [Fact]
    public async Task OverridePrice_NegativeUnitPrice_IsRejected()
    {
        var orders = new FakeOrderRepository();
        var lines = new FakeOrderLineRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 100m, 0m, false);
        order.AddOrderLine(line.Id);
        orders.Add(order);
        lines.Add(line);

        var handler = new OverrideOrderLinePriceCommandHandler(lines, orders, new FakePaymentRepository());
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            handler.Handle(new OverrideOrderLinePriceCommand(line.Id.Value, -1m, "Invalid price", "manager.qa"), CancellationToken.None));

        Assert.False(line.IsPriceOverridden);
        Assert.Equal(100m, line.UnitPrice);
    }

    [Fact]
    public async Task OverridePrice_VoidedLine_IsRejected()
    {
        var orders = new FakeOrderRepository();
        var lines = new FakeOrderLineRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 100m, 0m, false);
        order.AddOrderLine(line.Id);
        line.Void();
        orders.Add(order);
        lines.Add(line);

        var handler = new OverrideOrderLinePriceCommandHandler(lines, orders, new FakePaymentRepository());
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new OverrideOrderLinePriceCommand(line.Id.Value, 125m, "Post-void edit", "manager.qa"), CancellationToken.None));

        Assert.False(line.IsPriceOverridden);
        Assert.Equal(100m, line.UnitPrice);
    }

    [Fact]
    public async Task OverridePrice_LineNotInOrder_IsRejected()
    {
        var orders = new FakeOrderRepository();
        var lines = new FakeOrderLineRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 100m, 0m, false);
        // Intentionally detached from order.OrderLineIds
        orders.Add(order);
        lines.Add(line);

        var handler = new OverrideOrderLinePriceCommandHandler(lines, orders, new FakePaymentRepository());
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new OverrideOrderLinePriceCommand(line.Id.Value, 125m, "Detached line", "manager.qa"), CancellationToken.None));

        Assert.False(line.IsPriceOverridden);
    }

    [Theory]
    [InlineData("Completed")]
    [InlineData("Cancelled")]
    public async Task OverridePrice_NonOpenOrder_IsRejected(string targetStatus)
    {
        var orders = new FakeOrderRepository();
        var lines = new FakeOrderLineRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 100m, 0m, false);
        order.AddOrderLine(line.Id);
        if (targetStatus == "Completed")
            order.Complete();
        else
            order.Cancel("Customer cancelled");

        orders.Add(order);
        lines.Add(line);

        var handler = new OverrideOrderLinePriceCommandHandler(lines, orders, new FakePaymentRepository());
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            handler.Handle(new OverrideOrderLinePriceCommand(line.Id.Value, 125m, "Closed order", "manager.qa"), CancellationToken.None));

        Assert.False(line.IsPriceOverridden);
        Assert.Equal(100m, line.UnitPrice);
    }

    [Fact]
    public async Task OverridePrice_WhenActivePaymentExists_IsRejected_AndVoidedPaymentIsAllowed()
    {
        var orders = new FakeOrderRepository();
        var lines = new FakeOrderLineRepository();
        var payments = new FakePaymentRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 100m, 0m, false);
        order.AddOrderLine(line.Id);
        orders.Add(order);
        lines.Add(line);

        var payment = Payment.Create(order.Id, PaymentMethodId.New(), 50m);
        payments.Add(payment);

        var handler = new OverrideOrderLinePriceCommandHandler(lines, orders, payments);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new OverrideOrderLinePriceCommand(line.Id.Value, 125m, "Paid order edit", "manager.qa"), CancellationToken.None));

        Assert.False(line.IsPriceOverridden);

        payment.Void();
        var updated = await handler.Handle(
            new OverrideOrderLinePriceCommand(line.Id.Value, 125m, "After voided payment", "manager.qa"),
            CancellationToken.None);

        Assert.Equal(125m, updated.UnitPrice);
        Assert.Equal(250m, updated.LineTotal);
    }

    [Fact]
    public void OrderTotals_ExclusiveTax_WithPercentageDiscount_UsesAwayFromZeroRounding()
    {
        // 2 x 100 = 200.00; 10% discount = 20.00; net taxable = 180.00; 16% exclusive tax = 28.80; grand = 208.80
        var line = CreateLineDto(quantity: 2m, unitPrice: 100m, taxRate: 16m, taxInclusive: false);
        var discount = CreateDiscountDto(DiscountType.Percentage, 10m);

        var netResult = OrderTotalsCalculator.Calculate([line], [discount], [], [], TaxCalculationPolicy.NetOfDiscount);
        Assert.Equal(200.00m, netResult.Subtotal);
        Assert.Equal(20.00m, netResult.DiscountTotal);
        Assert.Equal(180.00m, netResult.TaxableBaseTotal);
        Assert.Equal(28.80m, netResult.ExclusiveTaxTotal);
        Assert.Equal(0.00m, netResult.InclusiveTaxTotal);
        Assert.Equal(28.80m, netResult.TaxTotal);
        Assert.Equal(208.80m, netResult.GrandTotal);

        // Gross-base policy keeps taxable base at 200.00 -> tax = 32.00; grand = 200 - 20 + 32 = 212.00
        var grossResult = OrderTotalsCalculator.Calculate([line], [discount], [], [], TaxCalculationPolicy.GrossBase);
        Assert.Equal(200.00m, grossResult.Subtotal);
        Assert.Equal(20.00m, grossResult.DiscountTotal);
        Assert.Equal(200.00m, grossResult.TaxableBaseTotal);
        Assert.Equal(32.00m, grossResult.ExclusiveTaxTotal);
        Assert.Equal(212.00m, grossResult.GrandTotal);
    }

    [Fact]
    public void OrderTotals_InclusiveTax_WithFixedDiscount_ExtractsExactTaxWithoutDoubleCharging()
    {
        // 2 x 100 = 200.00 (16% inclusive); fixed discount = 25.00; discounted gross = 175.00
        // Pre-tax net = RoundAwayFromZero(175 / 1.16) = RoundAwayFromZero(150.862068...) = 150.86
        // Inclusive tax = 175.00 - 150.86 = 24.14; Grand total = 175.00
        var line = CreateLineDto(quantity: 2m, unitPrice: 100m, taxRate: 16m, taxInclusive: true);
        var discount = CreateDiscountDto(DiscountType.FixedAmount, 25m);

        var result = OrderTotalsCalculator.Calculate([line], [discount], [], [], TaxCalculationPolicy.NetOfDiscount);
        Assert.Equal(200.00m, result.Subtotal);
        Assert.Equal(25.00m, result.DiscountTotal);
        Assert.Equal(150.86m, result.TaxableBaseTotal);
        Assert.Equal(0.00m, result.ExclusiveTaxTotal);
        Assert.Equal(24.14m, result.InclusiveTaxTotal);
        Assert.Equal(24.14m, result.TaxTotal);
        Assert.Equal(175.00m, result.GrandTotal);
    }

    [Fact]
    public void OrderTotals_Ord91Scenario_MixedExemptAndSmallTaxableLine_ReconcilesExactly()
    {
        // Demonstrates ORD-91 exact reconciliation:
        // Exempt 135.00 + Taxable(15% excl) 1.25 = Subtotal 136.25
        // 10% discount = RoundAwayFromZero(13.625) = 13.63
        // Hamilton-Hare allocates 0.13 to 1.25 line (1.3625*... -> 0.125 share) or 0.12 -> net 1.12/1.13
        // Either way RoundAwayFromZero(net * 0.15) = 0.17 -> GrandTotal = 136.25 - 13.63 + 0.17 = 122.79
        var exempt = CreateLineDto(quantity: 1m, unitPrice: 135.00m, taxRate: 0m, taxInclusive: false, taxClassification: "Exempt");
        var smallTaxable = CreateLineDto(quantity: 1m, unitPrice: 1.25m, taxRate: 15m, taxInclusive: false, taxClassification: "Taxable");
        var discount = CreateDiscountDto(DiscountType.Percentage, 10m);

        var result = OrderTotalsCalculator.Calculate([exempt, smallTaxable], [discount], [], [], TaxCalculationPolicy.NetOfDiscount);
        Assert.Equal(136.25m, result.Subtotal);
        Assert.Equal(13.63m, result.DiscountTotal);
        Assert.Equal(0.17m, result.TaxTotal);
        Assert.Equal(122.79m, result.GrandTotal);
    }

    private static OrderLineDto CreateLineDto(
        decimal quantity,
        decimal unitPrice,
        decimal taxRate,
        bool taxInclusive,
        string? taxClassification = null)
    {
        var line = OrderLine.Create(
            OrderId.New(),
            ProductVariantId.New(),
            quantity,
            unitPrice,
            taxRate,
            taxInclusive,
            taxClassification: taxClassification);
        return OrderLineDto.FromDomain(line);
    }

    private static DiscountDto CreateDiscountDto(DiscountType type, decimal value)
    {
        var discount = Discount.Create(OrderId.New(), type, value, "Regression test discount");
        return DiscountDto.FromDomain(discount);
    }
}
