namespace Clovent.Desktop.Sessions;

/// <summary>Default, in-memory <see cref="ICurrentSession"/> - a process-wide singleton, since a desktop app has exactly one signed-in user at a time.</summary>
public sealed class CurrentSession : ICurrentSession
{
#if DEBUG && CBOS_QA_DEBUG
    internal Guid? QaSessionId { get; set; }
    internal bool IsQaSession => IsAuthenticated && QaSessionId != null && QaSessionId == SessionId;
#endif

    /// <inheritdoc/>
    public bool IsAuthenticated { get; private set; }

    /// <inheritdoc/>
    public Guid? UserId { get; private set; }

    /// <inheritdoc/>
    public Guid? SessionId { get; private set; }

    /// <inheritdoc/>
    public string? DisplayName { get; private set; }

    /// <inheritdoc/>
    public string? UserName { get; private set; }

    /// <inheritdoc/>
    public event EventHandler? Changed;

    /// <inheritdoc/>
    public void SignIn(Guid userId, Guid sessionId, string displayName, string? userName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        UserId = userId;
        SessionId = sessionId;
        DisplayName = displayName;
        UserName = userName;
        IsAuthenticated = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc/>
    public void SignIn(Guid userId, Guid sessionId, string displayName)
        => SignIn(userId, sessionId, displayName, null);

    /// <inheritdoc/>
    public void SignOut()
    {
#if DEBUG && CBOS_QA_DEBUG
        QaSessionId = null;
#endif
        UserId = null;
        SessionId = null;
        DisplayName = null;
        UserName = null;
        IsAuthenticated = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
