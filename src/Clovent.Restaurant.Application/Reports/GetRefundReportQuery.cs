using Microsoft.Extensions.DependencyInjection;
using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Application.Refunds.Dtos;
using Clovent.Restaurant.DomainServices;
using Clovent.Restaurant.Refunds;
using MediatR;

namespace Clovent.Restaurant.Application.Reports;

/// <summary>Summary totals and breakdown of refunds in a reporting period.</summary>
public sealed record RefundReportDto(
    Guid WarehouseId,
    DateOnly FromDate,
    DateOnly ToDate,
    int TotalRefundsCount,
    decimal TotalGrossRefunded,
    decimal TotalDiscountReversed,
    decimal TotalTaxReversed,
    decimal TotalNetRefunded,
    decimal CashPayoutsTotal,
    decimal CardRefundsTotal,
    decimal CustomerCreditTotal,
    decimal MerchandiseCreditTotal,
    IReadOnlyList<RefundDto> Refunds);

/// <summary>Query to produce the comprehensive Refund Report.</summary>
public sealed record GetRefundReportQuery(
    Guid WarehouseId,
    DateOnly FromDate,
    DateOnly ToDate) : IRequest<RefundReportDto>;

/// <summary>Handles <see cref="GetRefundReportQuery"/>.</summary>
public sealed class GetRefundReportQueryHandler(IRefundRepository refundRepository, IServiceProvider? companyServices = null)
    : IRequestHandler<GetRefundReportQuery, RefundReportDto>
{
    /// <inheritdoc/>
    public async Task<RefundReportDto> Handle(GetRefundReportQuery request, CancellationToken cancellationToken)
    {
        if (companyServices is not null) await companyServices.GetRequiredService<Clovent.Restaurant.Application.Security.IFinancialCompanyScope>().AuthorizeWarehouseAsync(request.WarehouseId, cancellationToken);
        var warehouseId = new WarehouseId(request.WarehouseId);
        var fromUtc = new DateTimeOffset(request.FromDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var toUtc = new DateTimeOffset(request.ToDate.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);
        var inRange = (await refundRepository.GetByWarehouseAndDateRangeReadOnlyAsync(warehouseId, fromUtc, toUtc, cancellationToken))
            .OrderByDescending(r => r.RefundedAtUtc)
            .ToList();

        decimal grossTotal = inRange.Sum(r => r.SubtotalRefunded);
        decimal discTotal = inRange.Sum(r => r.DiscountReversedTotal);
        decimal taxTotal = inRange.Sum(r => r.TaxReversedTotal);
        decimal netTotal = inRange.Sum(r => r.GrandTotalRefunded);

        decimal cashTotal = inRange
            .Where(r => r.SettlementMethod == RefundSettlementMethod.CashPayout)
            .Sum(r => r.GrandTotalRefunded);

        decimal cardTotal = inRange
            .Where(r => r.SettlementMethod == RefundSettlementMethod.ExternalCardRefund)
            .Sum(r => r.GrandTotalRefunded);

        decimal creditTotal = inRange
            .Where(r => r.SettlementMethod == RefundSettlementMethod.CustomerAccountCredit)
            .Sum(r => r.GrandTotalRefunded);

        decimal merchTotal = inRange
            .Where(r => r.SettlementMethod == RefundSettlementMethod.MerchandiseCredit)
            .Sum(r => r.GrandTotalRefunded);

        return new RefundReportDto(
            request.WarehouseId,
            request.FromDate,
            request.ToDate,
            inRange.Count,
            MoneyRoundingPolicy.RoundMoney(grossTotal),
            MoneyRoundingPolicy.RoundMoney(discTotal),
            MoneyRoundingPolicy.RoundMoney(taxTotal),
            MoneyRoundingPolicy.RoundMoney(netTotal),
            MoneyRoundingPolicy.RoundMoney(cashTotal),
            MoneyRoundingPolicy.RoundMoney(cardTotal),
            MoneyRoundingPolicy.RoundMoney(creditTotal),
            MoneyRoundingPolicy.RoundMoney(merchTotal),
            inRange.Select(RefundDto.FromDomain).ToList());
    }
}
