using System.Security.Cryptography;
using System.Text.Json;
using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Execution;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.Discounts.Dtos;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.Application.Orders;
using Clovent.Restaurant.Application.Payments.Dtos;
using Clovent.Restaurant.Application.Security;
using Clovent.Restaurant.Application.ServiceCharges.Dtos;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.KitchenTickets;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.ServiceCharges;
using MediatR;

namespace Clovent.Restaurant.Application.OrderLines.Commands;

/// <summary>Removes a persisted line from an open order using the privileged void workflow.</summary>
public sealed record RemoveOrderLineCommand(
    Guid OrderId, Guid OrderLineId, Guid? ApprovingUserId = null, string? ApprovalToken = null)
    : IRequest<OrderLineDto>, IRequireBranchScope
{
    /// <summary>Builds an approval target for detaching this specific line from its order.</summary>
    public static Guid GetApprovalTarget(Guid orderId, Guid orderLineId)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(new { Action = "remove-order-line", orderId, orderLineId });
        return new Guid(SHA256.HashData(payload).AsSpan(0, 16));
    }
}

/// <summary>Handles <see cref="RemoveOrderLineCommand"/>.</summary>
public sealed class RemoveOrderLineCommandHandler(
    IOrderRepository orderRepository,
    IOrderLineRepository orderLineRepository,
    IPaymentRepository paymentRepository,
    IDiscountRepository discountRepository,
    IServiceChargeRepository serviceChargeRepository,
    IActivityLogEntryRepository activityLogRepository,
    IKitchenTicketRepository? kitchenTicketRepository = null,
    IFeatureAuthorizationPolicy? featureAuthorizationPolicy = null,
    IExecutionContextAccessor? executionContextAccessor = null,
    IOrderScopeValidator? orderScopeValidator = null,
    IManagerApprovalTokenService? approvalTokenService = null) : IRequestHandler<RemoveOrderLineCommand, OrderLineDto>
{
    private readonly VoidOrderLineCommandHandler _voidHandler = new(
        orderLineRepository, orderRepository, kitchenTicketRepository, featureAuthorizationPolicy,
        executionContextAccessor, orderScopeValidator, activityLogRepository, approvalTokenService);

    /// <inheritdoc/>
    public Task<OrderLineDto> Handle(RemoveOrderLineCommand request, CancellationToken cancellationToken) =>
        _voidHandler.VoidOrRemoveAsync(
            new VoidOrderLineCommand(request.OrderLineId, request.ApprovingUserId, request.ApprovalToken),
            RemoveOrderLineCommand.GetApprovalTarget(request.OrderId, request.OrderLineId),
            request.OrderId, ValidateRemovalAsync, cancellationToken);

    private async Task ValidateRemovalAsync(Order order, OrderLine line, CancellationToken cancellationToken)
    {
        var lines = await orderLineRepository.GetByOrderIdAsync(order.Id, cancellationToken);
        var discounts = await discountRepository.GetByOrderIdAsync(order.Id, cancellationToken);
        var charges = await serviceChargeRepository.GetByOrderIdAsync(order.Id, cancellationToken);
        var payments = await paymentRepository.GetByOrderIdAsync(order.Id, cancellationToken);
        var totals = OrderTotalsCalculator.Calculate(
            lines.Where(other => other.Id != line.Id).Select(OrderLineDto.FromDomain).ToList(),
            discounts.Select(DiscountDto.FromDomain).ToList(),
            charges.Select(ServiceChargeDto.FromDomain).ToList(),
            payments.Select(PaymentDto.FromDomain).ToList());

        if (totals.Balance < 0m)
            throw new InvalidOperationException("Removing this item would leave the order overpaid. Review its payments before removing the item.");
    }
}
