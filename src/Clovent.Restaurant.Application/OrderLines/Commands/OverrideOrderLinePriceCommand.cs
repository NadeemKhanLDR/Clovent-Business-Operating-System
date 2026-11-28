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
public sealed record OverrideOrderLinePriceCommand(Guid OrderLineId, decimal NewUnitPrice, string Reason, string PerformedBy, Guid? ApprovingUserId = null) : IRequest<OrderLineDto>, IRequireBranchScope;

/// <summary>Handles <see cref="OverrideOrderLinePriceCommand"/>.</summary>
public sealed class OverrideOrderLinePriceCommandHandler(
    IOrderLineRepository repository,
    IOrderRepository? orderRepository = null,
    IFeatureAuthorizationPolicy? featureAuthorizationPolicy = null,
    IExecutionContextAccessor? executionContextAccessor = null,
    IOrderScopeValidator? orderScopeValidator = null,
    IActivityLogEntryRepository? activityLogRepository = null) : IRequestHandler<OverrideOrderLinePriceCommand, OrderLineDto>
{
    /// <inheritdoc/>
    public async Task<OrderLineDto> Handle(OverrideOrderLinePriceCommand request, CancellationToken cancellationToken)
    {
        if (featureAuthorizationPolicy is not null)
        {
            var actorId = executionContextAccessor?.Current?.UserId;
            if (!actorId.HasValue || actorId.Value == Guid.Empty)
            {
                throw RestaurantDomainException.ManagerAuthorizationRequired("override order line price");
            }

            var authorizingUserId = request.ApprovingUserId ?? actorId.Value;
            if (!await featureAuthorizationPolicy.CanUseFeatureAsync(authorizingUserId, "pos.priceoverride", cancellationToken))
            {
                throw RestaurantDomainException.ManagerAuthorizationRequired("override order line price");
            }
        }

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
        line.OverridePrice(request.NewUnitPrice, request.Reason, request.PerformedBy);

        if (activityLogRepository is not null)
        {
            var actor = (request.ApprovingUserId ?? executionContextAccessor?.Current?.UserId)?.ToString() ?? request.PerformedBy;
            await activityLogRepository.AddAsync(
                ActivityLogEntry.Record(
                    "PriceOverride",
                    $"Overrode line {line.Id.Value} unit price from {oldPrice:N2} to {request.NewUnitPrice:N2}. Reason: {request.Reason}",
                    actor,
                    Environment.MachineName),
                cancellationToken);
        }

        return OrderLineDto.FromDomain(line);
    }
}
