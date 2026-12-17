using Clovent.Authentication.Sessions;

namespace Clovent.Desktop.Dashboard;

/// <summary>Counts usable sessions even when expiry cleanup has not yet run.</summary>
public static class SessionDashboardCalculations
{
    /// <summary>Excludes sessions at or beyond their idle timeout.</summary>
    public static int CountActive(IEnumerable<Session> sessions, DateTimeOffset nowUtc) =>
        sessions.Count(s => s.Status == SessionStatus.Active && s.ExpiresAtUtc > nowUtc);
}
