using System;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Identity.Users;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.Shifts.Dtos;
using Clovent.Restaurant.Shifts;
using MediatR;

namespace Clovent.Restaurant.Application.Shifts.Commands;

/// <summary>Command to record cash added to (CashIn) or removed from (CashOut) the cash register drawer.</summary>
public sealed record RecordCashMovementCommand(
    Guid ShiftId,
    CashMovementType Type,
    decimal Amount,
    string Reason,
    Guid UserId,
    string? Notes = null, Guid? AttemptId = null) : IRequest<CashMovementDto>;

/// <summary>Handles <see cref="RecordCashMovementCommand"/>.</summary>
public sealed class RecordCashMovementCommandHandler(
    IShiftRepository shiftRepository,
    IActivityLogEntryRepository activityLogRepository,
    Services.IDrawerAccess? access = null) : IRequestHandler<RecordCashMovementCommand, CashMovementDto>
{
    /// <inheritdoc/>
    public async Task<CashMovementDto> Handle(RecordCashMovementCommand request, CancellationToken cancellationToken)
    {
        var shiftId = new ShiftId(request.ShiftId);
        var shift = await shiftRepository.GetByIdAsync(shiftId, cancellationToken)
            ?? throw new NotFoundException(nameof(Shift), request.ShiftId);

        if (shift.Status != ShiftStatus.Open)
        {
            throw new InvalidOperationException($"Cannot add cash movements to Shift #{shift.ShiftNumber} because it is {shift.Status}.");
        }

        if (!Enum.IsDefined(request.Type) || request.Type == CashMovementType.ClosingHandover ||
            decimal.Round(request.Amount, 2) != request.Amount)
            throw new ArgumentException("Invalid cash movement type or amount.");
        if (access != null)
        {
            if (access.OperatorId != request.UserId) throw new UnauthorizedAccessException();
            await access.DemandAsync("cashmovement", cancellationToken);
        }
        var userId = new UserId(request.UserId);
        CashMovementId? attempt = null;
        if (request.AttemptId is Guid id)
        {
            if (id == Guid.Empty) throw new ArgumentException("Invalid movement reference.");
            attempt = new CashMovementId(id);
            var prior = shift.CashMovements.SingleOrDefault(m => m.Id.Value == id);
            if (prior != null)
            {
                if (prior.Type != request.Type || prior.Amount != request.Amount || prior.UserId != userId ||
                    prior.Reason != request.Reason.Trim() || (prior.Notes ?? "") != (request.Notes?.Trim() ?? ""))
                    throw new InvalidOperationException("This movement was already saved with different details. Refresh the drawer.");
                return CashMovementDto.FromDomain(prior);
            }
        }
        var movement = shift.AddCashMovement(request.Type, request.Amount, request.Reason, userId, request.Notes, attempt);

        await shiftRepository.UpdateAsync(shift, cancellationToken);

        // Audit log
        var activity = ActivityLogEntry.Record(
            request.Type == CashMovementType.CashIn ? "CashIn" : "CashOut",
            $"Shift #{shift.ShiftNumber}, movement {movement.Id.Value}, operator {request.UserId}: {request.Type} {request.Amount:N2} - {request.Reason}",
            shift.CashierName,
            Environment.MachineName);
        await activityLogRepository.AddAsync(activity, cancellationToken);

        return CashMovementDto.FromDomain(movement);
    }
}
