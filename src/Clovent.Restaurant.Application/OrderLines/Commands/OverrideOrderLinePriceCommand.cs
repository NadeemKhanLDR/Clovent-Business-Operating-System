using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Payments;
using MediatR;

namespace Clovent.Restaurant.Application.OrderLines.Commands;

/// <summary>
/// Overrides an order line's unit price - "Half Chicken Karahi, make it 300
/// this time" - away from the price snapshotted from the catalog when the
/// line was added. <paramref name="PerformedBy"/> is a display name/username
/// supplied by the caller (the Desktop layer's <c>ICurrentSession</c>), not
/// resolved here - the Restaurant domain has no notion of "current user".
/// </summary>
public sealed record OverrideOrderLinePriceCommand(Guid OrderLineId, decimal NewUnitPrice, string Reason, string PerformedBy) : IRequest<OrderLineDto>;

/// <summary>Handles <see cref="OverrideOrderLinePriceCommand"/>.</summary>
public sealed class OverrideOrderLinePriceCommandHandler(
    IOrderLineRepository repository,
    IOrderRepository? orderRepository = null,
    IPaymentRepository? paymentRepository = null,
    IActivityLogEntryRepository? auditRepository = null) : IRequestHandler<OverrideOrderLinePriceCommand, OrderLineDto>
{
    /// <inheritdoc/>
    public async Task<OrderLineDto> Handle(OverrideOrderLinePriceCommand request, CancellationToken cancellationToken)
    {
        var line = await repository.GetByIdAsync(new OrderLineId(request.OrderLineId), cancellationToken)
            ?? throw new NotFoundException(nameof(OrderLine), request.OrderLineId);

        if (line.IsVoided)
            throw new InvalidOperationException("Cannot override the price of a voided order line.");

        if (orderRepository is not null)
        {
            var order = await orderRepository.GetByIdAsync(line.OrderId, cancellationToken);
            if (order is null || !order.OrderLineIds.Contains(line.Id))
                throw new InvalidOperationException("The item no longer belongs to this order.");
            if (order.Status != OrderStatus.Open)
                throw RestaurantDomainException.OrderNotOpen(order.Id, order.Status);
        }

        if (paymentRepository is not null &&
            (await paymentRepository.GetByOrderIdAsync(line.OrderId, cancellationToken)).Any(p => !p.IsVoided))
        {
            throw new InvalidOperationException("This order has a payment. Use the payment correction workflow.");
        }

        if (request.NewUnitPrice < 0m)
            throw RestaurantDomainException.InvalidPriceOverrideAmount(line.Id);

        ArgumentException.ThrowIfNullOrWhiteSpace(request.Reason);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.PerformedBy);

        var previousPrice = line.UnitPrice;
        var trimmedReason = request.Reason.Trim();
        var trimmedActor = request.PerformedBy.Trim();

        if (auditRepository is not null)
        {
            var details = FormattableString.Invariant(
                $"Order {line.OrderId.Value} | Line {line.Id.Value} | Variant {line.ProductVariantId.Value} | Quantity {line.Quantity} | OldPrice {previousPrice} | NewPrice {request.NewUnitPrice} | Reason {trimmedReason}");
            if (details.Length > 1000)
                throw new ArgumentException("Shorten the remarks to fit the audit record.", nameof(request));

            await auditRepository.AddAsync(
                ActivityLogEntry.Record("Override Price", details, trimmedActor, Environment.MachineName),
                cancellationToken);
        }

        line.OverridePrice(request.NewUnitPrice, trimmedReason, trimmedActor);
        return OrderLineDto.FromDomain(line);
    }
}
