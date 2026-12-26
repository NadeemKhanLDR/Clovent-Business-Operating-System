using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.Shifts.Dtos;
using Clovent.Restaurant.Application.Shifts.Services;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Shifts;
using MediatR;

namespace Clovent.Restaurant.Application.Shifts.Commands;

/// <summary>Command to balance and close an active cash register shift session.</summary>
public sealed record CloseShiftCommand(
    Guid ShiftId,
    decimal CountedCash,
    string? VarianceReason = null,
    string? Notes = null,
    decimal? ReviewedExpected = null,
    decimal? HandedOver = null) : IRequest<ShiftSummaryDto>;

/// <summary>Handles <see cref="CloseShiftCommand"/>.</summary>
public sealed class CloseShiftCommandHandler(
    IShiftRepository shiftRepository,
    IPaymentRepository paymentRepository,
    IPaymentMethodRepository paymentMethodRepository,
    IActivityLogEntryRepository activityLogRepository,
    Clovent.Restaurant.Customers.ICustomerLedgerEntryRepository? ledgerRepository = null,
    Clovent.Restaurant.Outbox.IOutboxRepository? outboxRepository = null,
    Clovent.Restaurant.Refunds.IRefundRepository? refundRepository = null,
    IDrawerAccess? access = null,
    Clovent.Restaurant.Orders.IOrderRepository? orders = null,
    Microsoft.Extensions.Options.IOptions<Clovent.Platform.Sync.SyncTransportOptions>? syncOptions = null) : IRequestHandler<CloseShiftCommand, ShiftSummaryDto>
{
    /// <inheritdoc/>
    public async Task<ShiftSummaryDto> Handle(CloseShiftCommand request, CancellationToken cancellationToken)
    {
        var shiftId = new ShiftId(request.ShiftId);
        var shift = await shiftRepository.GetByIdAsync(shiftId, cancellationToken)
            ?? throw new NotFoundException(nameof(Shift), request.ShiftId);

        if (shift.Status != ShiftStatus.Open)
        {
            throw new InvalidOperationException($"Shift #{shift.ShiftNumber} cannot be closed because its status is {shift.Status}.");
        }

        if (access != null) await access.DemandAsync("close", cancellationToken);
        if (request.CountedCash < 0 || decimal.Round(request.CountedCash, 2) != request.CountedCash)
            throw new ArgumentException("Enter a valid counted amount.");
        if (request.HandedOver is decimal handed && (handed < 0 || handed > request.CountedCash || decimal.Round(handed, 2) != handed))
            throw new ArgumentException("Owner handover cannot exceed the physical count.");
        var summary = await new Queries.GetShiftSummaryQueryHandler(shiftRepository, paymentRepository,
            paymentMethodRepository, ledgerRepository, refundRepository)
            .Handle(new Queries.GetShiftSummaryQuery(request.ShiftId), cancellationToken);
        var expectedCash = summary.ExpectedCash;
        if (request.ReviewedExpected.HasValue && expectedCash != request.ReviewedExpected)
            throw new InvalidOperationException("Drawer activity changed. Reopen reconciliation and count again.");
        if (orders != null)
        {
            var pending = await orders.GetOpenAsync(cancellationToken);
            var paymentOrders = (await paymentRepository.GetByShiftIdAsync(shiftId, cancellationToken))
                .Where(p => !p.IsVoided).Select(p => p.OrderId).ToHashSet();
            if (pending.Any(o => paymentOrders.Contains(o.Id)))
                throw new InvalidOperationException("Settle or hold the partially paid order before closing this shift.");
        }
        if (expectedCash != request.CountedCash)
        {
            if (string.IsNullOrWhiteSpace(request.VarianceReason) || request.VarianceReason.Trim() == "Balanced / No Variance")
                throw new ArgumentException("Explain the difference before closing.");
            if (access != null) await access.DemandAsync("overridevariance", cancellationToken);
        }
        if (request.HandedOver.HasValue)
        {
            if (access != null && request.HandedOver.Value > 0) await access.DemandAsync("cashmovement", cancellationToken);
            shift.AddCashMovement(CashMovementType.ClosingHandover, request.HandedOver.Value, "Owner handover after count",
                access is null ? shift.CashierId : new Clovent.Identity.Users.UserId(access.OperatorId));
        }

        // Domain close handles variance calculation and validation
        shift.Close(request.CountedCash, expectedCash, request.VarianceReason, request.Notes);

        await shiftRepository.UpdateAsync(shift, cancellationToken);

        // Audit log
        var activity = ActivityLogEntry.Record(
            "ShiftClosed",
            $"Closed Shift #{shift.ShiftNumber}. Expected: {expectedCash:N2}, Counted: {request.CountedCash:N2}, Variance: {shift.CashVariance:N2}, Operator: {access?.OperatorId}, Handed over: {request.HandedOver:N2}",
            shift.CashierName,
            Environment.MachineName);
        await activityLogRepository.AddAsync(activity, cancellationToken);

        var movementDtos = shift.CashMovements.Select(CashMovementDto.FromDomain).ToList();

        var shouldEnqueueShiftSync = outboxRepository != null &&
            (syncOptions?.Value is not { } sync ||
             (sync.DeploymentMode == Clovent.Platform.Sync.SyncDeploymentMode.Connected && sync.Enabled));

        if (shouldEnqueueShiftSync && outboxRepository != null)
        {
            var syncPayload = new Clovent.Restaurant.Application.Outbox.Dtos.ShiftSummaryDeltaSyncPayload(
                TerminalId: shift.TerminalId.Value,
                BranchId: shift.BranchId.Value,
                ShiftNumber: shift.ShiftNumber,
                CashierId: shift.CashierId.Value,
                CashierName: shift.CashierName,
                OpenedAtUtc: shift.OpenedAtUtc,
                ClosedAtUtc: shift.ClosedAtUtc,
                StartingCash: shift.StartingCash,
                CountedCash: shift.CountedCash,
                ExpectedCash: shift.ExpectedCash,
                CashVariance: shift.CashVariance,
                NetSales: summary.TotalSales - summary.TotalRefunds,
                TotalOrdersCount: summary.TotalTransactions,
                TimestampUtc: DateTimeOffset.UtcNow);

            var syncMsg = Clovent.Restaurant.Outbox.OutboxMessage.Create(
                messageType: Clovent.Restaurant.Outbox.OutboxMessageType.ShiftSummaryDeltaSync,
                aggregateType: "Shift",
                aggregateId: shift.Id.Value.ToString(),
                correlationId: Guid.NewGuid().ToString(),
                payload: System.Text.Json.JsonSerializer.Serialize(syncPayload),
                idempotencyKey: $"shift-summary:{shift.BranchId.Value}:{shift.TerminalId.Value}:{shift.ShiftNumber}");

            await outboxRepository.AddAsync(syncMsg, cancellationToken);
        }

        return summary with
        {
            Shift = ShiftDto.FromDomain(shift),
            CountedCash = shift.CountedCash,
            Variance = shift.CashVariance,
            CashMovements = movementDtos
        };
    }
}
