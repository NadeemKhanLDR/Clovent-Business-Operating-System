using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Execution;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.Application.Security;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using MediatR;

namespace Clovent.Restaurant.Application.OrderLines.Commands;

/// <summary>
/// Overrides an order line's unit price - "Half Chicken Karahi, make it 300
/// this time" - away from the price snapshotted from the catalog when the
/// line was added.
/// </summary>
public sealed record OverrideOrderLinePriceCommand(Guid OrderLineId, decimal NewUnitPrice, string Reason, string PerformedBy, Guid? ApprovingUserId = null, string? ApprovalToken = null) : IRequest<OrderLineDto>, IRequireBranchScope;

/// <summary>Handles <see cref="OverrideOrderLinePriceCommand"/>.</summary>
public sealed class OverrideOrderLinePriceCommandHandler(
    IOrderLineRepository repository,
    IOrderRepository? orderRepository = null,
    IFeatureAuthorizationPolicy? featureAuthorizationPolicy = null,
    IExecutionContextAccessor? executionContextAccessor = null,
    IOrderScopeValidator? orderScopeValidator = null,
    IActivityLogEntryRepository? activityLogRepository = null,
    IManagerApprovalTokenService? approvalTokenService = null) : IRequestHandler<OverrideOrderLinePriceCommand, OrderLineDto>
{
    /// <inheritdoc/>
    public async Task<OrderLineDto> Handle(OverrideOrderLinePriceCommand request, CancellationToken cancellationToken)
    {
        var authorization = await CommandIdentityAuthorizationGuard.AuthorizeAsync(
            "pos.priceoverride",
            request.OrderLineId,
            callerUserId: null,
            request.ApprovingUserId,
            request.ApprovalToken,
            featureAuthorizationPolicy,
            executionContextAccessor is not null,
            executionContextAccessor?.Current?.UserId,
            approvalTokenService,
            _ => RestaurantDomainException.ManagerAuthorizationRequired("override order line price"),
            cancellationToken).ConfigureAwait(false);

        var line = await repository.GetByIdAsync(new OrderLineId(request.OrderLineId), cancellationToken)
            ?? throw new NotFoundException(nameof(OrderLine), request.OrderLineId);

        if (orderRepository is not null)
        {
            var order = await orderRepository.GetByIdAsync(line.OrderId, cancellationToken);
            if (order is not null)
            {
                if (orderScopeValidator is not null)
                {
                    await orderScopeValidator.ValidateOrderAccessAsync(order, cancellationToken).ConfigureAwait(false);
                }

                if (order.Status != OrderStatus.Open)
                    throw RestaurantDomainException.OrderNotOpen(order.Id, order.Status);
            }
        }

        var oldPrice = line.UnitPrice;
        line.OverridePrice(request.NewUnitPrice, request.Reason, authorization.EffectiveActorId.ToString());

        if (activityLogRepository is not null)
        {
            var approval = authorization.HasVerifiedApproval
                ? $" Approved by user {authorization.AuthorizingUserId}."
                : string.Empty;
            await activityLogRepository.AddAsync(
                ActivityLogEntry.Record(
                    "PriceOverride",
                    $"Overrode line {line.Id.Value} unit price from {oldPrice:N2} to {request.NewUnitPrice:N2}.{approval} Reason: {request.Reason}",
                    authorization.EffectiveActorId.ToString(),
                    Environment.MachineName),
                cancellationToken);
        }

        return OrderLineDto.FromDomain(line);
    }
}
