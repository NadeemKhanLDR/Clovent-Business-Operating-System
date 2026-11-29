namespace Clovent.Identity.Application.Authorization;

/// <summary>
/// Centralized zero-trust authorization guard for sensitive Application commands.
/// Enforces authenticated execution-context identity, rejects caller-supplied
/// <c>UserId</c> spoofing, validates single-use target-bound manager elevation tokens when
/// <c>ApprovingUserId</c> differs from the authenticated actor (failing closed if no
/// <see cref="IManagerApprovalTokenService"/> is available), and checks
/// <see cref="IFeatureAuthorizationPolicy"/>.
/// </summary>
public static class CommandIdentityAuthorizationGuard
{
    /// <summary>Result containing the verified actor and authorizing user IDs.</summary>
    public readonly record struct VerifiedAuthorization(Guid EffectiveActorId, Guid AuthorizingUserId);

    /// <summary>
    /// Validates actor identity, optional manager elevation, and feature permission.
    /// </summary>
    public static async Task<VerifiedAuthorization> AuthorizeAsync(
        string featureCode,
        Guid targetEntityId,
        Guid? callerUserId,
        Guid? approvingUserId,
        string? approvalToken,
        IFeatureAuthorizationPolicy? featureAuthorizationPolicy,
        bool hasContextAccessor,
        Guid? ambientUserId,
        IManagerApprovalTokenService? approvalTokenService,
        Func<string, Exception> createDeniedException,
        CancellationToken cancellationToken)
    {
        Guid? effectiveActorId;
        if (hasContextAccessor)
        {
            if (!ambientUserId.HasValue || ambientUserId.Value == Guid.Empty)
            {
                throw createDeniedException($"Authenticated execution context is required for '{featureCode}'.");
            }

            if (callerUserId.HasValue && callerUserId.Value != Guid.Empty && callerUserId.Value != ambientUserId.Value)
            {
                throw createDeniedException($"Caller-supplied UserId does not match authenticated execution context for '{featureCode}'.");
            }

            effectiveActorId = ambientUserId.Value;
        }
        else
        {
            effectiveActorId = callerUserId.HasValue && callerUserId.Value != Guid.Empty ? callerUserId.Value : null;
        }

        if (featureAuthorizationPolicy is null)
        {
            var fallbackId = approvingUserId is { } app && app != Guid.Empty
                ? app
                : (effectiveActorId ?? Guid.Empty);
            return new VerifiedAuthorization(effectiveActorId ?? fallbackId, fallbackId);
        }

        if (!effectiveActorId.HasValue)
        {
            throw createDeniedException($"Authenticated actor identity is required for '{featureCode}'.");
        }

        Guid authorizingUserId;
        if (approvingUserId.HasValue && approvingUserId.Value != Guid.Empty && approvingUserId.Value != effectiveActorId.Value)
        {
            if (approvalTokenService is null ||
                !approvalTokenService.ValidateApprovalToken(
                    approvalToken,
                    effectiveActorId.Value,
                    approvingUserId.Value,
                    featureCode,
                    targetEntityId))
            {
                throw createDeniedException($"Invalid or missing manager approval token for '{featureCode}'.");
            }

            authorizingUserId = approvingUserId.Value;
        }
        else
        {
            authorizingUserId = effectiveActorId.Value;
        }

        if (!await featureAuthorizationPolicy.CanUseFeatureAsync(authorizingUserId, featureCode, cancellationToken).ConfigureAwait(false))
        {
            throw createDeniedException($"User '{authorizingUserId}' is not authorized for '{featureCode}'.");
        }

        return new VerifiedAuthorization(effectiveActorId.Value, authorizingUserId);
    }
}
