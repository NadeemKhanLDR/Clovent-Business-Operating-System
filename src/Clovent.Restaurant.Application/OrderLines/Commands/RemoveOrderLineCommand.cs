using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.KitchenTickets;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using MediatR;

namespace Clovent.Restaurant.Application.OrderLines.Commands;

/// <summary>
/// Removes a mistakenly-added line from an order: detaches it from the
/// order's tracked line list (<see cref="Order.RemoveOrderLine"/>) and
/// voids it (<see cref="OrderLine.Void"/>) so it is excluded
/// from totals - the line record itself is kept, never deleted, for audit
/// history.
/// </summary>
public sealed record RemoveOrderLineCommand(Guid OrderId, Guid OrderLineId) : IRequest<OrderLineDto>;

/// <summary>Handles <see cref="RemoveOrderLineCommand"/>.</summary>
public sealed class RemoveOrderLineCommandHandler(
    IOrderRepository orderRepository,
    IOrderLineRepository orderLineRepository,
    IKitchenTicketRepository kitchenTicketRepository,
    Clovent.Restaurant.Payments.IPaymentRepository payments,
    Clovent.Restaurant.ActivityLogs.IActivityLogEntryRepository audit,
    Clovent.Restaurant.Discounts.IDiscountRepository discounts,
    ILineChangeOperator? currentOperator = null)
    : IRequestHandler<RemoveOrderLineCommand, OrderLineDto>
{
    /// <inheritdoc/>
    public async Task<OrderLineDto> Handle(RemoveOrderLineCommand request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(new OrderId(request.OrderId), cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);

        var lineId = new OrderLineId(request.OrderLineId);
        var line = await orderLineRepository.GetByIdAsync(lineId, cancellationToken)
            ?? throw new NotFoundException(nameof(OrderLine), request.OrderLineId);

        var guard = new LineChangeGuard(payments, audit, discounts, orderLineRepository, currentOperator);
        var employee = await guard.AuthorizeAsync(line, cancellationToken);
        if (line.OrderId != order.Id || line.IsVoided)
            throw new InvalidOperationException("Select an active item on this order.");
        if ((await kitchenTicketRepository.GetByOrderIdAsync(order.Id, cancellationToken))
                .Any(ticket => ticket.OrderLineIds.Contains(lineId)))
            throw new InvalidOperationException("This item has a kitchen ticket. Use Void Line.");

        if (order.Status != OrderStatus.Open)
            throw RestaurantDomainException.OrderNotOpen(order.Id, order.Status);
        if (!order.OrderLineIds.Contains(lineId))
            throw new InvalidOperationException("This item is no longer on the order.");
        await guard.RecordAsync(line, employee, "Remove Line", "Unsent item removed", cancellationToken);
        order.RemoveOrderLine(lineId);
        line.Void();

        return OrderLineDto.FromDomain(line);
    }
}
