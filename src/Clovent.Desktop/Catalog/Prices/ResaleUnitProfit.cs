using Clovent.Catalog.Application.Prices.Dtos;

namespace Clovent.Desktop.Catalog.Prices;

/// <summary>Displays the current catalog spread for purchased items, grouped by currency.</summary>
public static class ResaleUnitProfit
{
    /// <summary>A matched cost and selling price in the same currency.</summary>
    public sealed record Margin(Guid CurrencyId, decimal Cost, decimal Selling)
    {
        /// <summary>Gross profit per unit before other expenses.</summary>
        public decimal Profit => Selling - Cost;
    }

    /// <summary>Pairs the most recently effective active prices for purchased resale items.</summary>
    public static IReadOnlyList<Margin> GetMargins(string itemType, IEnumerable<ProductPriceDto> prices, DateTimeOffset asOf)
    {
        if (itemType != "PurchasedResale")
            return [];

        var margins = new List<Margin>();
        foreach (var pricesInCurrency in prices.Where(p => p.Status == "Active" && p.EffectiveFromUtc <= asOf)
                     .GroupBy(p => p.CurrencyId))
        {
            var newestFirst = pricesInCurrency.OrderByDescending(p => p.EffectiveFromUtc)
                .ThenByDescending(p => p.CreatedAtUtc).ThenBy(p => p.ProductPriceId);
            var cost = newestFirst.FirstOrDefault(p => p.PriceType == "Cost");
            var selling = newestFirst.FirstOrDefault(p => p.PriceType == "Selling");
            if (cost is not null && selling is not null)
                margins.Add(new Margin(pricesInCurrency.Key, cost.Amount, selling.Amount));
        }
        return margins;
    }
}
