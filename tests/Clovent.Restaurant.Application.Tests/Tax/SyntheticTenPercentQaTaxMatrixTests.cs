// ============================================================================
// SYNTHETIC QA RATE NOTICE:
// The 10.00% tax rate used throughout this test suite is a SYNTHETIC QA rate
// chosen solely for deterministic calculation matrix verification.
// It is NOT an official statutory tax rate for any jurisdiction.
// ============================================================================

using Clovent.Catalog.Variants;
using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Application.Discounts.Dtos;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.Application.Orders;
using Clovent.Restaurant.Application.Payments.Dtos;
using Clovent.Restaurant.Application.Refunds.Commands;
using Clovent.Restaurant.Application.ServiceCharges.Dtos;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.DomainServices;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Refunds;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.Tax;

/// <summary>
/// Deterministic RC20 QA tax calculation matrix using a SYNTHETIC 10.00% QA rate
/// (NOT an official statutory rate). Covers exclusive, inclusive, manual price change,
/// order discounts (NetOfDiscount vs GrossBase), service charge separation,
/// partial/full refund tax reversal, and exact MidpointRounding.AwayFromZero rounding.
/// </summary>
public sealed class SyntheticTenPercentQaTaxMatrixTests
{
    private const decimal SyntheticQaTaxRate = 10.00m;
    private const string SyntheticQaAuthority = "QA-SYNTH";
    private const string SyntheticQaTaxCode = "QA-SYNTH-10";
    private const string SyntheticQaPolicyTag = "QA-SYNTH-10-AwayFromZero-v1";

