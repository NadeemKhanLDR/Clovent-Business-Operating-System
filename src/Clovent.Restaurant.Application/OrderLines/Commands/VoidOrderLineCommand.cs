using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.KitchenTickets;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using MediatR;

namespace Clovent.Restaurant.Application.OrderLines.Commands;

/// <summary>Voids an order line - excludes it from totals and future kitchen tickets without removing it from the order.</summary>
public sealed record VoidOrderLineCommand(Guid OrderLineId, string Reason, string? ApprovedBy = null) : IRequest<OrderLineDto>;

/// <summary>Handles <see cref="VoidOrderLineCommand"/>.</summary>
public sealed class VoidOrderLineCommandHandler(
    IOrderLineRepository repository,
    IOrderRepository orderRepository,
    IKitchenTicketRepository kitchenTicketRepository,
    Clovent.Restaurant.Payments.IPaymentRepository payments,
    Clovent.Restaurant.ActivityLogs.IActivityLogEntryRepository audit,
    Clovent.Restaurant.Discounts.IDiscountRepository discounts,
    ILineChangeOperator? currentOperator = null) : IRequestHandler<VoidOrderLineCommand, OrderLineDto>
{
    /// <inheritdoc/>
    public async Task<OrderLineDto> Handle(VoidOrderLineCommand request, CancellationToken cancellationToken)
    {
        var line = await repository.GetByIdAsync(new OrderLineId(request.OrderLineId), cancellationToken)
            ?? throw new NotFoundException(nameof(OrderLine), request.OrderLineId);

        var guard = new LineChangeGuard(payments, audit, discounts, repository, currentOperator);
        var employee = await guard.AuthorizeAsync(line, cancellationToken);
        {
            var order = await orderRepository.GetByIdAsync(line.OrderId, cancellationToken);
            if (order is null || !order.OrderLineIds.Contains(line.Id))
                throw new InvalidOperationException("The item no longer belongs to this order.");
            if (order.Status != OrderStatus.Open)
                throw RestaurantDomainException.OrderNotOpen(order.Id, order.Status);
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(request.Reason);
        if (line.IsVoided)
            throw new InvalidOperationException("This item was already voided.");
        await guard.RecordAsync(line, employee, "Void Line", $"Reason {request.Reason.Trim()} | Manager {request.ApprovedBy}", cancellationToken);
        line.Void();

        {
            var tickets = await kitchenTicketRepository.GetByOrderIdAsync(line.OrderId, cancellationToken);
            var activeLineIds = (await repository.GetByOrderIdAsync(line.OrderId, cancellationToken))
                .Where(l => !l.IsVoided && l.Id != line.Id)
                .Select(l => l.Id)
                .ToHashSet();

            foreach (var ticket in tickets.Where(t =>
                         t.Status is not (KitchenTicketStatus.Served or KitchenTicketStatus.Cancelled) &&
                         t.OrderLineIds.Contains(line.Id) &&
                         !t.OrderLineIds.Any(activeLineIds.Contains)))
            {
                ticket.Cancel();
            }
        }

        return OrderLineDto.FromDomain(line);
    }
}
