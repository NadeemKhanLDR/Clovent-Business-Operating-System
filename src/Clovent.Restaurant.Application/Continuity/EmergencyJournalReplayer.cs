using System.Text.Json;
using Clovent.Domain;
using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Continuity;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.DomainServices;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Application.Outbox;
using Clovent.Restaurant.Application.Outbox.Dtos;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Orders.ValueObjects;
using Clovent.Restaurant.Outbox;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.ServiceCharges;
using Clovent.Restaurant.Tables;
using Microsoft.Extensions.Logging;

namespace Clovent.Restaurant.Application.Continuity;

/// <summary>
/// Replays transactions recorded locally in offline Continuity Mode into the primary database,
/// enforcing strict idempotency and cryptographic integrity checks.
/// </summary>
public sealed class EmergencyJournalReplayer : IEmergencyJournalReplayer
{
    private readonly IContinuityJournalStore _journalStore;
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderLineRepository _orderLineRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly IPaymentMethodRepository _paymentMethodRepository;
    private readonly IOutboxRepository? _outboxRepository;
    private readonly IOutboxProcessor? _outboxProcessor;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<EmergencyJournalReplayer>? _logger;
    private readonly Security.IFinancialCompanyScope? _financialScope;
    private readonly IContinuityReplayScopeValidator? _replayScope;
    private readonly IDiscountRepository? _discountRepository;
    private readonly IServiceChargeRepository? _serviceChargeRepository;

    /// <summary>Initializes a new instance of <see cref="EmergencyJournalReplayer"/>.</summary>
    public EmergencyJournalReplayer(
        IContinuityJournalStore journalStore,
        IOrderRepository orderRepository,
        IOrderLineRepository orderLineRepository,
        IPaymentRepository paymentRepository,
        IPaymentMethodRepository paymentMethodRepository,
        IUnitOfWork unitOfWork,
        IOutboxRepository? outboxRepository = null,
        IOutboxProcessor? outboxProcessor = null,
        ILogger<EmergencyJournalReplayer>? logger = null,
        IContinuityReplayScopeValidator? replayScope = null,
        Security.IFinancialCompanyScope? financialScope = null,
        IDiscountRepository? discountRepository = null,
        IServiceChargeRepository? serviceChargeRepository = null)
    {
        _journalStore = journalStore;
        _orderRepository = orderRepository;
        _orderLineRepository = orderLineRepository;
        _paymentRepository = paymentRepository;
        _paymentMethodRepository = paymentMethodRepository;
        _unitOfWork = unitOfWork;
        _outboxRepository = outboxRepository;
        _outboxProcessor = outboxProcessor;
        _logger = logger;
        _replayScope = replayScope;
        _financialScope = financialScope;
        _discountRepository = discountRepository;
        _serviceChargeRepository = serviceChargeRepository;
    }

