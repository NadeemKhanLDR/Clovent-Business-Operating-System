using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Shifts;
using MediatR;

namespace Clovent.Restaurant.Application.Shifts.Commands;

/// <summary>Audited replacement of a mistaken opening amount, never an additional receipt.</summary>
public sealed record CorrectOpeningCommand(Guid ShiftId, decimal Original, decimal Amount, string Reason) : IRequest;

/// <summary>Requires both cash movement and variance override access.</summary>
public sealed class CorrectOpeningHandler(IShiftRepository shifts, IActivityLogEntryRepository audit,
    IServiceProvider services) : IRequestHandler<CorrectOpeningCommand>
{
    /// <inheritdoc/>
    public async Task Handle(CorrectOpeningCommand command, CancellationToken token)
    {
        var access = services.GetService(typeof(Services.IDrawerAccess)) as Services.IDrawerAccess
            ?? throw new UnauthorizedAccessException("Sign in as an authorized manager.");
        await access.DemandAsync("cashmovement", token);
        await access.DemandAsync("overridevariance", token);
        if (string.IsNullOrWhiteSpace(command.Reason)) throw new ArgumentException("A correction reason is required.");
        var shift = await shifts.GetByIdAsync(new ShiftId(command.ShiftId), token);
        if (shift == null || shift.StartingCash != command.Original)
            throw new InvalidOperationException("The drawer has changed. Reload before correcting.");
        shift.CorrectOpening(command.Amount);
        await shifts.UpdateAsync(shift, token);
        await audit.AddAsync(ActivityLogEntry.Record("OpeningCashCorrected",
            $"Shift #{shift.ShiftNumber}: {command.Original:N2} to {command.Amount:N2}. {command.Reason}",
            access.OperatorId.ToString(), Environment.MachineName), token);
    }
}
