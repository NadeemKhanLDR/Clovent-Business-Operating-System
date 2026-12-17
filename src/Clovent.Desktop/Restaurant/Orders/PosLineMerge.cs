using Clovent.Restaurant.Application.OrderLines.Dtos;

namespace Clovent.Desktop.Restaurant.Orders;

/// <summary>Preserves independently priced lines when adding portions to an order.</summary>
public static class PosLineMerge
{
    /// <summary>Only combine ordinary, unmodified portions at the same price.</summary>
    public static bool CanIncrease(OrderLineDto line, Guid variantId, decimal price) =>
        !line.IsVoided && !line.IsPriceOverridden && line.ProductVariantId == variantId &&
        line.UnitPrice == price && string.IsNullOrEmpty(line.Notes);
}
