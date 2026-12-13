using Clovent.Authentication.Application.Sessions.Commands;
using Clovent.Desktop.Login;
using Clovent.Desktop.Restaurant.Attendance;
using Clovent.Desktop.Restaurant.Services;
using Clovent.Desktop.Sessions;
using Clovent.Restaurant.Application.Attendance.Commands;
using Clovent.Restaurant.Application.Attendance.Dtos;
using Clovent.Restaurant.Application.Attendance.Services;
using Clovent.Restaurant.Application.Shifts.Dtos;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clovent.Desktop.Tests.Login;

public sealed class SignInTimeClockTests
{
    private static readonly LoginRequest Request = new("test-employee", null, "0000", RememberMe: true);

    [Theory]
    [InlineData(false, "Punch In")]
    [InlineData(true, "Punch Out")]
    public async Task RecordsOnlyTheConfirmedActionAndEndsTheSession(bool alreadyPunchedIn, string action)
    {
        using var fixture = new Fixture(alreadyPunchedIn);

        var result = await fixture.Clock.RunAsync(Request, () => true, (caption, status) =>
        {
            Assert.Equal(action, caption);
            Assert.Contains("Test Employee", status);
            Assert.Empty(fixture.Handlers.Punches);
            return true;
        });

        Assert.True(result.Succeeded);
        Assert.Contains($"{action} recorded at", result.Message);
        var command = Assert.Single(fixture.Handlers.Punches);
        if (alreadyPunchedIn)
        {
            var punch = Assert.IsType<PunchOutCommand>(command);
            Assert.Equal(fixture.UserId, punch.UserId);
            Assert.Equal(fixture.TerminalId, punch.TerminalId);
        }
        else
        {
            var punch = Assert.IsType<PunchInCommand>(command);
            Assert.Equal(fixture.UserId, punch.UserId);
            Assert.Equal(fixture.BranchId, punch.BranchId);
            Assert.Equal(fixture.TerminalId, punch.TerminalId);
        }

        Assert.False(fixture.Login.RememberMe);
        Assert.False(fixture.Session.IsAuthenticated);
        Assert.Equal(fixture.SessionId, Assert.Single(fixture.Handlers.EndedSessions));
    }

    [Fact]
    public async Task FailedAuthenticationNeverOffersOrRecordsAPunch()
    {
        using var fixture = new Fixture();
        fixture.Login.AcceptCredentials = false;

        var result = await fixture.Clock.RunAsync(Request, () => true, UnexpectedConfirmation);

        Assert.False(result.Succeeded);
        Assert.Equal("Invalid credentials.", result.Message);
        Assert.Empty(fixture.Handlers.Punches);
        Assert.Empty(fixture.Handlers.EndedSessions);
        Assert.False(fixture.Session.IsAuthenticated);
    }

    [Fact]
    public async Task RepeatedSubmissionIsIgnoredAndClosingWhileWaitingStillCleansUp()
    {
        using var fixture = new Fixture();
        var authentication = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Login.PendingAuthentication = authentication.Task;
        var continueRequested = true;
        var first = fixture.Clock.RunAsync(Request, () => continueRequested, UnexpectedConfirmation);
        Assert.False(first.IsCompleted);

        var duplicate = await fixture.Clock.RunAsync(Request, () => true, UnexpectedConfirmation);
        Assert.Null(duplicate.Message);
        Assert.Equal(1, fixture.Login.Calls);

        continueRequested = false;
        authentication.SetResult();
        var result = await first.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.False(result.Succeeded);
        Assert.Empty(fixture.Handlers.Punches);
        Assert.Equal(fixture.SessionId, Assert.Single(fixture.Handlers.EndedSessions));
        Assert.False(fixture.Session.IsAuthenticated);
    }

    [Fact]
    public async Task DecliningThePunchEndsTheSessionWithoutWritingAttendance()
    {
        using var fixture = new Fixture();

        var result = await fixture.Clock.RunAsync(Request, () => true, (_, _) => false);

        Assert.False(result.Succeeded);
        Assert.Empty(fixture.Handlers.Punches);
        Assert.Equal(fixture.SessionId, Assert.Single(fixture.Handlers.EndedSessions));
        Assert.False(fixture.Session.IsAuthenticated);
    }

