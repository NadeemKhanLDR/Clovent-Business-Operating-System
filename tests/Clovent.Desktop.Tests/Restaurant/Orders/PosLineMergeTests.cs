using Clovent.Desktop.Restaurant.Orders;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Orders;

public class PosLineMergeTests
{
    [Theory]
    [InlineData(1.25)]
    [InlineData(25)]
    public void SharedDealPortionDoesNotIncreaseAnOverride(decimal regular)
    {
        var sku = Guid.NewGuid();
        var item = new OrderLineDto(Guid.NewGuid(), Guid.NewGuid(), sku, 4, 50, regular,
            true, "Quick Order Template Price", null, null, 0, false, null, false, 200, DateTimeOffset.UtcNow);
        Assert.False(PosLineMerge.CanIncrease(item, sku, 50));
        var normal = item with { IsPriceOverridden = false, UnitPrice = regular };
        Assert.True(PosLineMerge.CanIncrease(normal, sku, regular));
        Assert.False(PosLineMerge.CanIncrease(normal, sku, 50));
        Assert.False(PosLineMerge.CanIncrease(normal with { IsVoided = true }, sku, regular));
        Assert.False(PosLineMerge.CanIncrease(normal with { Notes = "extra" }, sku, regular));
    }
}
