using System;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Restaurant.Application.Shifts.Commands;
using Clovent.Restaurant.Application.Shifts.Queries;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Shifts;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.Shifts;

/// <summary>
/// RC23 regressions verifying open shifts expose null counted cash and variance via nullable DTO properties
/// instead of misleading zero/negative shortage values, while preserving backwards-compatible raw fields.
/// </summary>
public sealed class Rc23ShiftSummaryNullabilityRegressionTests
{
    private readonly FakeShiftRepository _shiftRepository = new();
    private readonly FakePaymentRepository _paymentRepository = new();
    private readonly FakePaymentMethodRepository _paymentMethodRepository = new();
    private readonly FakeActivityLogEntryRepository _activityLogRepository = new();

    private static (Guid BranchId, Guid WarehouseId, Guid TerminalId, Guid CashierId) CreateGuids() =>
        (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public async Task GetShiftSummary_OpenShift_ReturnsIsOpenTrueAndNullCountedCashAndVariance()
    {
        var (branchId, warehouseId, terminalId, cashierId) = CreateGuids();
        var opened = await new OpenShiftCommandHandler(_shiftRepository, _activityLogRepository)
            .Handle(new OpenShiftCommand(branchId, warehouseId, terminalId, cashierId, "QA Cashier", 500m), CancellationToken.None);

        var cashMethod = PaymentMethod.Create(PaymentMethodName.Create("Cash"));
        await _paymentMethodRepository.AddAsync(cashMethod, CancellationToken.None);
        await _paymentRepository.AddAsync(Payment.Create(OrderId.New(), cashMethod.Id, 250m, new ShiftId(opened.ShiftId)), CancellationToken.None);

        var summary = await new GetShiftSummaryQueryHandler(_shiftRepository, _paymentRepository, _paymentMethodRepository)
            .Handle(new GetShiftSummaryQuery(opened.ShiftId), CancellationToken.None);

        Assert.Equal(750m, summary.ExpectedCash);

        // Non-breaking RC23 nullable properties accurately represent an uncounted open shift
        Assert.True(summary.IsOpen);
        Assert.Null(summary.CountedCashOrNull);
        Assert.Null(summary.CashVarianceOrNull);
        Assert.True(summary.Shift.IsOpen);
        Assert.Null(summary.Shift.CountedCashOrNull);
        Assert.Null(summary.Shift.CashVarianceOrNull);
        Assert.Equal("Open", summary.BalanceStatus);

        // Backwards-compatible raw fields remain preserved
        Assert.Equal(0m, summary.CountedCash);
        Assert.Equal(-750m, summary.Variance);
    }

    [Theory]
    [InlineData(750, 0, "BALANCED")]
    [InlineData(735, -15, "SHORTAGE")]
    [InlineData(770, 20, "EXCESS")]
    public async Task GetShiftSummary_ClosedShift_ReturnsIsOpenFalseAndExactCountedCashAndVariance(
        decimal countedCash,
        decimal expectedVariance,
        string expectedBalanceStatus)
    {
        var (branchId, warehouseId, terminalId, cashierId) = CreateGuids();
        var opened = await new OpenShiftCommandHandler(_shiftRepository, _activityLogRepository)
            .Handle(new OpenShiftCommand(branchId, warehouseId, terminalId, cashierId, "QA Cashier", 500m), CancellationToken.None);

        var cashMethod = PaymentMethod.Create(PaymentMethodName.Create("Cash"));
        await _paymentMethodRepository.AddAsync(cashMethod, CancellationToken.None);
        await _paymentRepository.AddAsync(Payment.Create(OrderId.New(), cashMethod.Id, 250m, new ShiftId(opened.ShiftId)), CancellationToken.None);

        var reason = expectedVariance == 0m ? null : "QA variance check";
        await new CloseShiftCommandHandler(_shiftRepository, _paymentRepository, _paymentMethodRepository, _activityLogRepository)
            .Handle(new CloseShiftCommand(opened.ShiftId, countedCash, reason), CancellationToken.None);

        var summary = await new GetShiftSummaryQueryHandler(_shiftRepository, _paymentRepository, _paymentMethodRepository)
            .Handle(new GetShiftSummaryQuery(opened.ShiftId), CancellationToken.None);

        Assert.Equal(750m, summary.ExpectedCash);
        Assert.Equal(expectedBalanceStatus, summary.BalanceStatus);

        Assert.False(summary.IsOpen);
        Assert.Equal(countedCash, summary.CountedCashOrNull);
        Assert.Equal(expectedVariance, summary.CashVarianceOrNull);
        Assert.False(summary.Shift.IsOpen);
        Assert.Equal(countedCash, summary.Shift.CountedCashOrNull);
        Assert.Equal(expectedVariance, summary.Shift.CashVarianceOrNull);

        // Backwards-compatible raw fields remain exact
        Assert.Equal(countedCash, summary.CountedCash);
        Assert.Equal(expectedVariance, summary.Variance);
    }
}
