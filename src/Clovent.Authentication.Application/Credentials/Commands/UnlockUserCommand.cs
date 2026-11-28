using Clovent.Authentication.Credentials;
using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Users;
using Clovent.Platform.Execution;
using MediatR;

namespace Clovent.Authentication.Application.Credentials.Commands;

/// <summary>
/// Unlocks a locked-out user: resets the Authentication-side failed-attempt
/// counter and unlocks the Identity-side <c>User</c> via
/// <see cref="IIdentityUserService"/>. Enforces <c>users.unlock</c> at the
/// application layer when authorization services are wired.
/// </summary>
public sealed record UnlockUserCommand(Guid UserId) : IRequest, IRequireOrganizationScope;

/// <summary>Handles <see cref="UnlockUserCommand"/>.</summary>
public sealed class UnlockUserCommandHandler(
    IUserCredentialsRepository credentialsRepository,
    IIdentityUserService identityUserService,
    IFeatureAuthorizationPolicy? featureAuthorizationPolicy = null,
    IExecutionContextAccessor? executionContextAccessor = null)
    : IRequestHandler<UnlockUserCommand>
{
    /// <inheritdoc/>
    public async Task Handle(UnlockUserCommand request, CancellationToken cancellationToken)
    {
        if (featureAuthorizationPolicy is not null)
        {
            var actorId = executionContextAccessor?.Current?.UserId;
            if (!actorId.HasValue || actorId.Value == Guid.Empty ||
                !await featureAuthorizationPolicy.CanUseFeatureAsync(actorId.Value, "users.unlock", cancellationToken))
            {
                throw new UnauthorizedAccessException("Caller is not authorized to unlock user accounts (missing 'users.unlock').");
            }
        }

        var userId = new UserId(request.UserId);
        var credentials = await credentialsRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException(nameof(UserCredentials), userId);

        credentials.ResetFailedAttempts();
        await identityUserService.UnlockUserAsync(request.UserId, cancellationToken);
    }
}
