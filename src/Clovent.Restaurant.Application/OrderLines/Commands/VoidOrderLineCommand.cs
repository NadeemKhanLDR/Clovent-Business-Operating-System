using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Execution;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.Application.Security;
using Clovent.Restaurant.KitchenTickets;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using MediatR;

namespace Clovent.Restaurant.Application.OrderLines.Commands;

/// <summary>Voids an order line - excludes it from totals and future kitchen tickets without removing it from the order.</summary>
public sealed record VoidOrderLineCommand(Guid OrderLineId, Guid? ApprovingUserId = null) : IRequest<OrderLineDto>, IRequireBranchScope;

/// <summary>Handles <see cref="VoidOrderLineCommand"/>.</summary>
public sealed class VoidOrderLineCommandHandler(
    IOrderLineRepository repository,
    IOrderRepository? orderRepository = null,
    IKitchenTicketRepository? kitchenTicketRepository = null,
    IFeatureAuthorizationPolicy? featureAuthorizationPolicy = null,
    IExecutionContextAccessor? executionContextAccessor = null,
    IOrderScopeValidator? orderScopeValidator = null,
    IActivityLogEntryRepository? activityLogRepository = null) : IRequestHandler<VoidOrderLineCommand, OrderLineDto>
{
    /// <inheritdoc/>
    public async Task<OrderLineDto> Handle(VoidOrderLineCommand request, CancellationToken cancellationToken)
    {
        if (featureAuthorizationPolicy is not null)
        {
            var actorId = executionContextAccessor?.Current?.UserId;
            if (!actorId.HasValue || actorId.Value == Guid.Empty)
            {
                throw RestaurantDomainException.ManagerAuthorizationRequired("void order line");
            }

            var authorizingUserId = request.ApprovingUserId ?? actorId.Value;
            if (!await featureAuthorizationPolicy.CanUseFeatureAsync(authorizingUserId, "pos.void", cancellationToken))
            {
                throw RestaurantDomainException.ManagerAuthorizationRequired("void order line");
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

        line.Void();

        if (kitchenTicketRepository is not null)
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

        if (activityLogRepository is not null)
        {
            var actor = (request.ApprovingUserId ?? executionContextAccessor?.Current?.UserId)?.ToString() ?? "System";
            await activityLogRepository.AddAsync(
                ActivityLogEntry.Record(
                    "OrderLineVoided",
                    $"Voided order line {line.Id.Value} on order {line.OrderId.Value}.",
                    actor,
                    Environment.MachineName),
                cancellationToken);
        }

        return OrderLineDto.FromDomain(line);
    }
}
