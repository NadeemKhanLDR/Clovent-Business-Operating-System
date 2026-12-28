using Clovent.Restaurant.Application.ServiceCharges.Dtos;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.ServiceCharges;
using MediatR;

namespace Clovent.Restaurant.Application.ServiceCharges.Commands;

/// <summary>Removes a service charge from an order. The charge record itself is kept for history, just detached from the order's tracked list.</summary>
public sealed record RemoveServiceChargeFromOrderCommand(Guid OrderId, Guid ServiceChargeId) : IRequest<ServiceChargeDto>;

/// <summary>Handles <see cref="RemoveServiceChargeFromOrderCommand"/>.</summary>
public sealed class RemoveServiceChargeFromOrderCommandHandler(
    IOrderRepository orderRepository,
    IServiceChargeRepository serviceChargeRepository,
    IPaymentRepository? paymentRepository = null)
    : IRequestHandler<RemoveServiceChargeFromOrderCommand, ServiceChargeDto>
{
    /// <inheritdoc/>
    public async Task<ServiceChargeDto> Handle(RemoveServiceChargeFromOrderCommand request, CancellationToken cancellationToken)
    {
        var orderId = new OrderId(request.OrderId);
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);

        var serviceChargeId = new ServiceChargeId(request.ServiceChargeId);
        var charge = await serviceChargeRepository.GetByIdAsync(serviceChargeId, cancellationToken)
            ?? throw new NotFoundException(nameof(ServiceCharge), request.ServiceChargeId);

        if (paymentRepository is not null &&
            (await paymentRepository.GetByOrderIdAsync(orderId, cancellationToken)).Any(p => !p.IsVoided))
        {
            throw new InvalidOperationException("This order has a payment. Use the payment correction workflow.");
        }

        order.RemoveServiceCharge(serviceChargeId);

        return ServiceChargeDto.FromDomain(charge);
    }
}