    [Fact]
    public async Task SaveFailureIsReportedAndTheSessionStillEnds()
    {
        using var fixture = new Fixture();
        fixture.Handlers.FailPunch = true;

        var result = await fixture.Clock.RunAsync(Request, () => true, (_, _) => true);

        Assert.False(result.Succeeded);
        Assert.Contains("Unable to complete", result.Message);
        Assert.Equal(fixture.SessionId, Assert.Single(fixture.Handlers.EndedSessions));
        Assert.False(fixture.Session.IsAuthenticated);
    }

    private static bool UnexpectedConfirmation(string action, string status) =>
        throw new InvalidOperationException("Confirmation was unexpected.");

    private sealed class Fixture : IDisposable
    {
        private readonly ServiceProvider _provider;
        public Guid UserId { get; } = Guid.NewGuid();
        public Guid SessionId { get; } = Guid.NewGuid();
        public Guid TerminalId { get; } = Guid.NewGuid();
        public Guid BranchId { get; } = Guid.NewGuid();
        public CurrentSession Session { get; } = new();
        public FakeLogin Login { get; }
        public Handlers Handlers { get; }
        public SignInTimeClock Clock { get; }

        public Fixture(bool alreadyPunchedIn = false)
        {
            var now = new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
            var record = new AttendanceSessionDto(Guid.NewGuid(), UserId, "Test Employee", BranchId, "Test Branch",
                TerminalId, null, now, null, "Open", null, TimeSpan.Zero, now, now);
            Login = new(Session, UserId, SessionId);
            Handlers = new(record);
            _provider = new ServiceCollection()
                .AddSingleton<IAttendanceAccessService>(new FakeAttendance(alreadyPunchedIn ? record : null))
                .AddSingleton<ITerminalResolutionService>(new FakeTerminal(TerminalId, BranchId))
                .AddScoped<IMediator>(provider => new Mediator(provider))
                .AddSingleton<IRequestHandler<PunchInCommand, AttendanceSessionDto>>(Handlers)
                .AddSingleton<IRequestHandler<PunchOutCommand, AttendanceSessionDto>>(Handlers)
                .AddSingleton<IRequestHandler<LogOutSessionCommand>>(Handlers)
                .BuildServiceProvider();
            Clock = new(Login, Session, _provider.GetRequiredService<IServiceScopeFactory>());
        }

        public void Dispose() => _provider.Dispose();
    }

    private sealed class FakeLogin(CurrentSession session, Guid userId, Guid sessionId) : ILoginService
    {
        public bool AcceptCredentials { get; set; } = true;
        public bool RememberMe { get; private set; }
        public int Calls { get; private set; }
        public Task PendingAuthentication { get; set; } = Task.CompletedTask;

        public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
        {
            Calls++;
            RememberMe = request.RememberMe;
            await PendingAuthentication;
            if (!AcceptCredentials) return LoginResult.Failure("Invalid credentials.");
            session.SignIn(userId, sessionId, "Test Employee");
            return LoginResult.Success();
        }
    }

    private sealed class FakeAttendance(AttendanceSessionDto? record) : IAttendanceAccessService
    {
        public Task<AttendanceSessionDto?> GetOpenSessionAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(record);

        public Task<ShiftDto?> GetActiveShiftForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<ShiftDto?>(null);
    }

    private sealed class FakeTerminal(Guid terminalId, Guid branchId) : ITerminalResolutionService
    {
        public Task<TerminalResolutionResult> ResolveCurrentTerminalAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new TerminalResolutionResult(true, TerminalId: terminalId, BranchId: branchId, BranchName: "Test Branch"));
    }

    private sealed class Handlers(AttendanceSessionDto record) :
        IRequestHandler<PunchInCommand, AttendanceSessionDto>,
        IRequestHandler<PunchOutCommand, AttendanceSessionDto>,
        IRequestHandler<LogOutSessionCommand>
    {
        public bool FailPunch { get; set; }
        public List<object> Punches { get; } = [];
        public List<Guid> EndedSessions { get; } = [];

        public Task<AttendanceSessionDto> Handle(PunchInCommand request, CancellationToken cancellationToken)
        {
            if (FailPunch) throw new InvalidOperationException("Simulated write failure.");
            Punches.Add(request);
            return Task.FromResult(record);
        }

        public Task<AttendanceSessionDto> Handle(PunchOutCommand request, CancellationToken cancellationToken)
        {
            Punches.Add(request);
            return Task.FromResult(record with { PunchOutAtUtc = record.PunchInAtUtc.AddHours(8) });
        }

        public Task Handle(LogOutSessionCommand request, CancellationToken cancellationToken)
        {
            EndedSessions.Add(request.SessionId);
            return Task.CompletedTask;
        }
    }
}
