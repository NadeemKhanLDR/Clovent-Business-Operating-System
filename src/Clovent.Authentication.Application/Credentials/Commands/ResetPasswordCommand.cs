using Clovent.Authentication.Credentials;
using Clovent.Authentication.Passwords;
using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Users;
using Clovent.Platform.Execution;
using MediatR;

namespace Clovent.Authentication.Application.Credentials.Commands;

/// <summary>
/// Admin-initiated password reset: sets a new password without requiring
/// the current one. Enforces <c>users.resetpassword</c> at the application layer
/// when authorization services are wired.
/// </summary>
public sealed record ResetPasswordCommand(Guid UserId, string NewPassword) : IRequest, IRequireOrganizationScope;

/// <summary>Handles <see cref="ResetPasswordCommand"/>.</summary>
public sealed class ResetPasswordCommandHandler(
    IUserCredentialsRepository credentialsRepository,
    IPasswordHasher passwordHasher,
    IFeatureAuthorizationPolicy? featureAuthorizationPolicy = null,
    IExecutionContextAccessor? executionContextAccessor = null)
    : IRequestHandler<ResetPasswordCommand>
{
    /// <inheritdoc/>
    public async Task Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        if (featureAuthorizationPolicy is not null)
        {
            var actorId = executionContextAccessor?.Current?.UserId;
            if (!actorId.HasValue || actorId.Value == Guid.Empty ||
                !await featureAuthorizationPolicy.CanUseFeatureAsync(actorId.Value, "users.resetpassword", cancellationToken))
            {
                throw new UnauthorizedAccessException("Caller is not authorized to reset user passwords (missing 'users.resetpassword').");
            }
        }

        var userId = new UserId(request.UserId);
        var credentials = await credentialsRepository.GetByUserIdAsync(userId, cancellationToken);
        if (credentials is null)
        {
            // A user created via Clovent.Identity.Application's
            // CreateUserCommand has no UserCredentials row yet - that
            // bounded context has no dependency on Authentication and so
            // cannot create one itself (mirrors how
            // DevelopmentUserSeedStartupTask must create both separately).
            // Treating "no credentials yet" as "create them now" rather
            // than a NotFoundException means Reset Password also serves as
            // the first-password-set step for a brand-new user - confirmed
            // via manual verification this was otherwise an unhandled
            // exception on every newly created user.
            credentials = UserCredentials.Create(userId, DateTimeOffset.UtcNow);
            await credentialsRepository.AddAsync(credentials, cancellationToken);
        }

        var policyResult = PasswordPolicy.Default.Evaluate(request.NewPassword);
        if (!policyResult.IsSatisfied)
            throw AuthenticationDomainException.PasswordPolicyViolated(policyResult.Violations);

        var hash = PasswordHash.Create(passwordHasher.Hash(request.NewPassword));
        credentials.SetPassword(hash, DateTimeOffset.UtcNow);
    }
}