    private static OrderLineDto CreateLine(
        decimal quantity,
        decimal unitPrice,
        decimal taxRate = SyntheticQaTaxRate,
        bool taxInclusive = false,
        decimal? originalUnitPrice = null,
        bool isPriceOverridden = false,
        bool isVoided = false) =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            quantity,
            unitPrice,
            originalUnitPrice ?? unitPrice,
            isPriceOverridden,
            isPriceOverridden ? "QA manual price override" : null,
            isPriceOverridden ? "QA-Manager" : null,
            isPriceOverridden ? DateTimeOffset.UtcNow : null,
            taxRate,
            taxInclusive,
            null,
            isVoided,
            MoneyRoundingPolicy.RoundMoney(quantity * unitPrice),
            DateTimeOffset.UtcNow,
            TaxClassification: taxRate > 0m ? "Taxable" : "Exempt",
            TaxAuthority: SyntheticQaAuthority,
            TaxCode: taxRate > 0m ? SyntheticQaTaxCode : "QA-EXEMPT-0");

    private static DiscountDto CreateDiscount(string type, decimal value) =>
        new(Guid.NewGuid(), Guid.NewGuid(), type, value, "QA synthetic discount", DateTimeOffset.UtcNow);

    private static ServiceChargeDto CreateServiceCharge(string type, decimal value) =>
        new(Guid.NewGuid(), Guid.NewGuid(), type, value, "QA synthetic service charge", DateTimeOffset.UtcNow);

    private static ProcessRefundCommandHandler CreateRefundHandler(
        FakeRefundRepository refundRepo,
        FakeOrderRepository orderRepo,
        FakeOrderLineRepository orderLineRepo,
        FakePaymentRepository paymentRepo,
        PaymentMethod cashMethod) =>
        new(
            refundRepo,
            orderRepo,
            orderLineRepo,
            paymentRepo,
            new FakeCustomerRepository(),
            new FakeCustomerLedgerEntryRepository(),
            new FakeActivityLogEntryRepository(),
            new FakeMediator(),
            new FakeUnitOfWork(),
            paymentMethodRepository: new StubPaymentMethodRepository([cashMethod]));

    private sealed class StubPaymentMethodRepository : IPaymentMethodRepository
    {
        private readonly List<PaymentMethod> _methods;

        public StubPaymentMethodRepository(IEnumerable<PaymentMethod> methods) => _methods = methods.ToList();

        public Task<PaymentMethod?> GetByIdAsync(PaymentMethodId id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_methods.FirstOrDefault(m => m.Id == id));

        public Task<IReadOnlyCollection<PaymentMethod>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<PaymentMethod>>(_methods);

        public Task AddAsync(PaymentMethod paymentMethod, CancellationToken cancellationToken = default)
        {
            _methods.Add(paymentMethod);
            return Task.CompletedTask;
        }

        public void Update(PaymentMethod paymentMethod) { }
    }

    // ------------------------------------------------------------------------
    // 1. Tax-Exclusive 10% (Single & Multi-Line) — SYNTHETIC QA RATE
    // ------------------------------------------------------------------------

    [Fact]
    public void Exclusive10_SingleLine_AddsTaxOnTop()
    {
        var input = new[]
        {
            new TaxCalculationLineInput(
                Guid.NewGuid(),
                Quantity: 1m,
                UnitPrice: 100.00m,
                Authority: SyntheticQaAuthority,
                TaxCode: SyntheticQaTaxCode,
                TaxRatePercentage: SyntheticQaTaxRate,
                TaxIsInclusive: false)
        };

        var result = TaxCalculator.Calculate(input, orderDiscountAmount: 0m, TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(100.00m, result.SubtotalGross);
        Assert.Equal(100.00m, result.TotalTaxableBase);
        Assert.Equal(10.00m, result.TotalExclusiveTax);
        Assert.Equal(0.00m, result.TotalInclusiveTax);
        Assert.Equal(10.00m, result.TotalTax);
        Assert.Equal(110.00m, result.TotalLinesPayable);
    }

    [Fact]
    public void Exclusive10_MultiLine_CalculatesAndSumsPerLineRoundedTax()
    {
        var lines = new[]
        {
            CreateLine(2m, 50.00m, taxRate: SyntheticQaTaxRate, taxInclusive: false),   // 100.00 -> tax 10.00
            CreateLine(1m, 150.00m, taxRate: SyntheticQaTaxRate, taxInclusive: false),  // 150.00 -> tax 15.00
            CreateLine(3m, 33.33m, taxRate: SyntheticQaTaxRate, taxInclusive: false)    //  99.99 -> tax 10.00 (9.999 AwayFromZero)
        };

        var totals = OrderTotalsCalculator.Calculate(lines, [], [], [], TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(349.99m, totals.Subtotal);
        Assert.Equal(349.99m, totals.TaxableBaseTotal);
        Assert.Equal(35.00m, totals.ExclusiveTaxTotal);
        Assert.Equal(0.00m, totals.InclusiveTaxTotal);
        Assert.Equal(35.00m, totals.TaxTotal);
        Assert.Equal(384.99m, totals.GrandTotal);
    }

    // ------------------------------------------------------------------------
    // 2. Tax-Inclusive 10% Extraction — SYNTHETIC QA RATE
    // ------------------------------------------------------------------------

    [Fact]
    public void Inclusive10_ExactDivisiblePrice_ExtractsTaxWithoutAddingToGrandTotal()
    {
        var lines = new[]
        {
            CreateLine(1m, 110.00m, taxRate: SyntheticQaTaxRate, taxInclusive: true)
        };

        var totals = OrderTotalsCalculator.Calculate(lines, [], [], [], TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(110.00m, totals.Subtotal);
        Assert.Equal(100.00m, totals.TaxableBaseTotal);
        Assert.Equal(0.00m, totals.ExclusiveTaxTotal);
        Assert.Equal(10.00m, totals.InclusiveTaxTotal);
        Assert.Equal(10.00m, totals.TaxTotal);
        Assert.Equal(110.00m, totals.GrandTotal);
    }

    [Fact]
    public void Inclusive10_NonTerminatingDivision_ExtractsExactAwayFromZeroTax()
    {
        // 100.00 / 1.10 = 90.909090... -> pre-tax rounded AwayFromZero = 90.91; tax = 100.00 - 90.91 = 9.09
        var lines = new[]
        {
            CreateLine(1m, 100.00m, taxRate: SyntheticQaTaxRate, taxInclusive: true)
        };

        var totals = OrderTotalsCalculator.Calculate(lines, [], [], [], TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(100.00m, totals.Subtotal);
        Assert.Equal(90.91m, totals.TaxableBaseTotal);
        Assert.Equal(0.00m, totals.ExclusiveTaxTotal);
        Assert.Equal(9.09m, totals.InclusiveTaxTotal);
        Assert.Equal(9.09m, totals.TaxTotal);
        Assert.Equal(100.00m, totals.GrandTotal);
    }

    [Fact]
    public void InclusiveAndExclusive10_MixedLines_SeparatesTaxBucketsProperly()
    {
        var lines = new[]
        {
            CreateLine(1m, 110.00m, taxRate: SyntheticQaTaxRate, taxInclusive: true),   // base 100.00, incl tax 10.00, payable 110.00
            CreateLine(1m, 100.00m, taxRate: SyntheticQaTaxRate, taxInclusive: false)   // base 100.00, excl tax 10.00, payable 110.00
        };

        var totals = OrderTotalsCalculator.Calculate(lines, [], [], [], TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(210.00m, totals.Subtotal);
        Assert.Equal(200.00m, totals.TaxableBaseTotal);
        Assert.Equal(10.00m, totals.InclusiveTaxTotal);
        Assert.Equal(10.00m, totals.ExclusiveTaxTotal);
        Assert.Equal(20.00m, totals.TaxTotal);
        Assert.Equal(220.00m, totals.GrandTotal); // subtotal 210 + excl tax 10 = 220
    }

    // ------------------------------------------------------------------------
    // 3. Manual Price Change (2 x 100 -> 125 = 250 + 10% excl = 275.00)
    // ------------------------------------------------------------------------

    [Fact]
    public void ManualPriceChange_TwoTimes100OverriddenTo125_Exclusive10_Equals275()
    {
        var lines = new[]
        {
            CreateLine(
                quantity: 2m,
                unitPrice: 125.00m,
                taxRate: SyntheticQaTaxRate,
                taxInclusive: false,
                originalUnitPrice: 100.00m,
                isPriceOverridden: true)
        };

        var totals = OrderTotalsCalculator.Calculate(lines, [], [], [], TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(250.00m, totals.Subtotal);
        Assert.Equal(250.00m, totals.TaxableBaseTotal);
        Assert.Equal(25.00m, totals.ExclusiveTaxTotal);
        Assert.Equal(25.00m, totals.TaxTotal);
        Assert.Equal(275.00m, totals.GrandTotal);
    }

    // ------------------------------------------------------------------------
    // 4. Order Discount (10% Percentage & Fixed) — NetOfDiscount vs GrossBase
    // ------------------------------------------------------------------------

    [Fact]
    public void OrderDiscount_Percentage10_Exclusive10_NetOfDiscount()
    {
        var lines = new[] { CreateLine(1m, 100.00m, taxRate: SyntheticQaTaxRate, taxInclusive: false) };
        var discounts = new[] { CreateDiscount("Percentage", 10m) };

        var totals = OrderTotalsCalculator.Calculate(lines, discounts, [], [], TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(100.00m, totals.Subtotal);
        Assert.Equal(10.00m, totals.DiscountTotal);
        Assert.Equal(90.00m, totals.TaxableBaseTotal);
        Assert.Equal(9.00m, totals.ExclusiveTaxTotal);
        Assert.Equal(9.00m, totals.TaxTotal);
        Assert.Equal(99.00m, totals.GrandTotal);
    }

    [Fact]
    public void OrderDiscount_Percentage10_Exclusive10_GrossBase()
    {
        var lines = new[] { CreateLine(1m, 100.00m, taxRate: SyntheticQaTaxRate, taxInclusive: false) };
        var discounts = new[] { CreateDiscount("Percentage", 10m) };

        var totals = OrderTotalsCalculator.Calculate(lines, discounts, [], [], TaxCalculationPolicy.GrossBase);

        Assert.Equal(100.00m, totals.Subtotal);
        Assert.Equal(10.00m, totals.DiscountTotal);
        Assert.Equal(100.00m, totals.TaxableBaseTotal);
        Assert.Equal(10.00m, totals.ExclusiveTaxTotal);
        Assert.Equal(10.00m, totals.TaxTotal);
        Assert.Equal(100.00m, totals.GrandTotal); // 100 - 10 + 10 = 100
    }

    [Fact]
    public void OrderDiscount_Fixed25_MultiLine_Exclusive10_NetOfDiscount()
    {
        var lines = new[]
        {
            CreateLine(2m, 50.00m, taxRate: SyntheticQaTaxRate, taxInclusive: false),   // gross 100, alloc 12.50, net 87.50, tax 8.75
            CreateLine(1m, 100.00m, taxRate: SyntheticQaTaxRate, taxInclusive: false)   // gross 100, alloc 12.50, net 87.50, tax 8.75
        };
        var discounts = new[] { CreateDiscount("FixedAmount", 25.00m) };

        var totals = OrderTotalsCalculator.Calculate(lines, discounts, [], [], TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(200.00m, totals.Subtotal);
        Assert.Equal(25.00m, totals.DiscountTotal);
        Assert.Equal(175.00m, totals.TaxableBaseTotal);
        Assert.Equal(17.50m, totals.TaxTotal);
        Assert.Equal(192.50m, totals.GrandTotal);
    }

    [Fact]
    public void OrderDiscount_Fixed25_MultiLine_Exclusive10_GrossBase()
    {
        var lines = new[]
        {
            CreateLine(2m, 50.00m, taxRate: SyntheticQaTaxRate, taxInclusive: false),   // gross 100, tax 10.00
            CreateLine(1m, 100.00m, taxRate: SyntheticQaTaxRate, taxInclusive: false)   // gross 100, tax 10.00
        };
        var discounts = new[] { CreateDiscount("FixedAmount", 25.00m) };

        var totals = OrderTotalsCalculator.Calculate(lines, discounts, [], [], TaxCalculationPolicy.GrossBase);

        Assert.Equal(200.00m, totals.Subtotal);
        Assert.Equal(25.00m, totals.DiscountTotal);
        Assert.Equal(200.00m, totals.TaxableBaseTotal);
        Assert.Equal(20.00m, totals.TaxTotal);
        Assert.Equal(195.00m, totals.GrandTotal); // 200 - 25 + 20 = 195
    }

    [Fact]
    public void OrderDiscount_Percentage10_Inclusive10_NetOfDiscount_vs_GrossBase()
    {
        var lines = new[] { CreateLine(1m, 110.00m, taxRate: SyntheticQaTaxRate, taxInclusive: true) };
        var discounts = new[] { CreateDiscount("Percentage", 10m) };

        var net = OrderTotalsCalculator.Calculate(lines, discounts, [], [], TaxCalculationPolicy.NetOfDiscount);
        var gross = OrderTotalsCalculator.Calculate(lines, discounts, [], [], TaxCalculationPolicy.GrossBase);

        // NetOfDiscount: discounted gross 99.00 -> pre-tax 90.00, incl tax 9.00, payable 99.00
        Assert.Equal(11.00m, net.DiscountTotal);
        Assert.Equal(90.00m, net.TaxableBaseTotal);
        Assert.Equal(9.00m, net.InclusiveTaxTotal);
        Assert.Equal(99.00m, net.GrandTotal);

        // GrossBase: discounted gross 99.00, tax base remains 100.00, incl tax 10.00, payable 99.00
        Assert.Equal(11.00m, gross.DiscountTotal);
        Assert.Equal(100.00m, gross.TaxableBaseTotal);
        Assert.Equal(10.00m, gross.InclusiveTaxTotal);
        Assert.Equal(99.00m, gross.GrandTotal);
    }

    [Fact]
    public void OrderDiscount_Fixed10_ThreeEqualLines_HamiltonHareLargestRemainder()
    {
        // 3 x 100.00 = 300.00 gross, fixed discount 10.00 -> 3.34 / 3.33 / 3.33
        // Net bases: 96.66 (tax 9.67), 96.67 (tax 9.67), 96.67 (tax 9.67) -> total tax 29.01
        var lines = new[]
        {
            new TaxCalculationLineInput(Guid.NewGuid(), 1m, 100.00m, Authority: SyntheticQaAuthority, TaxCode: SyntheticQaTaxCode, TaxRatePercentage: SyntheticQaTaxRate, TaxIsInclusive: false),
            new TaxCalculationLineInput(Guid.NewGuid(), 1m, 100.00m, Authority: SyntheticQaAuthority, TaxCode: SyntheticQaTaxCode, TaxRatePercentage: SyntheticQaTaxRate, TaxIsInclusive: false),
            new TaxCalculationLineInput(Guid.NewGuid(), 1m, 100.00m, Authority: SyntheticQaAuthority, TaxCode: SyntheticQaTaxCode, TaxRatePercentage: SyntheticQaTaxRate, TaxIsInclusive: false)
        };

        var result = TaxCalculator.Calculate(lines, orderDiscountAmount: 10.00m, TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(3.34m, result.LineSnapshots[0].AllocatedOrderDiscountAmount);
        Assert.Equal(3.33m, result.LineSnapshots[1].AllocatedOrderDiscountAmount);
        Assert.Equal(3.33m, result.LineSnapshots[2].AllocatedOrderDiscountAmount);
        Assert.Equal(10.00m, result.TotalOrderDiscounts);
        Assert.Equal(290.00m, result.TotalTaxableBase);
        Assert.Equal(29.01m, result.TotalExclusiveTax);
        Assert.Equal(319.01m, result.TotalLinesPayable);
    }

    // ------------------------------------------------------------------------
    // 5. Service Charge + Tax Separation — SYNTHETIC QA RATE
    // ------------------------------------------------------------------------

    [Fact]
    public void ServiceCharge_Percentage10_IsSeparatedFromTaxBaseAndTaxTotal()
    {
        var lines = new[] { CreateLine(1m, 200.00m, taxRate: SyntheticQaTaxRate, taxInclusive: false) };
        var serviceCharges = new[] { CreateServiceCharge("Percentage", 10m) };

        var totals = OrderTotalsCalculator.Calculate(lines, [], serviceCharges, [], TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(200.00m, totals.Subtotal);
        Assert.Equal(20.00m, totals.ServiceChargeTotal);
        Assert.Equal(200.00m, totals.TaxableBaseTotal); // service charge NOT included in taxable base
        Assert.Equal(20.00m, totals.TaxTotal);         // 10% of 200.00, NOT 220.00
        Assert.Equal(240.00m, totals.GrandTotal);      // 200 + 20 + 20
    }

    [Fact]
    public void ServiceCharge_Fixed15_WithDiscount10Percent_StaysSeparateFromTax()
    {
        var lines = new[] { CreateLine(1m, 200.00m, taxRate: SyntheticQaTaxRate, taxInclusive: false) };
        var discounts = new[] { CreateDiscount("Percentage", 10m) };
        var serviceCharges = new[] { CreateServiceCharge("FixedAmount", 15.00m) };

        var totals = OrderTotalsCalculator.Calculate(lines, discounts, serviceCharges, [], TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(200.00m, totals.Subtotal);
        Assert.Equal(20.00m, totals.DiscountTotal);
        Assert.Equal(15.00m, totals.ServiceChargeTotal);
        Assert.Equal(180.00m, totals.TaxableBaseTotal);
        Assert.Equal(18.00m, totals.TaxTotal);
        Assert.Equal(213.00m, totals.GrandTotal); // 200 - 20 + 15 + 18
    }

    // ------------------------------------------------------------------------
    // 6. Partial Refund & Full Refund Tax Reversal — SYNTHETIC QA RATE
    // ------------------------------------------------------------------------

    [Fact]
    public async Task Refund_FullRefund_Exclusive10_ReversesExactGrossDiscountTaxAndTotal()
    {
        var refundRepo = new FakeRefundRepository();
        var orderRepo = new FakeOrderRepository();
        var orderLineRepo = new FakeOrderLineRepository();
        var paymentRepo = new FakePaymentRepository();
        var cashMethod = PaymentMethod.Create(PaymentMethodName.Create("Cash"));

        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await orderRepo.AddAsync(order);

        // 2 @ 125.00 = 250.00 gross, 25.00 discount (10%), 225.00 base, 10% excl tax = 22.50, total = 247.50
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 125.00m, SyntheticQaTaxRate, false);
        line.SetTaxSnapshot("Taxable", SyntheticQaAuthority, SyntheticQaTaxCode, 225.00m, 25.00m, 22.50m, SyntheticQaPolicyTag);
        order.AddOrderLine(line.Id);
        await orderLineRepo.AddAsync(line);

        var payment = Payment.Create(order.Id, cashMethod.Id, 247.50m, null);
        order.RecordPayment(payment.Id);
        await paymentRepo.AddAsync(payment);

        order.AssignDailySalesNumber(1);
        order.Complete();

        var handler = CreateRefundHandler(refundRepo, orderRepo, orderLineRepo, paymentRepo, cashMethod);

        var result = await handler.Handle(new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line.Id.Value, 2m, InventoryDisposition.Restock)],
            "QA synthetic full refund",
            RefundSettlementMethod.CashPayout,
            "QA-SYNTH-FULL-001",
            Guid.NewGuid(),
            "QA Cashier"), CancellationToken.None);

        Assert.Equal(250.00m, result.SubtotalRefunded);
        Assert.Equal(25.00m, result.DiscountReversedTotal);
        Assert.Equal(22.50m, result.TaxReversedTotal);
        Assert.Equal(247.50m, result.GrandTotalRefunded);
    }

    [Fact]
    public async Task Refund_PartialRefund_Exclusive10_ReversesHalfProportionally()
    {
        var refundRepo = new FakeRefundRepository();
        var orderRepo = new FakeOrderRepository();
        var orderLineRepo = new FakeOrderLineRepository();
        var paymentRepo = new FakePaymentRepository();
        var cashMethod = PaymentMethod.Create(PaymentMethodName.Create("Cash"));

        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await orderRepo.AddAsync(order);

        // 2 @ 125.00 = 250.00 gross, 25.00 discount, 225.00 base, 10% excl tax = 22.50, total = 247.50
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 125.00m, SyntheticQaTaxRate, false);
        line.SetTaxSnapshot("Taxable", SyntheticQaAuthority, SyntheticQaTaxCode, 225.00m, 25.00m, 22.50m, SyntheticQaPolicyTag);
        order.AddOrderLine(line.Id);
        await orderLineRepo.AddAsync(line);

        var payment = Payment.Create(order.Id, cashMethod.Id, 247.50m, null);
        order.RecordPayment(payment.Id);
        await paymentRepo.AddAsync(payment);

        order.AssignDailySalesNumber(1);
        order.Complete();

        var handler = CreateRefundHandler(refundRepo, orderRepo, orderLineRepo, paymentRepo, cashMethod);

        var result = await handler.Handle(new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line.Id.Value, 1m, InventoryDisposition.Restock)],
            "QA synthetic partial refund",
            RefundSettlementMethod.CashPayout,
            "QA-SYNTH-PARTIAL-001",
            Guid.NewGuid(),
            "QA Cashier"), CancellationToken.None);

        Assert.Equal(125.00m, result.SubtotalRefunded);
        Assert.Equal(12.50m, result.DiscountReversedTotal);
        Assert.Equal(11.25m, result.TaxReversedTotal);
        Assert.Equal(123.75m, result.GrandTotalRefunded);
    }

    [Fact]
    public async Task Refund_RepeatedPartialRefunds_Exclusive10_ZeroPennyDrift()
    {
        var refundRepo = new FakeRefundRepository();
        var orderRepo = new FakeOrderRepository();
        var orderLineRepo = new FakeOrderLineRepository();
        var paymentRepo = new FakePaymentRepository();
        var cashMethod = PaymentMethod.Create(PaymentMethodName.Create("Cash"));

        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await orderRepo.AddAsync(order);

        // 3 @ 33.33 = 99.99 gross, 10.00 disc, 89.99 base, 10% excl tax = 9.00 (8.999 AwayFromZero), net = 98.99
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 3m, 33.33m, SyntheticQaTaxRate, false);
        line.SetTaxSnapshot("Taxable", SyntheticQaAuthority, SyntheticQaTaxCode, 89.99m, 10.00m, 9.00m, SyntheticQaPolicyTag);
        order.AddOrderLine(line.Id);
        await orderLineRepo.AddAsync(line);

        var payment = Payment.Create(order.Id, cashMethod.Id, 98.99m, null);
        order.RecordPayment(payment.Id);
        await paymentRepo.AddAsync(payment);

        order.AssignDailySalesNumber(1);
        order.Complete();

        var handler = CreateRefundHandler(refundRepo, orderRepo, orderLineRepo, paymentRepo, cashMethod);

        var r1 = await handler.Handle(new ProcessRefundCommand(order.Id.Value, [new RefundItemRequest(line.Id.Value, 1m)], "Step 1", RefundSettlementMethod.CashPayout, "QA-SYNTH-RES-1", Guid.NewGuid(), "QA Cashier"), CancellationToken.None);
        var r2 = await handler.Handle(new ProcessRefundCommand(order.Id.Value, [new RefundItemRequest(line.Id.Value, 1m)], "Step 2", RefundSettlementMethod.CashPayout, "QA-SYNTH-RES-2", Guid.NewGuid(), "QA Cashier"), CancellationToken.None);
        var r3 = await handler.Handle(new ProcessRefundCommand(order.Id.Value, [new RefundItemRequest(line.Id.Value, 1m)], "Step 3", RefundSettlementMethod.CashPayout, "QA-SYNTH-RES-3", Guid.NewGuid(), "QA Cashier"), CancellationToken.None);

        Assert.Equal(99.99m, r1.SubtotalRefunded + r2.SubtotalRefunded + r3.SubtotalRefunded);
        Assert.Equal(10.00m, r1.DiscountReversedTotal + r2.DiscountReversedTotal + r3.DiscountReversedTotal);
        Assert.Equal(9.00m, r1.TaxReversedTotal + r2.TaxReversedTotal + r3.TaxReversedTotal);
        Assert.Equal(98.99m, r1.GrandTotalRefunded + r2.GrandTotalRefunded + r3.GrandTotalRefunded);
    }

    [Fact]
    public async Task Refund_PartialAndFull_Inclusive10_ExtractsAndReversesWithoutDoubleCounting()
    {
        var refundRepo = new FakeRefundRepository();
        var orderRepo = new FakeOrderRepository();
        var orderLineRepo = new FakeOrderLineRepository();
        var paymentRepo = new FakePaymentRepository();
        var cashMethod = PaymentMethod.Create(PaymentMethodName.Create("Cash"));

        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await orderRepo.AddAsync(order);

        // 2 @ 55.00 = 110.00 gross (10% incl.) -> base 100.00, tax 10.00, payable 110.00
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 55.00m, SyntheticQaTaxRate, true);
        line.SetTaxSnapshot("Taxable", SyntheticQaAuthority, SyntheticQaTaxCode, 100.00m, 0.00m, 10.00m, SyntheticQaPolicyTag);
        order.AddOrderLine(line.Id);
        await orderLineRepo.AddAsync(line);

        var payment = Payment.Create(order.Id, cashMethod.Id, 110.00m, null);
        order.RecordPayment(payment.Id);
        await paymentRepo.AddAsync(payment);

        order.AssignDailySalesNumber(1);
        order.Complete();

        var handler = CreateRefundHandler(refundRepo, orderRepo, orderLineRepo, paymentRepo, cashMethod);

        var p1 = await handler.Handle(new ProcessRefundCommand(order.Id.Value, [new RefundItemRequest(line.Id.Value, 1m)], "Inclusive partial 1", RefundSettlementMethod.CashPayout, "QA-SYNTH-INCL-1", Guid.NewGuid(), "QA Cashier"), CancellationToken.None);
        var p2 = await handler.Handle(new ProcessRefundCommand(order.Id.Value, [new RefundItemRequest(line.Id.Value, 1m)], "Inclusive partial 2", RefundSettlementMethod.CashPayout, "QA-SYNTH-INCL-2", Guid.NewGuid(), "QA Cashier"), CancellationToken.None);

        Assert.Equal(55.00m, p1.SubtotalRefunded);
        Assert.Equal(5.00m, p1.TaxReversedTotal);
        Assert.Equal(55.00m, p1.GrandTotalRefunded);

        Assert.Equal(110.00m, p1.SubtotalRefunded + p2.SubtotalRefunded);
        Assert.Equal(10.00m, p1.TaxReversedTotal + p2.TaxReversedTotal);
        Assert.Equal(110.00m, p1.GrandTotalRefunded + p2.GrandTotalRefunded);
    }

    // ------------------------------------------------------------------------
    // 7. Exact AwayFromZero Rounding — SYNTHETIC QA RATE + ORD-91 Reference Check
    // ------------------------------------------------------------------------

    [Theory]
    [InlineData(0.005, 0.01)]
    [InlineData(0.015, 0.02)]
    [InlineData(0.025, 0.03)]
    [InlineData(1.005, 1.01)]
    [InlineData(1.025, 1.03)]
    [InlineData(-0.005, -0.01)]
    [InlineData(0.168, 0.17)]
    public void MoneyRoundingPolicy_EnforcesExactAwayFromZero(double rawDouble, double expectedDouble)
    {
        var raw = (decimal)rawDouble;
        var expected = (decimal)expectedDouble;

        Assert.Equal(MidpointRounding.AwayFromZero, MoneyRoundingPolicy.ApprovedMidpointRounding);
        Assert.Equal(expected, MoneyRoundingPolicy.RoundMoney(raw));
    }

    [Theory]
    [InlineData(0.05, 0.01, 0.06)]   // 0.005 -> 0.01 (NOT 0.00)
    [InlineData(1.15, 0.12, 1.27)]   // 0.115 -> 0.12
    [InlineData(10.05, 1.01, 11.06)] // 1.005 -> 1.01 (NOT 1.00)
    [InlineData(10.25, 1.03, 11.28)] // 1.025 -> 1.03 (NOT 1.02)
    [InlineData(10.45, 1.05, 11.50)] // 1.045 -> 1.05 (NOT 1.04)
    public void TaxCalculator_Exclusive10_MidpointValuesRoundAwayFromZero(double unitPriceDouble, double expectedTaxDouble, double expectedPayableDouble)
    {
        var unitPrice = (decimal)unitPriceDouble;
        var expectedTax = (decimal)expectedTaxDouble;
        var expectedPayable = (decimal)expectedPayableDouble;

        var lines = new[]
        {
            new TaxCalculationLineInput(
                Guid.NewGuid(),
                Quantity: 1m,
                UnitPrice: unitPrice,
                Authority: SyntheticQaAuthority,
                TaxCode: SyntheticQaTaxCode,
                TaxRatePercentage: SyntheticQaTaxRate,
                TaxIsInclusive: false)
        };

        var result = TaxCalculator.Calculate(lines, orderDiscountAmount: 0m, TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(expectedTax, result.TotalExclusiveTax);
        Assert.Equal(expectedPayable, result.TotalLinesPayable);
    }

    [Fact]
    public void Ord91ReferenceVerification_Cola500Std_1_12_At15PercentExclusive_Equals0_17Tax()
    {
        // Historical verification matching ORD-91: COLA-500-STD 1 x 1.12 @ 15% exclusive
        // 1.12 * 0.15 = 0.168 -> rounded AwayFromZero = 0.17, payable = 1.29
        var lines = new[]
        {
            new TaxCalculationLineInput(
                Guid.NewGuid(),
                Quantity: 1m,
                UnitPrice: 1.12m,
                Authority: "REF-VERIFY",
                TaxCode: "REF-15",
                TaxRatePercentage: 15.00m,
                TaxIsInclusive: false)
        };

        var result = TaxCalculator.Calculate(lines, orderDiscountAmount: 0m, TaxCalculationPolicy.NetOfDiscount);

        Assert.Equal(1.12m, result.SubtotalGross);
        Assert.Equal(0.17m, result.TotalExclusiveTax);
        Assert.Equal(1.29m, result.TotalLinesPayable);
    }
}
