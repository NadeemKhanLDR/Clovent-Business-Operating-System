using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Identity.Branches;
using Clovent.Restaurant.Application.Customers.Commands;
using Clovent.Restaurant.Application.DayClose.Dtos;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.Application.Shifts.Services;
using Clovent.Restaurant.DayClose;
using Clovent.Restaurant.DomainServices;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Refunds;
using Clovent.Restaurant.Shifts;
using MediatR;

namespace Clovent.Restaurant.Application.DayClose.Queries;

/// <summary>Query to retrieve the daily close summary and open shift prerequisites for a business date.</summary>
public sealed record GetBusinessDaySummaryQuery(Guid BranchId, DateOnly BusinessDate) : IRequest<BusinessDaySummaryDto>;

/// <summary>Handles <see cref="GetBusinessDaySummaryQuery"/>.</summary>
public sealed class GetBusinessDaySummaryQueryHandler(
    IBusinessDayCloseRepository dayCloseRepository,
    IShiftRepository shiftRepository,
    IPaymentRepository paymentRepository,
    IPaymentMethodRepository paymentMethodRepository,
    IBusinessDateProvider businessDateProvider,
    IOrderRepository? orderRepository = null,
    IOrderLineRepository? orderLineRepository = null,
    IRefundRepository? refundRepository = null,
    ICustomerLedgerEntryRepository? ledgerRepository = null) : IRequestHandler<GetBusinessDaySummaryQuery, BusinessDaySummaryDto>
{
    /// <inheritdoc/>
    public async Task<BusinessDaySummaryDto> Handle(GetBusinessDaySummaryQuery request, CancellationToken cancellationToken)
    {
        var branchId = new BranchId(request.BranchId);

        // 1. Check if already closed
        var existingClose = await dayCloseRepository.GetByBranchAndDateAsync(branchId, request.BusinessDate, cancellationToken);
        var existingCloseDto = existingClose != null ? BusinessDayCloseDto.FromDomain(existingClose) : null;

        // 2. Resolve UTC window for this operating business date
        var (startUtc, endUtc) = businessDateProvider.GetUtcRangeForBusinessDate(request.BusinessDate);

        // 3. Retrieve shifts for this branch covering this operating period
        var shifts = await shiftRepository.SearchShiftsAsync(
            fromDateUtc: startUtc,
            toDateUtc: endUtc,
            cancellationToken: cancellationToken);

        var branchShifts = shifts.Where(s => s.BranchId == branchId).ToList();

        // Also check if any open shift exists on this branch even if opened slightly earlier
        var openShiftsList = branchShifts.Where(s => s.Status == ShiftStatus.Open).ToList();
        var closedShiftsList = branchShifts.Where(s => s.Status == ShiftStatus.Closed).ToList();

        var shiftRefundsByShiftId = new Dictionary<Guid, IReadOnlyList<Refund>>();
        if (refundRepository != null)
        {
            foreach (var s in branchShifts)
            {
                shiftRefundsByShiftId[s.Id.Value] = await refundRepository.GetByShiftIdAsync(s.Id, cancellationToken);
            }
        }

        ShiftDayCloseItemDto MapShiftItem(Shift s, decimal cashIn = 0m, decimal cashOut = 0m,
            decimal cashSales = 0m, decimal cashCollections = 0m)
        {
            var sRefunds = shiftRefundsByShiftId.GetValueOrDefault(s.Id.Value) ?? [];
            var sCashRefunds = sRefunds
                .Where(r => r.SettlementMethod == RefundSettlementMethod.CashPayout)
                .Sum(r => r.GrandTotalRefunded);
            var sCreditRefunds = sRefunds
                .Where(r => r.SettlementMethod == RefundSettlementMethod.CustomerAccountCredit)
                .Sum(r => r.GrandTotalRefunded);

            return new ShiftDayCloseItemDto(
                s.Id.Value,
                s.ShiftNumber,
                s.CashierName,
                s.TerminalId.Value,
                s.OpenedAtUtc,
                s.ClosedAtUtc,
                s.Status.ToString(),
                s.StartingCash,
                s.Status == ShiftStatus.Open
                    ? ShiftCashReconciliation.CalculateExpectedCash(
                        s.StartingCash, cashIn, cashSales, cashCollections, sCashRefunds, cashOut)
                    : s.ExpectedCash,
                s.CountedCash,
                s.CashVariance,
                s.VarianceReason,
                MoneyRoundingPolicy.RoundMoney(sCashRefunds),
                MoneyRoundingPolicy.RoundMoney(sCreditRefunds));
        }

        // Map to ShiftDayCloseItemDto
        var openShiftDtos = new List<ShiftDayCloseItemDto>(openShiftsList.Count);
        var closedShiftDtos = closedShiftsList.Select(s => MapShiftItem(s)).ToList();

        // Payment classification
        var allPaymentMethods = await paymentMethodRepository.GetAllAsync(cancellationToken);
        var methodsById = allPaymentMethods.ToDictionary(m => m.Id);

        decimal totalCashSales = 0m;
        decimal totalCardSales = 0m;
        decimal totalOtherSales = 0m;
        decimal totalCashIn = 0m;
        decimal totalCashOut = 0m;
        decimal customerCollections = 0m;
        decimal totalVariance = 0m;
        var distinctOrderIds = new HashSet<Guid>();

        foreach (var shift in branchShifts)
        {
            var shiftCashIn = shift.CashMovements.Where(m => m.Type == CashMovementType.CashIn).Sum(m => m.Amount);
            var shiftCashOut = ShiftCashReconciliation.Withdrawals(shift);
            totalCashIn += shiftCashIn;
            totalCashOut += shiftCashOut;

            if (shift.Status == ShiftStatus.Closed)
            {
                totalVariance += shift.CashVariance;
            }

            decimal shiftCashCollections = 0m;
            if (ledgerRepository is not null && (existingClose is null || shift.Status == ShiftStatus.Open))
            {
                var entries = await ledgerRepository.GetByShiftIdAsync(shift.Id, cancellationToken);
                if (existingClose is null)
                    customerCollections += entries.Where(e => e.Credit > 0m
                        && e.PaymentMethod is { } tender && CustomerCollectionTender.IsReceivable(tender)).Sum(e => e.Credit);
                if (shift.Status == ShiftStatus.Open)
                    shiftCashCollections = entries.Where(e => e.Credit > 0m
                        && string.Equals(e.PaymentMethod, "Cash", StringComparison.OrdinalIgnoreCase)).Sum(e => e.Credit);
            }

            var payments = await paymentRepository.GetByShiftIdAsync(shift.Id, cancellationToken);
            decimal shiftCashSales = 0m;
            foreach (var p in payments.Where(p => !p.IsVoided))
            {
                distinctOrderIds.Add(p.OrderId.Value);
                if (methodsById.TryGetValue(p.PaymentMethodId, out var method))
                {
                    var name = method.Name.Value;
                    if (string.Equals(name, "Cash", StringComparison.OrdinalIgnoreCase))
                    {
                        totalCashSales += p.Amount;
                        shiftCashSales += p.Amount;
                    }
                    else if (name.Contains("Card", StringComparison.OrdinalIgnoreCase))
                    {
                        totalCardSales += p.Amount;
                    }
                    else
                    {
                        totalOtherSales += p.Amount;
                    }
                }
                else
                {
                    totalOtherSales += p.Amount;
                }
            }

            if (shift.Status == ShiftStatus.Open)
                openShiftDtos.Add(MapShiftItem(shift, shiftCashIn, shiftCashOut, shiftCashSales, shiftCashCollections));
        }

        decimal totalSales = totalCashSales + totalCardSales + totalOtherSales;

        decimal totalTax = 0m;
        decimal totalDiscounts = 0m;

        if (orderRepository != null)
        {
            foreach (var orderId in distinctOrderIds)
            {
                var order = await orderRepository.GetByIdAsync(new OrderId(orderId), cancellationToken);
                if (order is null) continue;

                if (!string.IsNullOrEmpty(order.ReceiptSnapshotJson))
                {
                    try
                    {
                        var snapshot = JsonSerializer.Deserialize<ReceiptSnapshot>(order.ReceiptSnapshotJson);
                        if (snapshot != null)
                        {
                            totalTax += snapshot.TaxTotal;
                            totalDiscounts += snapshot.DiscountTotal;
                            continue;
                        }
                    }
                    catch
                    {
                        // Fallback to order lines
                    }
                }

                if (orderLineRepository != null)
                {
                    var lines = await orderLineRepository.GetByOrderIdAsync(order.Id, cancellationToken);
                    totalTax += lines.Sum(l => l.TaxAmount ?? 0m);
                    totalDiscounts += lines.Sum(l => l.AllocatedDiscount);
                }
            }
        }

        decimal totalRefunds = 0m;
        decimal cashRefunds = 0m;
        decimal customerAccountCreditRefunds = 0m;
        decimal otherRefunds = 0m;
        if (refundRepository != null)
        {
            var dayRefunds = await refundRepository.GetByDateRangeAsync(startUtc, endUtc, cancellationToken);
            var branchRefundsById = dayRefunds
                .Where(r => r.BranchId == branchId)
                .ToDictionary(r => r.Id);

            foreach (var sRefunds in shiftRefundsByShiftId.Values)
            {
                foreach (var sr in sRefunds)
                {
                    branchRefundsById.TryAdd(sr.Id, sr);
                }
            }

            var branchRefunds = branchRefundsById.Values.ToList();
            totalRefunds = branchRefunds.Sum(r => r.GrandTotalRefunded);
            cashRefunds = branchRefunds
                .Where(r => r.SettlementMethod == RefundSettlementMethod.CashPayout)
                .Sum(r => r.GrandTotalRefunded);
            customerAccountCreditRefunds = branchRefunds
                .Where(r => r.SettlementMethod == RefundSettlementMethod.CustomerAccountCredit)
                .Sum(r => r.GrandTotalRefunded);
            otherRefunds = branchRefunds
                .Where(r => r.SettlementMethod != RefundSettlementMethod.CashPayout &&
                            r.SettlementMethod != RefundSettlementMethod.CustomerAccountCredit)
                .Sum(r => r.GrandTotalRefunded);
        }

        bool isAlreadyClosed = existingClose != null;
        bool canClose = !isAlreadyClosed && openShiftsList.Count == 0;

        string? blockingReason = null;
        if (isAlreadyClosed)
        {
            blockingReason = $"Business day {request.BusinessDate:yyyy-MM-dd} for this location has already been closed.";
        }
        else if (openShiftsList.Count > 0)
        {
            blockingReason = $"{openShiftsList.Count} shift(s) are still open. All cashier shifts must be closed before closing the business day.";
        }

        return new BusinessDaySummaryDto(
            request.BranchId,
            request.BusinessDate,
            isAlreadyClosed,
            existingCloseDto,
            openShiftDtos,
            closedShiftDtos,
            branchShifts.Count,
            distinctOrderIds.Count,
            MoneyRoundingPolicy.RoundMoney(totalSales),
            MoneyRoundingPolicy.RoundMoney(totalCashSales),
            MoneyRoundingPolicy.RoundMoney(totalCardSales),
            MoneyRoundingPolicy.RoundMoney(totalOtherSales),
            MoneyRoundingPolicy.RoundMoney(totalRefunds),
            MoneyRoundingPolicy.RoundMoney(totalDiscounts),
            MoneyRoundingPolicy.RoundMoney(totalTax),
            MoneyRoundingPolicy.RoundMoney(totalCashIn),
            MoneyRoundingPolicy.RoundMoney(totalCashOut),
            MoneyRoundingPolicy.RoundMoney(totalVariance),
            canClose,
            blockingReason,
            MoneyRoundingPolicy.RoundMoney(cashRefunds),
            MoneyRoundingPolicy.RoundMoney(customerAccountCreditRefunds),
            MoneyRoundingPolicy.RoundMoney(otherRefunds),
            existingClose is not null ? existingClose.CustomerCollections
                : ledgerRepository is not null ? MoneyRoundingPolicy.RoundMoney(customerCollections) : null);
    }
}
