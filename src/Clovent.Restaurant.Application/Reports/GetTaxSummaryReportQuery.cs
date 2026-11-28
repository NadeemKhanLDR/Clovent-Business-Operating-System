using Microsoft.Extensions.DependencyInjection;
using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.DomainServices;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Refunds;
using MediatR;

namespace Clovent.Restaurant.Application.Reports;

/// <summary>One line item in a statutory tax breakdown report.</summary>
public sealed record TaxAuthorityReportItemDto(
    string Authority,
    string TaxCode,
    decimal RatePercentage,
    string TaxClassification,
    decimal TaxableBase,
    decimal TaxCharged,
    decimal TaxRefunded,
    decimal NetTax);

/// <summary>Aggregated response of the statutory Pakistan Sales Tax Summary report.</summary>
public sealed record TaxSummaryReportDto(
    Guid WarehouseId,
    DateOnly FromDate,
    DateOnly ToDate,
    decimal GrossSalesBeforeDiscounts,
    decimal TotalDiscounts,
    decimal SalesExcludingTax,
    decimal TaxableSalesBase,
    decimal ZeroRatedSales,
    decimal ExemptSales,
    decimal OutOfScopeSales,
    decimal TotalTaxCharged,
    decimal TotalTaxRefunded,
    decimal NetTaxPayable,
    decimal NetSales,
    IReadOnlyList<TaxAuthorityReportItemDto> TaxBreakdown);

/// <summary>Query to produce the Pakistan Sales Tax Summary Report.</summary>
public sealed record GetTaxSummaryReportQuery(
    Guid WarehouseId,
    DateOnly FromDate,
    DateOnly ToDate) : IRequest<TaxSummaryReportDto>;

