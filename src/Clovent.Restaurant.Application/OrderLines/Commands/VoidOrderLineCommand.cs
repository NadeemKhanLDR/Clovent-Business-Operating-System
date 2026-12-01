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
public sealed record VoidOrderLineCommand(Guid OrderLineId, Guid? ApprovingUserId = null, string? ApprovalToken = null) : IRequest<OrderLineDto>, IRequireBranchScope
{
    /// <summary>Feature required for privileged line void and removal.</summary>
    public const string Feature = "pos.void";
}

/// <summary>Handles <see cref="VoidOrderLineCommand"/>.</summary>
public sealed class VoidOrderLineCommandHandler(
    IOrderLineRepository repository,
    IOrderRepository? orderRepository = null,
    IKitchenTicketRepository? kitchenTicketRepository = null,
    IFeatureAuthorizationPolicy? featureAuthorizationPolicy = null,
    IExecutionContextAccessor? executionContextAccessor = null,
    IOrderScopeValidator? orderScopeValidator = null,
    IActivityLogEntryRepository? activityLogRepository = null,
    IManagerApprovalTokenService? approvalTokenService = null) : IRequestHandler<VoidOrderLineCommand, OrderLineDto>
{
    /// <inheritdoc/>
    public Task<OrderLineDto> Handle(VoidOrderLineCommand request, CancellationToken cancellationToken) =>
        VoidOrRemoveAsync(request, request.OrderLineId, expectedOrderId: null, validateRemoval: null, cancellationToken);

    internal async Task<OrderLineDto> VoidOrRemoveAsync(
        VoidOrderLineCommand request, Guid approvalTarget, Guid? expectedOrderId,
        Func<Order, OrderLine, CancellationToken, Task>? validateRemoval,
        CancellationToken cancellationToken)
    {
        var authorization = await CommandIdentityAuthorizationGuard.AuthorizeAsync(
            VoidOrderLineCommand.Feature,
            approvalTarget,
            callerUserId: null,
            request.ApprovingUserId,
            request.ApprovalToken,
            featureAuthorizationPolicy,
            executionContextAccessor is not null,
            executionContextAccessor?.Current?.UserId,
            approvalTokenService,
            _ => RestaurantDomainException.ManagerAuthorizationRequired("void order line"),
            cancellationToken).ConfigureAwait(false);

        var line = await repository.GetByIdAsync(new OrderLineId(request.OrderLineId), cancellationToken)
            ?? throw new NotFoundException(nameof(OrderLine), request.OrderLineId);

        var order = orderRepository is null
            ? null
            : await orderRepository.GetByIdAsync(line.OrderId, cancellationToken);
        if (expectedOrderId is { } removalOrderId && (order is null || line.OrderId.Value != removalOrderId))
        {
            throw RestaurantDomainException.OrderLineNotOnOrder(new OrderId(removalOrderId), line.Id);
        }

        if (order is not null)
        {
            if (orderScopeValidator is not null)
                await orderScopeValidator.ValidateOrderAccessAsync(order, cancellationToken).ConfigureAwait(false);

            if (order.Status != OrderStatus.Open)
                throw RestaurantDomainException.OrderNotOpen(order.Id, order.Status);

            if (expectedOrderId.HasValue)
            {
                if (line.IsVoided && !order.OrderLineIds.Contains(line.Id))
                    return OrderLineDto.FromDomain(line);

                await validateRemoval!(order, line, cancellationToken);
                order.RemoveOrderLine(line.Id);
            }
        }

        var alreadyVoided = expectedOrderId.HasValue && line.IsVoided;
        if (!alreadyVoided)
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
            var approval = authorization.HasVerifiedApproval
                ? $" Approved by user {authorization.AuthorizingUserId}."
                : string.Empty;
            await activityLogRepository.AddAsync(
                ActivityLogEntry.Record(
                    alreadyVoided ? "OrderLineRemoved" : "OrderLineVoided",
                    $"{(expectedOrderId.HasValue ? "Removed" : "Voided")} order line {line.Id.Value} on order {line.OrderId.Value}.{approval}",
                    authorization.EffectiveActorId.ToString(),
                    Environment.MachineName),
                cancellationToken);
        }

        return OrderLineDto.FromDomain(line);
    }
}
