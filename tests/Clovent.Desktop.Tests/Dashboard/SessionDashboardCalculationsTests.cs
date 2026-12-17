using Clovent.Authentication.Sessions;
using Clovent.Identity.Users;
using Clovent.Desktop.Dashboard;
using Xunit;

namespace Clovent.Desktop.Tests.Dashboard;

public class SessionDashboardCalculationsTests
{
    [Fact]
    public void ExcludesElapsedSessionsWithoutChangingTheirStoredState()
    {
        var now = DateTimeOffset.UnixEpoch.AddDays(1);
        var user = new UserId(Guid.NewGuid());
        var sessions = new[] { -1, 0, 1 }.Select(seconds =>
            Session.Start(user, TimeSpan.FromMinutes(1), now.AddMinutes(-1).AddSeconds(seconds))).ToArray();
        Assert.Equal(1, SessionDashboardCalculations.CountActive(sessions, now));
        Assert.All(sessions, s => Assert.Equal(SessionStatus.Active, s.Status));
    }
}