/// <summary>Handles <see cref="GetTaxSummaryReportQuery"/>.</summary>
public sealed class GetTaxSummaryReportQueryHandler(
    IOrderRepository orderRepository,
    IOrderLineRepository orderLineRepository,
    IRefundRepository refundRepository, IServiceProvider? companyServices = null) : IRequestHandler<GetTaxSummaryReportQuery, TaxSummaryReportDto>
{
    /// <inheritdoc/>
    public async Task<TaxSummaryReportDto> Handle(GetTaxSummaryReportQuery request, CancellationToken cancellationToken)
    {
        if (companyServices is not null) await companyServices.GetRequiredService<Clovent.Restaurant.Application.Security.IFinancialCompanyScope>().AuthorizeWarehouseAsync(request.WarehouseId, cancellationToken);
        var warehouseId = new WarehouseId(request.WarehouseId);
        var fromUtc = new DateTimeOffset(request.FromDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var toUtc = new DateTimeOffset(request.ToDate.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);
        var windowOrders = await orderRepository.GetByWarehouseAndDateWindowReadOnlyAsync(warehouseId, fromUtc, toUtc, cancellationToken);

        bool MatchesDate(DateTimeOffset utc)
        {
            var d = DateOnly.FromDateTime(utc.UtcDateTime);
            return d >= request.FromDate && d <= request.ToDate;
        }

        var completedOrders = windowOrders
            .Where(o => o.WarehouseId == warehouseId && o.Status == OrderStatus.Completed && MatchesDate(CompletedSaleDate.For(o)))
            .ToList();

        var linesByOrderId = (await orderLineRepository.GetByOrderIdsReadOnlyAsync(completedOrders.Select(o => o.Id), cancellationToken))
            .GroupBy(l => l.OrderId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<OrderLine>)g.ToList());

        decimal grossSales = 0m;
        decimal totalDiscounts = 0m;
        decimal taxableBase = 0m;
        decimal zeroRatedSales = 0m;
        decimal exemptSales = 0m;
        decimal outOfScopeSales = 0m;
        decimal totalTaxCharged = 0m;

        var taxMap = new Dictionary<(string Authority, string Code, decimal Rate, string Classification), (decimal Base, decimal Charged, decimal Refunded)>();

        foreach (var order in completedOrders)
        {
            var lines = linesByOrderId.GetValueOrDefault(order.Id) ?? [];
            foreach (var line in lines.Where(l => !l.IsVoided))
            {
                var gross = line.LineTotal;
                var disc = line.AllocatedDiscount;
                var net = gross - disc;

                grossSales += gross;
                totalDiscounts += disc;

                var lineBase = line.TaxableBase ?? net;
                var lineTax = line.TaxAmount ?? 0m;
                totalTaxCharged += lineTax;

                var key = (line.TaxAuthority ?? "PRA", line.TaxCode ?? $"PK-TAX-{line.TaxRatePercentage:0.##}", line.TaxRatePercentage, line.TaxClassification ?? "Taxable");
                var current = taxMap.GetValueOrDefault(key);
                taxMap[key] = (current.Base + lineBase, current.Charged + lineTax, current.Refunded);

                if (string.Equals(line.TaxClassification, "ZeroRated", StringComparison.OrdinalIgnoreCase))
                {
                    zeroRatedSales += lineBase;
                }
                else if (string.Equals(line.TaxClassification, "Exempt", StringComparison.OrdinalIgnoreCase))
                {
                    exemptSales += lineBase;
                }
                else if (string.Equals(line.TaxClassification, "OutOfScope", StringComparison.OrdinalIgnoreCase))
                {
                    outOfScopeSales += lineBase;
                }
                else
                {
                    taxableBase += lineBase;
                }
            }
        }

        // Aggregate Refunds posted in this date range
        var refundsInRange = await refundRepository.GetByWarehouseAndDateRangeReadOnlyAsync(warehouseId, fromUtc, toUtc, cancellationToken);

        var origLinesByOrderId = (await orderLineRepository.GetByOrderIdsReadOnlyAsync(refundsInRange.Select(r => r.OrderId), cancellationToken))
            .GroupBy(l => l.OrderId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<OrderLine>)g.ToList());

        decimal totalTaxRefunded = 0m;

        foreach (var r in refundsInRange)
        {
            totalTaxRefunded += r.TaxReversedTotal;
            var origLines = origLinesByOrderId.GetValueOrDefault(r.OrderId) ?? [];
            foreach (var rl in r.Lines)
            {
                var origLine = origLines.FirstOrDefault(l => l.Id == rl.OrderLineId);
                string authority = !string.IsNullOrWhiteSpace(origLine?.TaxAuthority)
                    ? origLine.TaxAuthority
                    : ResolveAuthority(taxMap, rl.TaxCode, rl.TaxRatePercentage, rl.TaxClassification);
                var key = (Authority: authority, Code: rl.TaxCode, Rate: rl.TaxRatePercentage, Classification: rl.TaxClassification);
                var current = taxMap.TryGetValue(key, out var existing) ? existing : (Base: 0m, Charged: 0m, Refunded: 0m);
                taxMap[key] = (current.Base, current.Charged, current.Refunded + rl.TaxReversed);
            }
        }

        var breakdown = taxMap.Select(kv => new TaxAuthorityReportItemDto(
            kv.Key.Authority,
            kv.Key.Code,
            kv.Key.Rate,
            kv.Key.Classification,
            MoneyRoundingPolicy.RoundMoney(kv.Value.Base),
            MoneyRoundingPolicy.RoundMoney(kv.Value.Charged),
            MoneyRoundingPolicy.RoundMoney(kv.Value.Refunded),
            MoneyRoundingPolicy.RoundMoney(kv.Value.Charged - kv.Value.Refunded)))
            .OrderBy(b => b.TaxCode)
            .ToList();

        decimal refundedSalesExclTax = refundsInRange.Sum(r =>
            r.Lines.Count > 0
                ? r.Lines.Sum(rl => rl.GrossAmount - rl.DiscountReversed - (rl.TaxIsInclusive ? rl.TaxReversed : 0m))
                : (r.SubtotalRefunded - r.DiscountReversedTotal));

        decimal salesExcludingTax = MoneyRoundingPolicy.RoundMoney(taxableBase + zeroRatedSales + exemptSales + outOfScopeSales);
        decimal netTaxPayable = MoneyRoundingPolicy.RoundMoney(totalTaxCharged - totalTaxRefunded);
        decimal netSales = MoneyRoundingPolicy.RoundMoney(salesExcludingTax - refundedSalesExclTax);

        return new TaxSummaryReportDto(
            request.WarehouseId,
            request.FromDate,
            request.ToDate,
            MoneyRoundingPolicy.RoundMoney(grossSales),
            MoneyRoundingPolicy.RoundMoney(totalDiscounts),
            salesExcludingTax,
            MoneyRoundingPolicy.RoundMoney(taxableBase),
            MoneyRoundingPolicy.RoundMoney(zeroRatedSales),
            MoneyRoundingPolicy.RoundMoney(exemptSales),
            MoneyRoundingPolicy.RoundMoney(outOfScopeSales),
            MoneyRoundingPolicy.RoundMoney(totalTaxCharged),
            MoneyRoundingPolicy.RoundMoney(totalTaxRefunded),
            netTaxPayable,
            netSales,
            breakdown);
    }

    private static string ResolveAuthority(
        Dictionary<(string Authority, string Code, decimal Rate, string Classification), (decimal Base, decimal Charged, decimal Refunded)> taxMap,
        string taxCode,
        decimal rate,
        string classification)
    {
        var existingMatch = taxMap.Keys.FirstOrDefault(k =>
            string.Equals(k.Code, taxCode, StringComparison.OrdinalIgnoreCase) &&
            k.Rate == rate &&
            string.Equals(k.Classification, classification, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(existingMatch.Authority))
        {
            return existingMatch.Authority;
        }

        if (!string.IsNullOrWhiteSpace(taxCode))
        {
            foreach (var known in new[] { "SRB", "KPRA", "BRA", "ICTRA", "FBR", "PRA" })
            {
                if (taxCode.Contains(known, StringComparison.OrdinalIgnoreCase))
                {
                    return known;
                }
            }
        }

        return "PRA";
    }
}
