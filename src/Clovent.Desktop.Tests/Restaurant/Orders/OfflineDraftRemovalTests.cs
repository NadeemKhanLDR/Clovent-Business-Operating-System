using Clovent.Desktop.Restaurant.Orders;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Orders;

public sealed class OfflineDraftRemovalTests
{
    [Fact]
    public void RemoveOfflineDraftLine_RemovesOnlyTheLocalLineAndToleratesRetry()
    {
        var draft = OrderLineDto.FromDomain(Clovent.Restaurant.OrderLines.OrderLine.Create(
            Clovent.Restaurant.Orders.OrderId.New(), Clovent.Catalog.Variants.ProductVariantId.New(), 1m, 10m, 0m, false));
        var retained = draft with { OrderLineId = Guid.NewGuid() };
        var cart = new List<OrderLineDto> { draft, retained };

        Assert.True(RestaurantPosForm.RemoveOfflineDraftLine(cart, draft.OrderLineId));
        Assert.False(RestaurantPosForm.RemoveOfflineDraftLine(cart, draft.OrderLineId));
        Assert.Same(retained, Assert.Single(cart));
        Assert.False(draft.IsVoided);
    }
}
