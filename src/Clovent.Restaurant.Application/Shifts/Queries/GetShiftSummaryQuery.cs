using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Restaurant.Application.Shifts.Dtos;
using Clovent.Restaurant.Application.Shifts.Services;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Shifts;
using MediatR;

namespace Clovent.Restaurant.Application.Shifts.Queries;

/// <summary>Query to generate the current financial summary for a shift session.</summary>
public sealed record GetShiftSummaryQuery(Guid ShiftId) : IRequest<ShiftSummaryDto>;

/// <summary>Handles <see cref="GetShiftSummaryQuery"/>.</summary>
public sealed class GetShiftSummaryQueryHandler(
    IShiftRepository shiftRepository,
    IPaymentRepository paymentRepository,
    IPaymentMethodRepository paymentMethodRepository,
    Clovent.Restaurant.Customers.ICustomerLedgerEntryRepository? ledgerRepository = null,
    Clovent.Restaurant.Refunds.IRefundRepository? refundRepository = null) : IRequestHandler<GetShiftSummaryQuery, ShiftSummaryDto>
{
    /// <inheritdoc/>
    public async Task<ShiftSummaryDto> Handle(GetShiftSummaryQuery request, CancellationToken cancellationToken)
    {
        var shiftId = new ShiftId(request.ShiftId);
        var shift = await shiftRepository.ReadSummaryAsync(shiftId, cancellationToken)
            ?? throw new NotFoundException(nameof(Shift), request.ShiftId);

        var payments = await paymentRepository.GetByShiftIdAsync(shiftId, cancellationToken);
        var validPayments = payments.Where(p => !p.IsVoided).ToList();

        var allPaymentMethods = await paymentMethodRepository.GetAllAsync(cancellationToken);
        var paymentMethodsById = allPaymentMethods.ToDictionary(m => m.Id);

        var events = new List<DrawerLine>();
        void Add(DateTimeOffset time, string type, string reference, string description, decimal delta) =>
            events.Add(new(time.ToUniversalTime(), type, reference, shift.CashierName, description,
                Math.Max(delta, 0m), Math.Max(-delta, 0m), 0m));

        decimal cashSales = 0m;
        decimal cardSales = 0m;
        decimal otherSales = 0m;
        decimal credit = 0m, online = 0m;

        foreach (var p in validPayments)
        {
            if (paymentMethodsById.TryGetValue(p.PaymentMethodId, out var method))
            {
                var name = method.Name.Value.Trim();
                switch (name.ToUpperInvariant())
                {
                    case "ON ACCOUNT": case "CUSTOMER ACCOUNT": case "CUSTOMER CREDIT": case "CREDIT":
                        credit += p.Amount;
                        break;
                    case "ONLINE": case "ONLINE PAYMENT": case "MOBILE WALLET": case "BANK TRANSFER":
                        online += p.Amount;
                        break;
                }
                if (string.Equals(name, "Cash", StringComparison.OrdinalIgnoreCase))
                {
                    cashSales += p.Amount;
                    Add(p.CreatedAtUtc, "Cash sale", p.Id.Value.ToString(), $"Order {p.OrderId.Value}", p.Amount);
                }
                else if (string.Equals(name, "Card", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(name, "Credit Card", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(name, "Debit Card", StringComparison.OrdinalIgnoreCase))
                {
                    cardSales += p.Amount;
                }
                else
                {
                    otherSales += p.Amount;
                }
            }
            else
            {
                otherSales += p.Amount;
            }
        }

        decimal cashIn = shift.CashMovements.Where(m => m.Type == CashMovementType.CashIn).Sum(m => m.Amount);
        decimal cashOut = ShiftCashReconciliation.Withdrawals(shift);

        foreach (var m in shift.CashMovements.Where(m => m.Type != CashMovementType.ClosingHandover))
            Add(m.TimestampUtc, m.Type.ToString(), m.Id.Value.ToString(), $"{m.Reason} {m.Notes}".Trim(),
                m.Type == CashMovementType.CashIn ? m.Amount : -m.Amount);

        decimal cashCustomerPayments = 0m;
        if (ledgerRepository is not null)
        {
            var shiftLedgerEntries = await ledgerRepository.GetByShiftIdAsync(shiftId, cancellationToken);
            foreach (var entry in shiftLedgerEntries.Where(e => e.Credit > 0 &&
                         string.Equals(e.PaymentMethod, "Cash", StringComparison.OrdinalIgnoreCase)))
                Add(entry.Date, "Collection", entry.Reference, entry.Description, entry.Credit);
            cashCustomerPayments = shiftLedgerEntries
                .Where(e => e.Credit > 0 && string.Equals(e.PaymentMethod, "Cash", StringComparison.OrdinalIgnoreCase))
                .Sum(e => e.Credit);
        }

        decimal cashRefunds = 0m;
        decimal customerAccountCreditRefunds = 0m;
        decimal otherRefunds = 0m;
        if (refundRepository is not null)
        {
            var shiftRefunds = await refundRepository.GetByShiftIdAsync(shiftId, cancellationToken);
            foreach (var refund in shiftRefunds.Where(r =>
                         r.SettlementMethod == Clovent.Restaurant.Refunds.RefundSettlementMethod.CashPayout))
                Add(refund.RefundedAtUtc, "Refund", refund.RefundNumber.Value, refund.Reason, -refund.GrandTotalRefunded);
            cashRefunds = shiftRefunds
                .Where(r => r.SettlementMethod == Clovent.Restaurant.Refunds.RefundSettlementMethod.CashPayout)
                .Sum(r => r.GrandTotalRefunded);
            customerAccountCreditRefunds = shiftRefunds
                .Where(r => r.SettlementMethod == Clovent.Restaurant.Refunds.RefundSettlementMethod.CustomerAccountCredit)
                .Sum(r => r.GrandTotalRefunded);
            otherRefunds = shiftRefunds
                .Where(r => r.SettlementMethod != Clovent.Restaurant.Refunds.RefundSettlementMethod.CashPayout &&
                            r.SettlementMethod != Clovent.Restaurant.Refunds.RefundSettlementMethod.CustomerAccountCredit)
                .Sum(r => r.GrandTotalRefunded);
        }

        decimal calculatedExpectedCash = ShiftCashReconciliation.CalculateExpectedCash(
            shift.StartingCash, cashIn, cashSales, cashCustomerPayments, cashRefunds, cashOut);
        decimal expectedCash = shift.Status == ShiftStatus.Closed ? shift.ExpectedCash : calculatedExpectedCash;

        decimal countedCash = shift.Status == ShiftStatus.Closed ? shift.CountedCash : 0m;
        decimal variance = shift.Status == ShiftStatus.Closed ? shift.CashVariance : (countedCash - expectedCash);

        var movementDtos = shift.CashMovements.Select(CashMovementDto.FromDomain).ToList();

        var balance = shift.StartingCash;
        var lines = new List<DrawerLine>
        {
            new(shift.OpenedAtUtc.ToUniversalTime(), "Opening", $"#{shift.ShiftNumber}", shift.CashierName,
                "Effective opening", 0, 0, balance)
        };
        foreach (var line in events.OrderBy(x => x.Time).ThenBy(x => x.Reference, StringComparer.Ordinal))
        {
            balance += line.CashIn - line.CashOut;
            lines.Add(line with { Balance = balance });
        }
        if (shift.ClosedAtUtc is { } end)
            lines.Add(new(end.ToUniversalTime(), "Closing", $"#{shift.ShiftNumber}", shift.CashierName,
                $"Pre-handover. Saved expected {expectedCash:N2}, counted {countedCash:N2}", 0, 0, balance));

        return new ShiftSummaryDto(
            ShiftDto.FromDomain(shift) with { ExpectedCash = expectedCash },
            shift.StartingCash,
            cashSales,
            cardSales,
            otherSales,
            cashSales + cardSales + otherSales,
            cashIn,
            cashOut,
            expectedCash,
            countedCash,
            variance,
            validPayments.Select(p => p.OrderId).Distinct().Count(),
            movementDtos,
            cashCustomerPayments,
            cashRefunds,
            customerAccountCreditRefunds,
            otherRefunds, credit, online) { DrawerLines = lines };
    }
}
