using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Execution;
using Clovent.Restaurant.ActivityLogs;
using Microsoft.Extensions.DependencyInjection;
using Clovent.Restaurant.Application.Concurrency;
using Clovent.Restaurant.Application.Discounts.Dtos;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.Application.Orders;
using Clovent.Restaurant.Application.Payments.Dtos;
using Clovent.Restaurant.Application.ServiceCharges.Dtos;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.ServiceCharges;
using Clovent.Restaurant.Shifts;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.DomainServices;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Clovent.Restaurant.Application.Payments.Commands;

/// <summary>
/// Records a payment against an order. Partial payments, multiple tenders,
/// and split-bill scenarios are all a natural consequence of an order
/// accumulating several of these - see <see cref="Payment"/>'s
/// doc comment - so this one command covers all three, not a special
/// "split bill" command.
/// </summary>
public sealed record RecordPaymentCommand(
    Guid OrderId,
    Guid PaymentMethodId,
    decimal Amount,
    bool ExceedCreditLimitApproved = false, // Retained for older callers. Authorization ignores this field.
    Guid? ShiftId = null,
    string? IdempotencyKey = null,
    Guid? ApprovingUserId = null,
    string? ApprovalToken = null) : IRequest<PaymentDto>
{
    /// <summary>Feature required to authorize a credit-limit breach.</summary>
    public const string CreditApprovalFeature = "pos.exceedcreditlimit";

    /// <summary>Builds the token target for the payment and the approved credit exposure.</summary>
    public Guid GetCreditApprovalTarget(Guid customerId, decimal outstanding, decimal creditLimit, Guid sessionId)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(new
        {
            OrderId,
            PaymentMethodId,
            Amount = Amount.ToString("G29", CultureInfo.InvariantCulture),
            ShiftId,
            IdempotencyKey,
            CustomerId = customerId,
            Outstanding = outstanding.ToString("G29", CultureInfo.InvariantCulture),
            CreditLimit = creditLimit.ToString("G29", CultureInfo.InvariantCulture),
            SessionId = sessionId
        });
        return new Guid(SHA256.HashData(payload).AsSpan(0, 16));
    }
}

