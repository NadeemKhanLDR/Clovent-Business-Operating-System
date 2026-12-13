using System;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Identity.Branches;
using Clovent.Identity.Users;
using Clovent.MasterData.Terminals;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.Attendance.Dtos;
using Clovent.Restaurant.Attendance;
using Clovent.Restaurant.Application.Shifts.Commands;
using Clovent.Restaurant.Application.Shifts.Services;
using Clovent.Restaurant.Shifts;
using MediatR;

namespace Clovent.Restaurant.Application.Attendance.Commands;

/// <summary>
/// Command to punch in (clock in) an employee for their working-time attendance.
/// POS entry supplies the configured warehouse. Ordinary attendance needs no drawer.
/// </summary>
public sealed record PunchInCommand(
    Guid UserId,
    string UserName,
    Guid BranchId,
    string? BranchName = null,
    Guid? TerminalId = null,
    string? Notes = null,
    decimal OpeningCash = 0m,
    Guid? DrawerWarehouseId = null) : IRequest<AttendanceSessionDto>;

/// <summary>Handles <see cref="PunchInCommand"/>.</summary>
public sealed class PunchInCommandHandler(
    IAttendanceSessionRepository attendanceRepository,
    IActivityLogEntryRepository activityLogRepository,
    IShiftRepository? shifts = null,
    IDrawerAccess? access = null) : IRequestHandler<PunchInCommand, AttendanceSessionDto>
{
    /// <inheritdoc/>
    public async Task<AttendanceSessionDto> Handle(PunchInCommand request, CancellationToken cancellationToken)
    {
        var userId = new UserId(request.UserId);

        // Invariant: User cannot punch in twice concurrently
        var openSession = await attendanceRepository.GetOpenSessionForUserAsync(userId, cancellationToken);
        if (openSession != null)
        {
            throw new InvalidOperationException(
                $"Employee '{request.UserName}' already has an active attendance session (Punched in at {openSession.PunchInAtUtc:u}).");
        }

        var nowUtc = DateTimeOffset.UtcNow;
        var terminalId = request.TerminalId.HasValue ? new TerminalId(request.TerminalId.Value) : (TerminalId?)null;

        var session = EmployeeAttendanceSession.Start(
            userId,
            request.UserName,
            new BranchId(request.BranchId),
            request.BranchName,
            terminalId,
            nowUtc,
            request.Notes);

        if (request.OpeningCash < 0 || request.OpeningCash > 9999999999999999.99m ||
            decimal.Round(request.OpeningCash, 2) != request.OpeningCash)
            throw new ArgumentException("Opening cash must be non-negative with at most two decimal places.");

        if (request.DrawerWarehouseId is { } warehouse)
        {
            if (warehouse == Guid.Empty || terminalId is null || shifts is null)
                throw new InvalidOperationException("Configure the register and warehouse before opening a drawer.");
            if (access != null)
            {
                if (access.OperatorId != request.UserId) throw new UnauthorizedAccessException();
                await access.DemandAsync("open", cancellationToken);
            }
            var existing = await shifts.GetActiveShiftForCashierAsync(userId, cancellationToken);
            if (existing is null)
            {
                // Direct handler call keeps both aggregates and both audit entries in one SaveChanges.
                await new OpenShiftCommandHandler(shifts, activityLogRepository).Handle(
                    new OpenShiftCommand(request.BranchId, warehouse, terminalId.Value.Value,
                        request.UserId, request.UserName, request.OpeningCash), cancellationToken);
            }
            else if (existing.TerminalId != terminalId.Value || existing.BranchId.Value != request.BranchId ||
                     existing.WarehouseId.Value != warehouse || request.OpeningCash != 0m)
                throw new InvalidOperationException($"Shift #{existing.ShiftNumber} already has an opening balance. Resume it without adding opening cash.");
        }
        else if (request.OpeningCash != 0m)
            throw new InvalidOperationException("Opening cash requires an assigned register and warehouse.");

        await attendanceRepository.AddAsync(session, cancellationToken);

        // Canonical audit log
        var activity = ActivityLogEntry.Record(
            "Employee Punched In",
            $"Employee '{request.UserName}' punched in at {nowUtc:yyyy-MM-dd HH:mm:ss} UTC" + (string.IsNullOrWhiteSpace(request.Notes) ? "" : $" (Notes: {request.Notes})"),
            request.UserName,
            Environment.MachineName);
        await activityLogRepository.AddAsync(activity, cancellationToken);

        return AttendanceSessionDto.FromDomain(session);
    }
}
