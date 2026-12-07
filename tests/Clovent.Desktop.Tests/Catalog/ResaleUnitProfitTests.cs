using Clovent.Catalog.Application.Prices.Dtos;
using Clovent.Catalog.Application.Variants;
using Clovent.Desktop.Catalog.Prices;
using Xunit;

namespace Clovent.Desktop.Tests.Catalog;

public sealed class ResaleUnitProfitTests
{
    [Fact]
    public void MatchesCurrentCostAndSellingPricesInTheSameCurrency()
    {
        var pk = Guid.NewGuid();
        var other = Guid.NewGuid();
        var asOf = new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
        ProductPriceDto Price(string type, decimal amount, Guid currency, int days = 0, string status = "Active") =>
            new(Guid.NewGuid(), Guid.Empty, type, amount, currency, asOf.AddDays(days), status, asOf);
        var prices = new[]
        {
            Price("Cost", 160m, pk), Price("Selling", 180m, pk), Price("Selling", 999m, pk, 1),
            Price("Cost", 70m, other), Price("Selling", 80m, other, status: "Inactive")
        };

        Assert.Equal(20m, Assert.Single(ResaleUnitProfit.GetMargins("PurchasedResale", prices, asOf)).Profit);
        Assert.Empty(ResaleUnitProfit.GetMargins("Prepared", prices, asOf));
        Assert.Empty(ResaleUnitProfit.GetMargins("Service", prices, asOf));
    }

    [Theory]
    [InlineData("Active", "Active", true, true)]
    [InlineData("Active", "Active", false, false)]
    [InlineData("Inactive", "Active", true, false)]
    [InlineData("Active", "Inactive", true, false)]
    [InlineData("Active", null, true, false)]
    public void AvailabilityRequiresActiveProductAndVariant(string variant, string? product, bool sellable, bool expected)
    {
        Assert.Equal(expected, ProductSaleAvailability.CanSell(variant, product, sellable));
    }
}