/// <summary>Handles <see cref="RecordPaymentCommand"/>.</summary>
public sealed class RecordPaymentCommandHandler(
    IOrderRepository orderRepository,
    IPaymentRepository paymentRepository,
    ICustomerRepository customerRepository,
    ICustomerLedgerEntryRepository ledgerRepository,
    IPaymentMethodRepository paymentMethodRepository,
    IOrderLineRepository orderLineRepository,
    IDiscountRepository discountRepository,
    IServiceChargeRepository serviceChargeRepository,
    ICustomerPaymentAllocationRepository allocationRepository,
    IShiftRepository? shiftRepository = null, IServiceProvider? companyServices = null,
    ILogger<RecordPaymentCommandHandler>? logger = null,
    IFeatureAuthorizationPolicy? featureAuthorizationPolicy = null,
    IExecutionContextAccessor? executionContextAccessor = null,
    IManagerApprovalTokenService? approvalTokens = null,
    IActivityLogEntryRepository? activityLogRepository = null)
    : IRequestHandler<RecordPaymentCommand, PaymentDto>
{
    /// <inheritdoc/>
    public async Task<PaymentDto> Handle(RecordPaymentCommand request, CancellationToken cancellationToken)
    {
        var (claimed, leasedResult) = await TransactionLockManager
            .TryRunUnderPipelineLeaseAsync(request, () => HandleCoreAsync(request, cancellationToken))
            .ConfigureAwait(false);
        if (claimed)
        {
            return leasedResult;
        }

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var preReadOrder = await orderRepository.GetByIdAsync(new OrderId(request.OrderId), cancellationToken).ConfigureAwait(false);
            var preReadCustomerId = preReadOrder?.CustomerId?.Value;

            var keys = new List<TransactionLockKey>(3);
            if (request.ShiftId is { } sid) keys.Add(TransactionLockKey.ForShift(sid));
            if (preReadCustomerId is { } cid) keys.Add(TransactionLockKey.ForCustomer(cid));
            keys.Add(TransactionLockKey.ForOrder(request.OrderId));

            var retryNeeded = false;
            var result = await TransactionLockManager.ExecuteForRequestAsync<PaymentDto>(
                request,
                keys,
                cancellationToken,
                async () =>
                {
                    var rechecked = await orderRepository.GetByIdAsync(new OrderId(request.OrderId), cancellationToken).ConfigureAwait(false);
                    if (rechecked?.CustomerId?.Value != preReadCustomerId)
                    {
                        retryNeeded = true;
                        return default!;
                    }

                    return await HandleCoreAsync(request, cancellationToken).ConfigureAwait(false);
                }).ConfigureAwait(false);

            if (!retryNeeded)
            {
                return result;
            }
        }

        throw new InvalidOperationException("Order customer changed repeatedly during lock acquisition. Refresh and retry the unchanged attempt.");
    }

    private async Task<PaymentDto> HandleCoreAsync(RecordPaymentCommand request, CancellationToken cancellationToken)
    {
        if (companyServices is not null) await companyServices.GetRequiredService<Clovent.Restaurant.Application.Security.IFinancialCompanyScope>().AuthorizeOrderAsync(request.OrderId, null, cancellationToken, request.ShiftId);
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existingPayment = await paymentRepository.GetByIdempotencyKeyAsync(request.IdempotencyKey, cancellationToken);
            if (existingPayment is not null)
            {
                if (existingPayment.OrderId.Value != request.OrderId ||
                    existingPayment.PaymentMethodId.Value != request.PaymentMethodId ||
                    existingPayment.Amount != request.Amount)
                {
                    throw new InvalidOperationException(
                        $"Idempotency key '{request.IdempotencyKey}' was already used for a different payment (Order: {existingPayment.OrderId.Value}, PaymentMethod: {existingPayment.PaymentMethodId.Value}, Amount: {existingPayment.Amount:N2}). Reusing idempotency keys with differing payloads is prohibited.");
                }

                return PaymentDto.FromDomain(existingPayment);
            }
        }

        var orderId = new OrderId(request.OrderId);
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);

        if (order.Status != OrderStatus.Open)
        {
            throw RestaurantDomainException.OrderNotOpen(order.Id, order.Status);
        }

        var paymentMethodId = new PaymentMethodId(request.PaymentMethodId);
        var paymentMethod = await paymentMethodRepository.GetByIdAsync(paymentMethodId, cancellationToken)
            ?? throw new NotFoundException(nameof(PaymentMethod), request.PaymentMethodId);

        await RequireWithinOutstandingBalanceAsync(orderId, request.Amount, cancellationToken);

        ShiftId? shiftId = request.ShiftId.HasValue ? new ShiftId(request.ShiftId.Value) : null;
        if (shiftId is { } selectedShiftId && shiftRepository is not null)
        {
            var shift = await shiftRepository.GetByIdAsync(selectedShiftId, cancellationToken);
            if (shift is null || shift.Status != ShiftStatus.Open)
                throw RestaurantDomainException.PaymentRequiresOpenShift(selectedShiftId);
        }

        var isCredit = PaymentMethodClassifier.IsOnAccountCredit(paymentMethod.Name.Value);
        var hasApproval = request.ApprovingUserId.HasValue || request.ApprovalToken is not null;
        if (hasApproval && !isCredit)
            throw RestaurantDomainException.ManagerAuthorizationRequired("exceed the credit limit");

        var isAdvance = PaymentMethodClassifier.IsCustomerAdvance(paymentMethod.Name.Value);

        if (isAdvance)
        {
            if (order.CustomerId is null)
            {
                throw new InvalidOperationException("A customer must be selected to use Customer Advance.");
            }

            var customer = await customerRepository.GetByIdAsync(order.CustomerId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(Customer), order.CustomerId.Value.Value);

            if (!customer.IsActive)
            {
                throw new InvalidOperationException($"The customer '{customer.Name}' is inactive.");
            }

            if (customer.AdvanceBalance < request.Amount)
            {
                throw new InvalidOperationException(
                    $"Insufficient customer advance balance ({customer.AdvanceBalance:N2}) for this payment ({request.Amount:N2}).");
            }

            customer.AdjustBalance(request.Amount);
            await customerRepository.UpdateAsync(customer, cancellationToken);

            var ledgerEntry = CustomerLedgerEntry.Create(
                customer.Id,
                order.OrderNumber.Value,
                $"Customer Advance Settlement ({order.OrderNumber.Value})",
                request.Amount,
                0m,
                customer.OutstandingBalance,
                shiftId,
                paymentMethod.Name.Value);
            await ledgerRepository.AddAsync(ledgerEntry, cancellationToken);

            var alloc = CustomerPaymentAllocation.Create(
                customer.Id,
                order.Id,
                request.Amount,
                ledgerEntry.Id,
                $"Customer advance applied to order {order.OrderNumber.Value}");
            await allocationRepository.AddAsync(alloc, cancellationToken);

            var advPayment = Payment.Create(orderId, paymentMethodId, request.Amount, shiftId, request.IdempotencyKey);
            order.RecordPayment(advPayment.Id);
            await paymentRepository.AddAsync(advPayment, cancellationToken);

            return PaymentDto.FromDomain(advPayment);
        }

        CommandIdentityAuthorizationGuard.VerifiedAuthorization? creditApproval = null;
        string? creditAuditDetails = null;

        if (isCredit)
        {
            if (order.CustomerId is null)
            {
                throw new InvalidOperationException("A customer must be selected for Credit / Pay Later sales.");
            }

            var customer = await customerRepository.GetByIdAsync(order.CustomerId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(Customer), order.CustomerId.Value.Value);

            if (!customer.IsActive)
            {
                throw new InvalidOperationException($"The customer '{customer.Name}' is inactive.");
            }

            if (customer.IsDefault)
            {
                throw new InvalidOperationException("Walk-in / Counter Guest cannot use On Account credit.");
            }

            if (!customer.IsCreditAllowed)
            {
                throw new InvalidOperationException($"Credit is not allowed for customer '{customer.Name}'.");
            }

            var advanceBefore = customer.AdvanceBalance;
            var advanceApplied = Math.Min(request.Amount, advanceBefore);

            var netAfter = customer.OutstandingBalance + request.Amount;
            if (netAfter > customer.CreditLimit || hasApproval)
            {
                var context = executionContextAccessor?.Current;
                if (!hasApproval)
                {
                    if (!string.IsNullOrWhiteSpace(request.IdempotencyKey) &&
                        featureAuthorizationPolicy is not null && approvalTokens is not null && activityLogRepository is not null &&
                        context?.UserId is { } actor && actor != Guid.Empty && context.CorrelationId != Guid.Empty)
                    {
                        throw new CreditLimitApprovalRequiredException(
                            customer.Id.Value, customer.Name, customer.OutstandingBalance, customer.CreditLimit, request.Amount);
                    }

                    throw new InvalidOperationException(
                        $"Credit limit exceeded.\n\n" +
                        $"This customer currently owes {customer.ReceivableBalance:N2}.\n" +
                        $"The new sale would increase the balance to {netAfter:N2}, " +
                        $"but the credit limit is {customer.CreditLimit:N2}.\n\n" +
                        $"Collect a payment or ask an authorized manager to approve the credit sale.");
                }

                if (netAfter <= customer.CreditLimit ||
                    request.ApprovingUserId is not { } manager || manager == Guid.Empty ||
                    string.IsNullOrWhiteSpace(request.ApprovalToken) || string.IsNullOrWhiteSpace(request.IdempotencyKey) ||
                    activityLogRepository is null || context is null || context.CorrelationId == Guid.Empty)
                {
                    throw RestaurantDomainException.ManagerAuthorizationRequired("exceed the credit limit");
                }

                var target = request.GetCreditApprovalTarget(
                    customer.Id.Value, customer.OutstandingBalance, customer.CreditLimit, context.CorrelationId);
                creditApproval = await CommandIdentityAuthorizationGuard.AuthorizeAsync(
                    RecordPaymentCommand.CreditApprovalFeature, target, callerUserId: null, manager,
                    request.ApprovalToken, featureAuthorizationPolicy, executionContextAccessor is not null,
                    context.UserId, approvalTokens,
                    _ => RestaurantDomainException.ManagerAuthorizationRequired("exceed the credit limit"),
                    cancellationToken).ConfigureAwait(false);

                creditAuditDetails = FormattableString.Invariant(
                    $"Order {order.Id.Value}, customer {customer.Id.Value}, shift {shiftId?.Value}. Payment {request.Amount:F2}, balance {customer.OutstandingBalance:F2} to {netAfter:F2}, limit {customer.CreditLimit:F2}, excess {netAfter - customer.CreditLimit:F2}. Approved by user {creditApproval.Value.AuthorizingUserId}.");
            }

            // Adjust customer balance
            customer.AdjustBalance(request.Amount);
            await customerRepository.UpdateAsync(customer, cancellationToken);

            ShiftId? shiftIdForEntry = shiftId;

            var desc = advanceApplied > 0
                ? $"On Account Sale ({order.OrderNumber.Value}) [{advanceApplied:N2} Advance Applied]"
                : string.Equals(paymentMethod.Name.Value, "Credit", StringComparison.OrdinalIgnoreCase)
                    ? "Credit Sale"
                    : $"On Account Sale ({order.OrderNumber.Value})";

            // Add ledger entry
            var ledgerEntry = CustomerLedgerEntry.Create(
                customer.Id,
                order.OrderNumber.Value,
                desc,
                request.Amount,
                0m,
                customer.OutstandingBalance,
                shiftIdForEntry,
                paymentMethod.Name.Value);
            await ledgerRepository.AddAsync(ledgerEntry, cancellationToken);

            if (advanceApplied > 0)
            {
                var alloc = CustomerPaymentAllocation.Create(
                    customer.Id,
                    order.Id,
                    advanceApplied,
                    ledgerEntry.Id,
                    $"Customer advance applied to order {order.OrderNumber.Value}");
                await allocationRepository.AddAsync(alloc, cancellationToken);
            }
        }

        var payment = Payment.Create(orderId, paymentMethodId, request.Amount, shiftId, request.IdempotencyKey);
        order.RecordPayment(payment.Id);

        await paymentRepository.AddAsync(payment, cancellationToken);

        if (creditApproval is { } approval)
        {
            await activityLogRepository!.AddAsync(
                ActivityLogEntry.Record("CreditLimitOverride", $"Payment {payment.Id.Value}. {creditAuditDetails}",
                    approval.EffectiveActorId.ToString(), Environment.MachineName),
                cancellationToken);
        }

        logger?.LogInformation(
            "Recorded payment {PaymentId} for order {OrderId} (Amount={Amount}, MethodId={PaymentMethodId}, ShiftId={ShiftId}).",
            payment.Id.Value,
            order.Id.Value,
            payment.Amount,
            payment.PaymentMethodId.Value,
            shiftId?.Value);

        return PaymentDto.FromDomain(payment);
    }

    /// <summary>
    /// Rejects a payment larger than what the order still owes, computing that
    /// balance here and now from the order's own lines, discounts, service
    /// charges and already-recorded payments via the same
    /// <see cref="OrderTotalsCalculator"/> <c>GetOrderSummaryQuery</c> and
    /// <c>CompleteOrderCommandHandler</c> use - never from an amount the
    /// caller supplied.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Root cause this closes:</b> the POS screen's own
    /// <c>Math.Min(tendered, _balance)</c> cap was the only over-payment
    /// defense in the system, and it reads a <em>snapshot</em> taken when the
    /// screen last refreshed. Two clicks on Record Payment before the first
    /// finished both read the same pre-payment snapshot and both recorded a
    /// full-balance payment, settling a $280 bill twice as $560 - and
    /// <c>CompleteOrderCommandHandler</c>'s <c>Balance &gt; 0.005m</c> check
    /// accepts the resulting negative balance without complaint, so the order
    /// closed over-paid and silently.
    /// </para>
    /// <para>
    /// <b>Why re-reading here is sound:</b> a screen's <c>SerializedMediator</c>
    /// gate wraps the <em>whole</em> request - handler plus
    /// <c>UnitOfWorkBehavior</c>'s <c>SaveChangesAsync</c> - so a queued second
    /// command does not begin until the first has committed. These repository
    /// calls therefore query a database that already contains the first
    /// payment row, and the second command sees a balance of zero and is
    /// refused. Partial payments are unaffected: each one only ever shrinks
    /// the balance the next is measured against, so $200 then $300 on a $500
    /// bill both pass.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException"><paramref name="amount"/> exceeds the order's outstanding balance.</exception>
    private async Task RequireWithinOutstandingBalanceAsync(OrderId orderId, decimal amount, CancellationToken cancellationToken)
    {
        var lines = await orderLineRepository.GetByOrderIdAsync(orderId, cancellationToken);
        var discounts = await discountRepository.GetByOrderIdAsync(orderId, cancellationToken);
        var serviceCharges = await serviceChargeRepository.GetByOrderIdAsync(orderId, cancellationToken);
        var payments = await paymentRepository.GetByOrderIdAsync(orderId, cancellationToken);

        var totals = OrderTotalsCalculator.Calculate(
            lines.Select(OrderLineDto.FromDomain).ToList(),
            discounts.Select(DiscountDto.FromDomain).ToList(),
            serviceCharges.Select(ServiceChargeDto.FromDomain).ToList(),
            payments.Select(PaymentDto.FromDomain).ToList());

        if (amount > totals.Balance)
        {
            throw new InvalidOperationException(
                $"This payment of {amount:N2} is more than the {Math.Max(totals.Balance, 0m):N2} still outstanding on this bill.\n\n" +
                $"The bill totals {totals.GrandTotal:N2} and {totals.PaidTotal:N2} has already been paid. " +
                $"If a payment was just recorded, the bill may already be settled - check the payment history before trying again.");
        }
    }
}
