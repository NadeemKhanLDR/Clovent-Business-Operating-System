using Clovent.Authentication.Application.Sessions.Commands;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Login;
using Clovent.Desktop.Restaurant.Services;
using Clovent.Desktop.Sessions;
using Clovent.Restaurant.Application.Attendance.Commands;
using Clovent.Restaurant.Application.Attendance.Services;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Clovent.Desktop.Restaurant.Attendance;

internal sealed record TimeClockResult(string? Message = null, bool Succeeded = false);

internal sealed class SignInTimeClock(
    ILoginService loginService,
    ICurrentSession currentSession,
    IServiceScopeFactory scopeFactory)
{
    private int _pending;

    internal async Task<TimeClockResult> RunAsync(
        LoginRequest request,
        Func<bool> canContinue,
        Func<string, string, bool> confirm, IWin32Window? owner = null)
    {
        if (Interlocked.CompareExchange(ref _pending, 1, 0) != 0) return new();

        try
        {
            if (currentSession.IsAuthenticated)
            {
                return new("Sign out before using the Time Clock from this screen.");
            }

            TimeClockResult result;
            bool sessionEnded;
            try
            {
                result = await AuthenticateAndPunchAsync(request, canContinue, confirm, owner);
            }
            catch (UnauthorizedAccessException)
            {
                result = new("You do not have permission to use the Time Clock.");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                LogFailure("Time Clock could not complete the request", ex);
                result = new("Unable to complete the Time Clock request. Check your attendance status before retrying.");
            }
            finally
            {
                sessionEnded = await EndTemporarySessionAsync();
            }

            if (sessionEnded) return result;

            const string warning = "The temporary session could not be closed on the server. Contact your administrator.";
            return new(result.Message is null ? warning : $"{result.Message}\n\n{warning}", result.Succeeded);
        }
        finally
        {
            Interlocked.Exchange(ref _pending, 0);
        }
    }

    private async Task<TimeClockResult> AuthenticateAndPunchAsync(
        LoginRequest request,
        Func<bool> canContinue,
        Func<string, string, bool> confirm, IWin32Window? owner = null)
    {
        var login = await loginService.LoginAsync(request with { RememberMe = false });
        if (!canContinue()) return new();
        if (!login.Succeeded) return new(login.ErrorMessage ?? "Sign in failed.");

        if (currentSession.UserId is not { } userId || userId == Guid.Empty)
        {
            return new("No authenticated employee was found.");
        }

        using var scope = scopeFactory.CreateScope();
        var services = scope.ServiceProvider;
        var attendance = services.GetRequiredService<IAttendanceAccessService>();
        var openSession = await attendance.GetOpenSessionAsync(userId);
        if (!canContinue()) return new();

        if (openSession is not null && await attendance.GetActiveShiftForUserAsync(userId) is not null)
        {
            return new("You are punched in and still have an open POS shift. Close that shift in POS before punching out.");
        }
        if (!canContinue()) return new();

        var terminal = await services.GetRequiredService<ITerminalResolutionService>().ResolveCurrentTerminalAsync();
        if (!canContinue()) return new();
        if (!terminal.IsConfigured || terminal.TerminalId is null ||
            terminal.BranchId is not { } branchId || branchId == Guid.Empty)
        {
            return new(terminal.ErrorMessage ?? "A configured terminal and branch are required to use the Time Clock.");
        }

        var name = currentSession.DisplayName ?? currentSession.UserName ?? "Employee";
        var action = openSession is null ? "Punch In" : "Punch Out";
        var status = openSession is null
            ? "You are currently punched out."
            : $"You punched in at {DateTimeDisplay.FormatDateTime(openSession.PunchInAtUtc)}.";
        if (openSession is null && owner != null)
        {
            using var dialog = new PunchInDialog(services.GetRequiredService<IMediator>(), currentSession,
                branchId, terminal.BranchName, terminal.TerminalId, terminal.WarehouseId);
            return dialog.ShowDialog(owner) == DialogResult.OK && dialog.Session is { } session
                ? new($"Punch In recorded at {DateTimeDisplay.FormatDateTime(session.PunchInAtUtc)}.", true)
                : new();
        }
        if (!confirm(action, $"{name}\n{status}") || !canContinue()) return new();

        var mediator = services.GetRequiredService<IMediator>();
        var recorded = openSession is null
            ? await mediator.Send(new PunchInCommand(userId, name, branchId, terminal.BranchName, terminal.TerminalId))
            : await mediator.Send(new PunchOutCommand(userId, name, terminal.TerminalId));

        var recordedAt = openSession is null ? recorded.PunchInAtUtc : recorded.PunchOutAtUtc!.Value;
        return new($"{action} recorded at {DateTimeDisplay.FormatDateTime(recordedAt)}.", Succeeded: true);
    }

    private async Task<bool> EndTemporarySessionAsync()
    {
        var sessionId = currentSession.SessionId;
        if (currentSession.IsAuthenticated) currentSession.SignOut();
        if (sessionId is null) return true;

        try
        {
            using var scope = scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new LogOutSessionCommand(sessionId.Value));
            return true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            LogFailure("Time Clock could not close its temporary session", ex);
            return false;
        }
    }

    private void LogFailure(string operation, Exception error)
    {
        using var scope = scopeFactory.CreateScope();
        scope.ServiceProvider.GetService<ILogger<SignInTimeClock>>()?
            .LogWarning("{Operation} ({ErrorType}).", operation, error.GetType().Name);
    }
}
