using Clovent.Authentication.Application.Sessions.Dtos;
using Clovent.Authentication.Sessions;
using Clovent.Authentication.Shared.ValueObjects;
using Clovent.Identity.Users;
using MediatR;

namespace Clovent.Authentication.Application.Sessions.Commands;

/// <summary>Starts a new session for an already-authenticated user.</summary>
public sealed record StartSessionCommand(Guid UserId, TimeSpan? IdleTimeout = null, string? IpAddress = null) : IRequest<SessionDto>;

/// <summary>Handles <see cref="StartSessionCommand"/>.</summary>
public sealed class StartSessionCommandHandler(
    ISessionRepository sessionRepository,
    TimeProvider timeProvider,
    SessionTerminationCascade? cascade = null)
    : IRequestHandler<StartSessionCommand, SessionDto>
{
    private static readonly TimeSpan DefaultIdleTimeout = TimeSpan.FromMinutes(30);

    /// <inheritdoc/>
    public async Task<SessionDto> Handle(StartSessionCommand request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        // Automatically transition genuinely overdue active sessions through the domain lifecycle.
        // Guard against concurrent login/logout/touch races so a session transitioned by another
        // request never blocks a legitimate sign-in or triggers duplicate termination cascades.
        var overdueSessions = await sessionRepository.GetExpiredActiveAsync(now, cancellationToken);
        foreach (var overdue in overdueSessions)
        {
            if (overdue.Status != SessionStatus.Active || now < overdue.ExpiresAtUtc)
                continue;

            try
            {
                overdue.Expire(now);
            }
            catch (AuthenticationDomainException)
            {
                continue;
            }

            if (cascade is not null)
                await cascade.ApplyAsync(overdue.Id, now, cancellationToken);
        }

        var ipAddress = request.IpAddress is null ? null : IpAddress.Create(request.IpAddress);

        var session = Session.Start(
            new UserId(request.UserId),
            request.IdleTimeout ?? DefaultIdleTimeout,
            now,
            ipAddress);

        await sessionRepository.AddAsync(session, cancellationToken);

        return SessionDto.FromDomain(session);
    }
}
