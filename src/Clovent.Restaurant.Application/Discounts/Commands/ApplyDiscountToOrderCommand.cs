using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Execution;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.Concurrency;
using Clovent.Restaurant.Application.Discounts.Dtos;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.Application.Orders;
using Clovent.Restaurant.Application.Security;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.DomainServices;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Clovent.Restaurant.Application.Discounts.Commands;

/// <summary>Creates a discount and applies it to an order.</summary>
public sealed record ApplyDiscountToOrderCommand(
    Guid OrderId,
    DiscountType DiscountType,
    decimal Value,
    string Reason,
    Guid? ApprovingUserId = null,
    Guid? UserId = null,
    string? ApprovingUserName = null,
    string? ApprovalToken = null) : IRequest<DiscountDto>, IRequireBranchScope;

/// <summary>Handles <see cref="ApplyDiscountToOrderCommand"/>.</summary>
public sealed class ApplyDiscountToOrderCommandHandler(
    IOrderRepository orderRepository,
    IDiscountRepository discountRepository,
    IOrderLineRepository orderLineRepository,
    IFeatureAuthorizationPolicy? featureAuthorizationPolicy = null,
    IExecutionContextAccessor? executionContextAccessor = null,
    IOrderScopeValidator? orderScopeValidator = null,
    IActivityLogEntryRepository? activityLogRepository = null,
    IServiceProvider? serviceProvider = null)
    : IRequestHandler<ApplyDiscountToOrderCommand, DiscountDto>
{
    /// <summary>Exact 2-decimal zero tolerance for discount-vs-subtotal checks (TASK-04).</summary>
    private const decimal MoneyEpsilon = 0.00m;

    /// <inheritdoc/>
    public Task<DiscountDto> Handle(ApplyDiscountToOrderCommand request, CancellationToken cancellationToken) =>
        TransactionLockManager.ExecuteForRequestAsync(
            request,
            [TransactionLockKey.ForOrder(request.OrderId)],
            cancellationToken,
            () => ExecuteLockedAsync(request, cancellationToken));

    private async Task<DiscountDto> ExecuteLockedAsync(ApplyDiscountToOrderCommand request, CancellationToken cancellationToken)
    {
        var orderId = new OrderId(request.OrderId);
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);

        if (orderScopeValidator is not null)
        {
            await orderScopeValidator.ValidateOrderAccessAsync(order, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            var companyScope = serviceProvider?.GetService<Clovent.Restaurant.Application.Security.IFinancialCompanyScope>();
            if (companyScope is not null)
            {
                await companyScope.AuthorizeOrderAsync(order.Id.Value, order.WarehouseId.Value, cancellationToken).ConfigureAwait(false);
            }
        }

        var featurePolicy = featureAuthorizationPolicy ?? serviceProvider?.GetService<IFeatureAuthorizationPolicy>();
        var contextAccessor = executionContextAccessor ?? serviceProvider?.GetService<IExecutionContextAccessor>();
        var approvalTokenService = serviceProvider?.GetService<IManagerApprovalTokenService>();

        var auth = await CommandIdentityAuthorizationGuard.AuthorizeAsync(
            "pos.discount",
            request.OrderId,
            request.UserId,
            request.ApprovingUserId,
            request.ApprovalToken,
            featurePolicy,
            contextAccessor is not null,
            contextAccessor?.Current?.UserId,
            approvalTokenService,
            _ => RestaurantDomainException.ManagerAuthorizationRequired("apply order discount"),
            cancellationToken).ConfigureAwait(false);

        // Intrinsic validity first (non-negative, percentage <= 100) - that is
        // all Discount.Create can judge on its own. Nothing is persisted until
        // the order-relative check below also passes.
        var discount = Discount.Create(orderId, request.DiscountType, request.Value, request.Reason);

        await RequireDiscountFitsOrderAsync(orderId, discount, cancellationToken);

        order.ApplyDiscount(discount.Id);

        await discountRepository.AddAsync(discount, cancellationToken);

        if (activityLogRepository is not null)
        {
            var actorLabel = auth.EffectiveActorId != Guid.Empty ? auth.EffectiveActorId.ToString() : "System";
            var approverLabel = !string.IsNullOrWhiteSpace(request.ApprovingUserName)
                ? request.ApprovingUserName
                : (auth.AuthorizingUserId != Guid.Empty && auth.AuthorizingUserId != auth.EffectiveActorId
                    ? auth.AuthorizingUserId.ToString()
                    : null);
            var approvalDetail = approverLabel is not null ? $" Approved by: {approverLabel}." : string.Empty;
            await activityLogRepository.AddAsync(
                ActivityLogEntry.Record(
                    "DiscountApplied",
                    $"Applied {request.DiscountType} discount ({request.Value:N2}) to order {order.OrderNumber.Value}. Reason: {request.Reason}.{approvalDetail}",
                    actorLabel,
                    Environment.MachineName),
                cancellationToken);
        }

        return DiscountDto.FromDomain(discount);
    }

    /// <summary>
    /// Rejects a discount that would take the order's discounts past what the
    /// goods on it are actually worth.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Root cause this closes (M-5):</b> <see cref="Discount.Create"/>
    /// rejects a negative value and a percentage above 100, but a
    /// <see cref="DiscountType.FixedAmount"/> had no upper bound at all - it
    /// cannot have one, since the domain object has no idea what the order is
    /// worth. A 500.00 fixed discount on a 50.00 bill therefore persisted
    /// happily and drove <see cref="OrderTotals.GrandTotal"/> negative, which
    /// in turn produced a negative balance that
    /// <c>CompleteOrderCommandHandler</c> then accepted (M-4).
    /// </para>
    /// <para>
    /// <b>Why the check lives here:</b> it needs the order's lines, which is an
    /// application-layer concern - the same reason the balance check sits in
    /// <c>CompleteOrderCommandHandler</c> rather than in
    /// <see cref="Order.Complete"/>. It reuses
    /// <see cref="OrderTotalsCalculator"/> rather than re-deriving how a
    /// percentage and a fixed amount each resolve, so the ceiling can never
    /// drift from the arithmetic the rest of the POS displays.
    /// </para>
    /// <para>
    /// <b>Cumulative, not per-discount:</b> an order may carry several
    /// discounts, so the test is the whole set - existing plus proposed -
    /// against the subtotal. Checking the new one alone would let two 30.00
    /// discounts settle on a 50.00 bill. Percentage discounts are measured by
    /// the same rule and are unaffected in practice: a single one is capped at
    /// 100% by the domain, and 100% resolves to exactly the subtotal, which is
    /// allowed. Service charges and tax are deliberately left out of the
    /// comparison - they are additions, so keeping discounts at or below the
    /// subtotal guarantees a non-negative grand total without letting a service
    /// charge quietly fund a larger discount.
    /// </para>
    /// </remarks>
    /// <exception cref="RestaurantDomainException">The resulting discounts would exceed the order's subtotal.</exception>
    private async Task RequireDiscountFitsOrderAsync(OrderId orderId, Discount proposed, CancellationToken cancellationToken)
    {
        var lines = await orderLineRepository.GetByOrderIdAsync(orderId, cancellationToken);
        var existing = await discountRepository.GetByOrderIdAsync(orderId, cancellationToken);

        var activeLines = lines.Where(l => !l.IsVoided).ToList();
        var subtotal = activeLines.Sum(l => MoneyRoundingPolicy.RoundMoney(l.Quantity * l.UnitPrice));

        var discountDtos = existing.Select(DiscountDto.FromDomain).ToList();
        discountDtos.Add(DiscountDto.FromDomain(proposed));

        var requestedDiscountTotal = discountDtos.Sum(d =>
            d.DiscountType == nameof(DiscountType.Percentage)
                ? MoneyRoundingPolicy.RoundMoney(subtotal * d.Value / 100m)
                : MoneyRoundingPolicy.RoundMoney(d.Value));

        if (requestedDiscountTotal > subtotal + MoneyEpsilon)
        {
            throw RestaurantDomainException.DiscountExceedsOrderSubtotal(orderId, requestedDiscountTotal, subtotal);
        }

        var totals = OrderTotalsCalculator.Calculate(
            lines.Select(OrderLineDto.FromDomain).ToList(),
            discountDtos,
            [],
            []);

        if (totals.DiscountTotal > totals.Subtotal + MoneyEpsilon)
        {
            throw RestaurantDomainException.DiscountExceedsOrderSubtotal(orderId, totals.DiscountTotal, totals.Subtotal);
        }
    }
}
