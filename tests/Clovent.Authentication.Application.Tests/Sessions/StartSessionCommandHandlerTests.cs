using Clovent.Authentication.Application.Sessions;
using Clovent.Authentication.Application.Sessions.Commands;
using Clovent.Authentication.Application.Tests.TestSupport;
using Clovent.Authentication.RefreshSessions;
using Clovent.Authentication.Sessions;
using Clovent.Identity.Users;
using Xunit;

namespace Clovent.Authentication.Application.Tests.Sessions;

public class StartSessionCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_ValidRequest_PersistsAndReturnsSessionDto()
    {
        var repository = new FakeSessionRepository();
        var handler = new StartSessionCommandHandler(repository, new FakeTimeProvider(Now));
        var userId = Guid.NewGuid();

        var dto = await handler.Handle(new StartSessionCommand(userId), CancellationToken.None);

        Assert.Equal(userId, dto.UserId);
        Assert.Equal("Active", dto.Status);
        var stored = await repository.GetByIdAsync(new Clovent.Authentication.Sessions.SessionId(dto.SessionId));
        Assert.NotNull(stored);
    }

    [Fact]
    public async Task Handle_NoIdleTimeoutSpecified_UsesDefault()
    {
        var handler = new StartSessionCommandHandler(new FakeSessionRepository(), new FakeTimeProvider(Now));

        var dto = await handler.Handle(new StartSessionCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(Now.AddMinutes(30), dto.ExpiresAtUtc);
    }

    [Fact]
    public async Task Handle_CustomIdleTimeout_IsHonored()
    {
        var handler = new StartSessionCommandHandler(new FakeSessionRepository(), new FakeTimeProvider(Now));

        var dto = await handler.Handle(new StartSessionCommand(Guid.NewGuid(), TimeSpan.FromHours(2)), CancellationToken.None);

        Assert.Equal(Now.AddHours(2), dto.ExpiresAtUtc);
    }

    [Fact]
    public async Task Handle_InvalidIpAddress_Throws()
    {
        var handler = new StartSessionCommandHandler(new FakeSessionRepository(), new FakeTimeProvider(Now));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.Handle(new StartSessionCommand(Guid.NewGuid(), IpAddress: "not-an-ip"), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_AutomaticallyExpiresOverdueActiveSessions_WithoutAffectingValidOnes()
    {
        var repository = new FakeSessionRepository();
        var overdue = Clovent.Authentication.Sessions.Session.Start(
            new Clovent.Identity.Users.UserId(Guid.NewGuid()),
            TimeSpan.FromMinutes(30),
            Now.AddHours(-2));
        var stillValid = Clovent.Authentication.Sessions.Session.Start(
            new Clovent.Identity.Users.UserId(Guid.NewGuid()),
            TimeSpan.FromMinutes(30),
            Now.AddMinutes(-5));
        await repository.AddAsync(overdue);
        await repository.AddAsync(stillValid);

        var handler = new StartSessionCommandHandler(repository, new FakeTimeProvider(Now));
        var dto = await handler.Handle(new StartSessionCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(Clovent.Authentication.Sessions.SessionStatus.Expired, overdue.Status);
        Assert.Equal(Clovent.Authentication.Sessions.SessionStatus.Active, stillValid.Status);
        Assert.Equal("Active", dto.Status);
    }

    [Fact]
    public async Task Handle_OverdueSessionWithActiveRefreshSession_ExpiresSessionAndCascadesInvalidation()
    {
        var sessionRepository = new FakeSessionRepository();
        var refreshRepository = new FakeRefreshSessionRepository();
        var overdue = Session.Start(new UserId(Guid.NewGuid()), TimeSpan.FromMinutes(30), Now.AddHours(-2));
        var refresh = RefreshSession.Issue(overdue.Id, TimeSpan.FromDays(7), Now.AddHours(-2));
        await sessionRepository.AddAsync(overdue);
        await refreshRepository.AddAsync(refresh);

        var cascade = new SessionTerminationCascade(refreshRepository);
        var handler = new StartSessionCommandHandler(sessionRepository, new FakeTimeProvider(Now), cascade);

        var dto = await handler.Handle(new StartSessionCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(SessionStatus.Expired, overdue.Status);
        Assert.Equal(RefreshSessionStatus.Revoked, refresh.Status);
        Assert.Equal("Active", dto.Status);
    }

    [Fact]
    public async Task Handle_ValidSessionWithActiveRefreshSession_DoesNotExpireOrCascade()
    {
        var sessionRepository = new FakeSessionRepository();
        var refreshRepository = new FakeRefreshSessionRepository();
        var stillValid = Session.Start(new UserId(Guid.NewGuid()), TimeSpan.FromMinutes(30), Now.AddMinutes(-5));
        var refresh = RefreshSession.Issue(stillValid.Id, TimeSpan.FromDays(7), Now.AddMinutes(-5));
        await sessionRepository.AddAsync(stillValid);
        await refreshRepository.AddAsync(refresh);

        var cascade = new SessionTerminationCascade(refreshRepository);
        var handler = new StartSessionCommandHandler(sessionRepository, new FakeTimeProvider(Now), cascade);

        var dto = await handler.Handle(new StartSessionCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(SessionStatus.Active, stillValid.Status);
        Assert.Equal(RefreshSessionStatus.Active, refresh.Status);
        Assert.Equal("Active", dto.Status);
    }

    [Fact]
    public async Task Handle_ConcurrentlyTransitionedOverdueSession_DoesNotFailLoginOrDoubleCascade()
    {
        var overdue = Session.Start(new UserId(Guid.NewGuid()), TimeSpan.FromMinutes(30), Now.AddHours(-2));
        var touched = Session.Start(new UserId(Guid.NewGuid()), TimeSpan.FromMinutes(30), Now.AddHours(-2));
        var refreshForOverdue = RefreshSession.Issue(overdue.Id, TimeSpan.FromDays(7), Now.AddHours(-2));
        var refreshForTouched = RefreshSession.Issue(touched.Id, TimeSpan.FromDays(7), Now.AddHours(-2));

        // Simulate a concurrent logout and a concurrent touch happening after GetExpiredActiveAsync queried them.
        overdue.LogOut(Now.AddSeconds(-1));
        touched.Touch(Now.AddSeconds(-1));

        var sessionRepository = new RacingSessionRepository([overdue, touched]);
        var refreshRepository = new FakeRefreshSessionRepository();
        await refreshRepository.AddAsync(refreshForOverdue);
        await refreshRepository.AddAsync(refreshForTouched);

        var cascade = new SessionTerminationCascade(refreshRepository);
        var handler = new StartSessionCommandHandler(sessionRepository, new FakeTimeProvider(Now), cascade);

        var dto = await handler.Handle(new StartSessionCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal("Active", dto.Status);
        Assert.Equal(SessionStatus.LoggedOut, overdue.Status);
        Assert.Equal(RefreshSessionStatus.Active, refreshForOverdue.Status);
        Assert.Equal(SessionStatus.Active, touched.Status);
        Assert.Equal(RefreshSessionStatus.Active, refreshForTouched.Status);
    }

    [Fact]
    public async Task Handle_ConcurrentExpireDuringStart_DoesNotFailLogin()
    {
        var overdue = Session.Start(new UserId(Guid.NewGuid()), TimeSpan.FromMinutes(30), Now.AddHours(-2));
        overdue.Expire(Now);

        var sessionRepository = new RacingSessionRepository([overdue]);
        var handler = new StartSessionCommandHandler(sessionRepository, new FakeTimeProvider(Now));

        var dto = await handler.Handle(new StartSessionCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal("Active", dto.Status);
        Assert.Equal(SessionStatus.Expired, overdue.Status);
        Assert.Single(overdue.DomainEvents.OfType<Clovent.Authentication.Sessions.Events.SessionExpired>());
    }

    private sealed class RacingSessionRepository(IReadOnlyCollection<Session> staleOverdue) : ISessionRepository
    {
        private readonly List<Session> _added = [];

        public Task<Session?> GetByIdAsync(SessionId id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_added.FirstOrDefault(s => s.Id == id));

        public Task<IReadOnlyCollection<Session>> GetActiveByUserIdAsync(UserId userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<Session>>(_added.Where(s => s.UserId == userId && s.Status == SessionStatus.Active).ToList());

        public Task<IReadOnlyCollection<Session>> GetExpiredActiveAsync(DateTimeOffset nowUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult(staleOverdue);

        public Task AddAsync(Session session, CancellationToken cancellationToken = default)
        {
            _added.Add(session);
            return Task.CompletedTask;
        }
    }
}