    /// <inheritdoc />
    public async Task<EmergencyReplayResult> ReplayPendingAsync(CancellationToken cancellationToken = default)
    {
        var pending = await _journalStore.GetPendingReplayAsync(cancellationToken).ConfigureAwait(false);
        if (pending.Count == 0)
        {
            return new EmergencyReplayResult(0, 0, 0, 0, Array.Empty<string>());
        }

        var successCount = 0;
        var duplicateCount = 0;
        var failedCount = 0;
        var errors = new List<string>();
        var seenBatchIds = new HashSet<Guid>();

        try
        {
            EmergencyTransaction.ValidateChain(pending);
        }
        catch (ContinuityTamperException chainEx)
        {
            _logger?.LogWarning(chainEx,
                "Emergency journal chain validation detected a discontinuity or integrity issue across {Count} pending transaction(s); verifying each record individually.",
                pending.Count);
        }

        var paymentMethods = await _paymentMethodRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var cashMethod = paymentMethods.FirstOrDefault(p => p.Name.Value.Equals("Cash", StringComparison.OrdinalIgnoreCase))
                         ?? paymentMethods.FirstOrDefault();

        if (cashMethod == null)
        {
            const string msg = "Cannot replay emergency transactions: No active Cash payment method exists in the database.";
            _logger?.LogError(msg);
            return new EmergencyReplayResult(pending.Count, 0, 0, pending.Count, new[] { msg });
        }

        EmergencyTransaction? previousValidTx = null;
        foreach (var tx in pending)
        {
            var scopeAuthorized = false;
            var idempotencyKey = $"emergency:{tx.TransactionId}";
            try
            {
                if (!seenBatchIds.Add(tx.TransactionId))
                {
                    tx.ReconciliationStatus = ReconciliationStatus.Conflict;
                    tx.ReconciliationDetails = "Tamper check failed: Duplicate transaction identity detected within pending replay batch.";
                    await _journalStore.UpdateAsync(tx, cancellationToken).ConfigureAwait(false);
                    failedCount++;
                    errors.Add($"Transaction {tx.TransactionId} rejected: Duplicate transaction identity in pending batch.");
                    continue;
                }

                // Step 1: Verify cryptographic checksum and HMAC signature
                if (!tx.VerifyChecksum() || string.IsNullOrWhiteSpace(tx.HmacSignature) || !tx.VerifyHmacSignature())
                {
                    tx.ReconciliationStatus = ReconciliationStatus.Conflict;
                    tx.ReconciliationDetails = "Tamper check failed: Cryptographic checksum or HMAC signature does not match transaction payload.";
                    await _journalStore.UpdateAsync(tx, cancellationToken).ConfigureAwait(false);
                    failedCount++;
                    errors.Add($"Transaction {tx.TransactionId} rejected: Cryptographic verification mismatch.");
                    continue;
                }

                if (previousValidTx != null && string.Equals(previousValidTx.TerminalId, tx.TerminalId, StringComparison.OrdinalIgnoreCase))
                {
                    if (tx.SequenceNumber != previousValidTx.SequenceNumber + 1 ||
                        !string.Equals(tx.PreviousTransactionHash, previousValidTx.HmacSignature, StringComparison.OrdinalIgnoreCase))
                    {
                        _logger?.LogWarning(
                            "Journal continuity warning for terminal {TerminalId}: expected seq {ExpectedSeq} / prev hash {ExpectedHash}, found seq {ActualSeq} for transaction {TransactionId}.",
                            tx.TerminalId, previousValidTx.SequenceNumber + 1, previousValidTx.HmacSignature, tx.SequenceNumber, tx.TransactionId);
                    }
                }
                previousValidTx = tx;

                if (!ContinuityBusinessRules.CanAcceptTender(tx.PaymentType, out var tenderRejection))
                {
                    tx.ReconciliationStatus = ReconciliationStatus.Conflict;
                    tx.ReconciliationDetails = $"Forbidden offline payment type '{tx.PaymentType}': {tenderRejection}";
                    await _journalStore.UpdateAsync(tx, cancellationToken).ConfigureAwait(false);
                    failedCount++;
                    errors.Add($"Transaction {tx.TransactionId} rejected: {tenderRejection}");
                    continue;
                }

                if (_replayScope is not null)
                    await _replayScope.ValidateAsync(tx.WarehouseId, tx.BranchId, cancellationToken).ConfigureAwait(false);
                scopeAuthorized = true;

                // Step 2: Idempotency check against existing payments
                var existingPayment = await _paymentRepository.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken).ConfigureAwait(false);
                if (existingPayment != null)
                {
                    await ValidateDuplicateOwnershipAsync(existingPayment, tx, cancellationToken).ConfigureAwait(false);
                    tx.ReconciliationStatus = ReconciliationStatus.DuplicateIgnored;
                    tx.ReconciliationDetails = $"Transaction already exists in primary database as Payment {existingPayment.Id.Value}.";
                    tx.ReconciledAtUtc = DateTimeOffset.UtcNow;
                    await _journalStore.UpdateAsync(tx, cancellationToken).ConfigureAwait(false);
                    duplicateCount++;
                    continue;
                }

                var drawerId = tx.OrderSnapshot.ShiftId;
                if (_financialScope is not null || _replayScope is not null)
                {
                    if (_financialScope is null || drawerId is not Guid drawer || drawer == Guid.Empty)
                        throw new InvalidOperationException("A verified signed shift is required for replay. Reconcile the original record.");
                    await _financialScope.RequireOpenDrawerAsync(drawer, tx.WarehouseId, cancellationToken).ConfigureAwait(false);
                }

                // Step 3: Reconstruct Order and lines
                var orderType = Enum.TryParse<OrderType>(tx.OrderSnapshot.OrderType, true, out var parsedType)
                    ? parsedType
                    : OrderType.TakeAway;

                TableId? tableId = (orderType == OrderType.DineIn && tx.OrderSnapshot.TableId.HasValue)
                    ? new TableId(tx.OrderSnapshot.TableId.Value)
                    : null;

                var order = Order.Create(
                    orderType,
                    new WarehouseId(tx.WarehouseId),
                    tableId,
                    OrderNumber.Generate(tx.TimestampUtc));

                var effectiveNotes = string.IsNullOrWhiteSpace(tx.LocalReceiptNumber)
                    ? tx.OrderSnapshot.Notes
                    : (string.IsNullOrWhiteSpace(tx.OrderSnapshot.Notes)
                        ? $"[Continuity Receipt: {tx.LocalReceiptNumber}]"
                        : $"[Continuity Receipt: {tx.LocalReceiptNumber}] {tx.OrderSnapshot.Notes}");

                if (!string.IsNullOrWhiteSpace(effectiveNotes))
                {
                    order.SetNotes(effectiveNotes);
                }
                if (!string.IsNullOrWhiteSpace(tx.OrderSnapshot.CustomerNotes))
                {
                    order.SetCustomerNotes(tx.OrderSnapshot.CustomerNotes);
                }

                var replayedLines = new List<OrderLine>(tx.OrderSnapshot.Lines.Count);
                foreach (var lineSnapshot in tx.OrderSnapshot.Lines)
                {
                    var lineClass = lineSnapshot.TaxRatePercentage > 0m ? "Taxable" : "Exempt";
                    var lineCode = lineSnapshot.TaxRatePercentage > 0m ? $"PK-TAX-{lineSnapshot.TaxRatePercentage:0.##}" : "PK-EXEMPT";
                    var lineTaxableBase = CalculateLineTaxableBase(lineSnapshot);

                    var orderLine = OrderLine.FromEmergencySale(order.Id, lineSnapshot, lineClass, "PRA", lineCode);

                    orderLine.SetTaxSnapshot(
                        lineClass,
                        "PRA",
                        lineCode,
                        lineTaxableBase,
                        lineSnapshot.DiscountAmount,
                        lineSnapshot.TaxAmount,
                        "CBOS-TaxPolicy-NetOfDiscount-v1");

                    await _orderLineRepository.AddAsync(orderLine, cancellationToken).ConfigureAwait(false);
                    order.AddOrderLine(orderLine.Id);
                    replayedLines.Add(orderLine);
                }

                // Step 3b: Replay individual discounts and service charges if captured offline
                if (tx.OrderSnapshot.Discounts is { Count: > 0 } discountSnapshots)
                {
                    var lineSubtotal = tx.OrderSnapshot.Lines.Sum(l => MoneyRoundingPolicy.RoundMoney(l.Quantity * l.UnitPrice));
                    var discountsToApply = new List<Discount>(discountSnapshots.Count);
                    decimal requestedDiscountTotal = 0m;

                    foreach (var d in discountSnapshots)
                    {
                        if (!Enum.TryParse<DiscountType>(d.DiscountType, ignoreCase: true, out var discountType))
                        {
                            throw new InvalidOperationException(
                                $"Invalid discount type '{d.DiscountType}' in emergency transaction {tx.TransactionId}.");
                        }

                        var discount = Discount.Create(order.Id, discountType, d.Value, d.Reason);
                        discountsToApply.Add(discount);
                        requestedDiscountTotal += discountType == DiscountType.Percentage
                            ? MoneyRoundingPolicy.RoundMoney(lineSubtotal * d.Value / 100m)
                            : MoneyRoundingPolicy.RoundMoney(d.Value);
                    }

                    if (requestedDiscountTotal > lineSubtotal + 0.005m)
                    {
                        throw RestaurantDomainException.DiscountExceedsOrderSubtotal(order.Id, requestedDiscountTotal, lineSubtotal);
                    }

                    foreach (var discount in discountsToApply)
                    {
                        order.ApplyDiscount(discount.Id);
                        if (_discountRepository is not null)
                        {
                            await _discountRepository.AddAsync(discount, cancellationToken).ConfigureAwait(false);
                        }
                    }
                }

                if (tx.OrderSnapshot.ServiceCharges is { Count: > 0 } serviceChargeSnapshots)
                {
                    foreach (var sc in serviceChargeSnapshots)
                    {
                        if (!Enum.TryParse<ServiceChargeType>(sc.ServiceChargeType, ignoreCase: true, out var chargeType))
                        {
                            throw new InvalidOperationException(
                                $"Invalid service charge type '{sc.ServiceChargeType}' in emergency transaction {tx.TransactionId}.");
                        }

                        var serviceCharge = ServiceCharge.Create(order.Id, chargeType, sc.Value, sc.Reason);
                        order.ApplyServiceCharge(serviceCharge.Id);
                        if (_serviceChargeRepository is not null)
                        {
                            await _serviceChargeRepository.AddAsync(serviceCharge, cancellationToken).ConfigureAwait(false);
                        }
                    }
                }

                // Step 4: Record Payment
                var payment = Payment.Create(
                    order.Id,
                    cashMethod.Id,
                    tx.OrderSnapshot.GrandTotal,
                    drawerId.HasValue ? new Clovent.Restaurant.Shifts.ShiftId(drawerId.Value) : null,
                    idempotencyKey);

                await _paymentRepository.AddAsync(payment, cancellationToken).ConfigureAwait(false);
                order.RecordPayment(payment.Id);

                // Step 5: Complete order and create immutable receipt snapshot
                order.Complete();

                var snapshotItems = tx.OrderSnapshot.Lines.Select(l =>
                    new ReceiptSnapshotItem(
                        l.ProductVariantId,
                        l.Sku,
                        l.Name,
                        l.Quantity,
                        l.UnitPrice,
                        l.LineTotal,
                        l.Notes,
                        l.TaxRatePercentage > 0m ? "Taxable" : "Exempt",
                        l.TaxRatePercentage > 0m ? $"PK-TAX-{l.TaxRatePercentage:0.##}" : "PK-EXEMPT",
                        l.TaxRatePercentage,
                        l.TaxIsInclusive,
                        CalculateLineTaxableBase(l),
                        l.TaxAmount,
                        l.DiscountAmount)).ToList();

                var snapshotPayments = new List<ReceiptSnapshotPayment>
                {
                    new(tx.OrderSnapshot.GrandTotal, "Cash")
                };

                // A replayed offline sale is fully settled at replay time (the full grand total is
                // recorded as a Cash payment above), so the snapshot balance is zero. The frozen
                // offline RoundingAmount is not a payable balance. TotalTaxableBase is the sum of
                // the net-of-discount line bases (with inclusive tax extracted), matching the
                // line tax snapshots and CompleteOrderCommandHandler's ReceiptSnapshot.
                var totalTaxableBase = Clovent.Restaurant.DomainServices.MoneyRoundingPolicy.RoundMoney(
                    snapshotItems.Sum(i => i.TaxableBase));
                var totalExclusiveTax = Clovent.Restaurant.DomainServices.MoneyRoundingPolicy.RoundMoney(
                    snapshotItems.Where(i => !i.TaxIsInclusive).Sum(i => i.TaxAmount));
                var totalInclusiveTax = Clovent.Restaurant.DomainServices.MoneyRoundingPolicy.RoundMoney(
                    snapshotItems.Where(i => i.TaxIsInclusive).Sum(i => i.TaxAmount));

                var taxBreakdown = replayedLines
                    .GroupBy(l => (
                        l.TaxAuthority,
                        l.TaxCode,
                        l.TaxRatePercentage,
                        l.TaxClassification,
                        l.TaxIsInclusive))
                    .Select(g => new OrderTaxSummarySnapshot(
                        g.Key.TaxAuthority,
                        g.Key.TaxCode,
                        g.Key.TaxRatePercentage,
                        g.Key.TaxClassification,
                        g.Key.TaxIsInclusive,
                        Clovent.Restaurant.DomainServices.MoneyRoundingPolicy.RoundMoney(g.Sum(x => x.TaxableBase ?? 0m)),
                        Clovent.Restaurant.DomainServices.MoneyRoundingPolicy.RoundMoney(g.Sum(x => x.TaxAmount ?? 0m))))
                    .OrderBy(t => t.TaxCode, StringComparer.Ordinal)
                    .ThenBy(t => t.Authority, StringComparer.Ordinal)
                    .ThenBy(t => t.TaxClassification, StringComparer.Ordinal)
                    .ThenBy(t => t.TaxIsInclusive)
                    .ThenBy(t => t.RatePercentage)
                    .ToList();

                var effectiveOrgId = tx.OrganizationId is { } orgId && orgId != Guid.Empty ? orgId : (Guid?)null;
                var effectiveBranchId = tx.BranchId == Guid.Empty ? (Guid?)null : tx.BranchId;
                var effectiveTerminalId = tx.TerminalEntityId is { } termId && termId != Guid.Empty ? termId : (Guid?)null;

                var receiptSnapshot = new ReceiptSnapshot(
                    order.Id.Value,
                    order.OrderNumber.Value,
                    order.DailySalesNumber,
                    order.OrderType.ToString(),
                    tx.TimestampUtc,
                    snapshotItems,
                    tx.OrderSnapshot.Subtotal,
                    tx.OrderSnapshot.TaxTotal,
                    tx.OrderSnapshot.DiscountTotal,
                    tx.OrderSnapshot.ServiceChargeTotal,
                    tx.OrderSnapshot.GrandTotal,
                    0m,
                    snapshotPayments,
                    tx.CashierName,
                    tx.TerminalId,
                    tx.OrderSnapshot.CustomerNotes,
                    taxBreakdown,
                    "CBOS-TaxPolicy-NetOfDiscount-v1",
                    totalTaxableBase,
                    totalExclusiveTax,
                    totalInclusiveTax,
                    OrganizationId: effectiveOrgId,
                    BranchId: effectiveBranchId,
                    TerminalId: effectiveTerminalId);

                var snapshotJson = JsonSerializer.Serialize(receiptSnapshot);
                order.SetReceiptSnapshot(snapshotJson);
                await _orderRepository.AddAsync(order, cancellationToken).ConfigureAwait(false);

                // Step 6: Enqueue Outbox messages atomically
                if (_outboxRepository != null)
                {
                    var invPayload = JsonSerializer.Serialize(new Clovent.Restaurant.Application.Outbox.Dtos.InventoryPostingPayload(
                        order.Id.Value,
                        order.OrderNumber.Value,
                        tx.WarehouseId,
                        tx.OrderSnapshot.Lines
                            .Where(l => !string.Equals(l.ItemType, "Service", StringComparison.OrdinalIgnoreCase))
                            .Select(l => new Clovent.Restaurant.Application.Outbox.Dtos.InventoryPostingLineItem(
                                l.ProductVariantId,
                                l.Sku,
                                l.Name,
                                l.Quantity)).ToList()));
                    await _outboxRepository.AddAsync(OutboxMessage.Create(
                        OutboxMessageType.InventoryPosting,
                        "Order",
                        order.Id.Value.ToString(),
                        order.Id.Value.ToString(),
                        invPayload,
                        $"inv:{order.Id.Value}"), cancellationToken).ConfigureAwait(false);

                    var qbPayload = JsonSerializer.Serialize(new
                    {
                        OrderId = order.Id.Value,
                        OrderNumber = order.OrderNumber.Value,
                        TotalAmount = tx.OrderSnapshot.GrandTotal,
                        CustomerName = tx.CashierName,
                        CompletedAtUtc = tx.TimestampUtc
                    });
                    await _outboxRepository.AddAsync(OutboxMessage.Create(
                        OutboxMessageType.QuickBooksSync,
                        "Order",
                        order.Id.Value.ToString(),
                        order.Id.Value.ToString(),
                        qbPayload,
                        $"qb:{order.Id.Value}"), cancellationToken).ConfigureAwait(false);

                    var cloudPayload = JsonSerializer.Serialize(new
                    {
                        OrderId = order.Id.Value,
                        OrderNumber = order.OrderNumber.Value,
                        GrandTotal = tx.OrderSnapshot.GrandTotal,
                        SyncType = "OrderCompleted"
                    });
                    await _outboxRepository.AddAsync(OutboxMessage.Create(
                        OutboxMessageType.CloudSync,
                        "Order",
                        order.Id.Value.ToString(),
                        order.Id.Value.ToString(),
                        cloudPayload,
                        $"cloud:{order.Id.Value}"), cancellationToken).ConfigureAwait(false);

                    var analyticsPayload = JsonSerializer.Serialize(new
                    {
                        EventName = "OrderCompletedOfflineReplayed",
                        OrderId = order.Id.Value,
                        Total = tx.OrderSnapshot.GrandTotal,
                        ItemCount = tx.OrderSnapshot.Lines.Count,
                        ReplayedAtUtc = DateTimeOffset.UtcNow
                    });
                    await _outboxRepository.AddAsync(OutboxMessage.Create(
                        OutboxMessageType.AnalyticsEvent,
                        "Order",
                        order.Id.Value.ToString(),
                        order.Id.Value.ToString(),
                        analyticsPayload,
                        $"analytics:{order.Id.Value}"), cancellationToken).ConfigureAwait(false);

                    var printPayload = new ReceiptPrintPayload(
                        order.Id.Value,
                        order.OrderNumber.Value,
                        $"Receipt for Order {order.OrderNumber.Value} - Total {tx.OrderSnapshot.GrandTotal:N2}",
                        null,
                        snapshotJson,
                        null,
                        effectiveOrgId,
                        effectiveBranchId,
                        effectiveTerminalId);
                    await _outboxRepository.AddAsync(OutboxMessage.Create(
                        OutboxMessageType.ReceiptPrint,
                        "Order",
                        order.Id.Value.ToString(),
                        order.Id.Value.ToString(),
                        JsonSerializer.Serialize(printPayload),
                        $"print-{order.Id.Value}"), cancellationToken).ConfigureAwait(false);

                    var recPayload = new RecommendationLearningPayload(
                        order.Id.Value,
                        tx.OrderSnapshot.Lines.Select(l => l.ProductVariantId).ToList(),
                        tx.TimestampUtc);
                    await _outboxRepository.AddAsync(OutboxMessage.Create(
                        OutboxMessageType.RecommendationLearning,
                        "Order",
                        order.Id.Value.ToString(),
                        order.Id.Value.ToString(),
                        JsonSerializer.Serialize(recPayload),
                        $"rec-{order.Id.Value}"), cancellationToken).ConfigureAwait(false);
                }

                // Step 7: Commit primary DB transaction
                if (_replayScope is not null)
                {
                    scopeAuthorized = false;
                    await _replayScope.ValidateAsync(tx.WarehouseId, tx.BranchId, cancellationToken).ConfigureAwait(false);
                    scopeAuthorized = true;
                }
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

                // Step 8: Update local journal record
                tx.ReconciliationStatus = ReconciliationStatus.Replayed;
                tx.ReconciliationDetails = $"Replayed successfully as Order {order.OrderNumber.Value} ({order.Id.Value})" +
                    (string.IsNullOrWhiteSpace(tx.LocalReceiptNumber) ? string.Empty : $" [Local: {tx.LocalReceiptNumber}]");
                tx.ReconciledAtUtc = DateTimeOffset.UtcNow;
                await _journalStore.UpdateAsync(tx, cancellationToken).ConfigureAwait(false);

                successCount++;
                _logger?.LogInformation("Successfully replayed emergency transaction {TransactionId} as Order {OrderNumber}",
                    tx.TransactionId, order.OrderNumber.Value);
            }
            catch (UnauthorizedAccessException ex) when (!scopeAuthorized)
            {
                // An operator outside the journal's scope cannot change its reconciliation state.
                failedCount++;
                errors.Add($"Transaction {tx.TransactionId} remains pending: {ex.Message}");
            }
            catch (Exception ex)
            {
                // Concurrency & idempotency check: did a concurrent replay thread already commit this payment?
                try
                {
                    if (scopeAuthorized && _replayScope is not null)
                        await _replayScope.ValidateAsync(tx.WarehouseId, tx.BranchId, cancellationToken).ConfigureAwait(false);
                    var committedPayment = scopeAuthorized
                        ? await _paymentRepository.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken).ConfigureAwait(false)
                        : null;
                    if (committedPayment != null)
                    {
                        await ValidateDuplicateOwnershipAsync(committedPayment, tx, cancellationToken).ConfigureAwait(false);
                        tx.ReconciliationStatus = ReconciliationStatus.DuplicateIgnored;
                        tx.ReconciliationDetails = $"Transaction already committed by concurrent replay as Payment {committedPayment.Id.Value}.";
                        tx.ReconciledAtUtc = DateTimeOffset.UtcNow;
                        await _journalStore.UpdateAsync(tx, cancellationToken).ConfigureAwait(false);
                        duplicateCount++;
                        _logger?.LogInformation("Concurrent replay race resolved for {TransactionId}; successfully recovered as duplicate ignored.", tx.TransactionId);
                        continue;
                    }
                }
                catch (Exception recoveryEx)
                {
                    _logger?.LogWarning(recoveryEx, "Failed idempotency recovery check for transaction {TransactionId}", tx.TransactionId);
                }

                failedCount++;
                errors.Add($"Failed to replay {tx.TransactionId}: {ex.Message}");

                if (IsTransientReplayException(ex, cancellationToken))
                {
                    _logger?.LogWarning(ex,
                        "Transient failure while replaying emergency transaction {TransactionId}; keeping status as PendingReplay for retry.",
                        tx.TransactionId);
                    tx.ReconciliationStatus = ReconciliationStatus.PendingReplay;
                    tx.ReconciliationDetails = $"Transient replay failure (will retry): {ex.Message}";
                }
                else
                {
                    _logger?.LogError(ex, "Permanent failure while replaying emergency transaction {TransactionId}", tx.TransactionId);
                    tx.ReconciliationStatus = ReconciliationStatus.RequiresManagerReview;
                    tx.ReconciliationDetails = $"Replay exception: {ex.Message}";
                }

                await _journalStore.UpdateAsync(tx, cancellationToken).ConfigureAwait(false);
            }
        }

        _outboxProcessor?.TriggerImmediate();

        return new EmergencyReplayResult(
            pending.Count,
            successCount,
            duplicateCount,
            failedCount,
            errors.AsReadOnly());
    }

    private static decimal CalculateLineTaxableBase(EmergencyTransactionLine lineSnapshot) =>
        Clovent.Restaurant.DomainServices.MoneyRoundingPolicy.RoundMoney(
            lineSnapshot.TaxIsInclusive
                ? lineSnapshot.LineTotal - lineSnapshot.DiscountAmount - lineSnapshot.TaxAmount
                : lineSnapshot.LineTotal - lineSnapshot.DiscountAmount);

    private async Task ValidateDuplicateOwnershipAsync(Payment payment, EmergencyTransaction tx, CancellationToken ct)
    {
        if (_replayScope is null) return;
        var order = await _orderRepository.GetByIdAsync(payment.OrderId, ct).ConfigureAwait(false);
        if (order is null || order.WarehouseId.Value != tx.WarehouseId || order.Status != OrderStatus.Completed ||
            payment.IsVoided || payment.Amount != tx.OrderSnapshot.GrandTotal)
            throw new Clovent.Platform.Execution.ScopeMismatchException(
                "Replay identity belongs to a different warehouse or does not represent a completed matching payment.");
        await _replayScope.ValidateAsync(order.WarehouseId.Value, tx.BranchId, ct).ConfigureAwait(false);
    }

    private static bool IsTransientReplayException(Exception ex, CancellationToken callerToken)
    {
        Exception? current = ex;
        for (var depth = 0; current is not null && depth < 6; depth++, current = current.InnerException)
        {
            if (current is TimeoutException
                or IOException
                or System.Net.Http.HttpRequestException
                or System.Net.Sockets.SocketException
                or Clovent.Platform.Sync.NetworkOfflineException)
            {
                return true;
            }

            if (current is OperationCanceledException && !callerToken.IsCancellationRequested)
            {
                return true;
            }

            if (current is System.Data.Common.DbException dbEx && dbEx.IsTransient)
            {
                return true;
            }

            if (string.Equals(current.GetType().Name, "DbUpdateConcurrencyException", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
