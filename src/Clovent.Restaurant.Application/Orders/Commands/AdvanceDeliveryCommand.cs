using Clovent.Restaurant.Orders;
using MediatR;

namespace Clovent.Restaurant.Application.Orders.Commands;

/// <summary>Advance fulfillment without rewriting a paid order's commercial details.</summary>
public sealed record AdvanceDeliveryCommand(Guid OrderId, DeliveryStatus Next, string? Rider = null) : IRequest;

/// <summary>Applies the same delivery steps before or after payment.</summary>
public sealed class AdvanceDeliveryCommandHandler(IOrderRepository orders) : IRequestHandler<AdvanceDeliveryCommand>
{
    /// <inheritdoc/>
    public async Task Handle(AdvanceDeliveryCommand request, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(new OrderId(request.OrderId), cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);
        if (order.OrderType != OrderType.Delivery || order.Status is not (OrderStatus.Open or OrderStatus.Completed))
            throw new InvalidOperationException("Select an open or paid delivery.");
        var valid = request.Next switch
        {
            DeliveryStatus.Preparing => order.DeliveryStatus is DeliveryStatus.Received or DeliveryStatus.None,
            DeliveryStatus.Ready => order.DeliveryStatus == DeliveryStatus.Preparing,
            DeliveryStatus.OutForDelivery => order.DeliveryStatus is DeliveryStatus.Preparing or DeliveryStatus.Ready,
            DeliveryStatus.Delivered => order.DeliveryStatus == DeliveryStatus.OutForDelivery,
            _ => false
        };
        if (!valid) throw new InvalidOperationException("Refresh the list and choose the next delivery step.");
        if (request.Next == DeliveryStatus.OutForDelivery)
        {
            if (string.IsNullOrWhiteSpace(request.Rider)) throw new InvalidOperationException("Enter a rider name.");
            order.AssignRider(request.Rider, order.RiderPhone);
        }
        order.UpdateDeliveryStatus(request.Next);
    }
}
