namespace Clovent.Identity.Application.Authorization;

/// <summary>
/// Centralized zero-trust authorization guard for sensitive Application commands.
/// Enforces authenticated execution-context identity, rejects caller-supplied
/// <c>UserId</c> spoofing, and validates single-use target-bound tokens when supplied
/// or when <c>ApprovingUserId</c> differs from the authenticated actor (failing closed if no
/// <see cref="IManagerApprovalTokenService"/> is available), and checks
/// <see cref="IFeatureAuthorizationPolicy"/>.
/// </summary>
public static class CommandIdentityAuthorizationGuard
{
    /// <summary>Result containing the verified actor and authorizing user IDs.</summary>
    public readonly record struct VerifiedAuthorization(Guid EffectiveActorId, Guid AuthorizingUserId)
    {
        /// <summary>Whether the guard validated an explicit approval token.</summary>
        public bool HasVerifiedApproval { get; internal init; }
    }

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
        if (featureAuthorizationPolicy is null)
        {
            throw createDeniedException($"Feature authorization policy is required for '{featureCode}'.");
        }

        if (!hasContextAccessor || ambientUserId is not { } effectiveActorId || effectiveActorId == Guid.Empty)
        {
            throw createDeniedException($"Authenticated execution context is required for '{featureCode}'.");
        }

        if (callerUserId is { } suppliedId && suppliedId != Guid.Empty && suppliedId != effectiveActorId)
        {
            throw createDeniedException($"Caller-supplied UserId does not match authenticated execution context for '{featureCode}'.");
        }

        var authorizingUserId = approvingUserId is { } approverId && approverId != Guid.Empty
            ? approverId
            : effectiveActorId;
        var requiresApprovalToken = authorizingUserId != effectiveActorId || approvalToken is not null;
        if (requiresApprovalToken)
        {
            if (approvalTokenService is null ||
                !approvalTokenService.ValidateApprovalToken(
                    approvalToken,
                    effectiveActorId,
                    authorizingUserId,
                    featureCode,
                    targetEntityId))
            {
                throw createDeniedException($"Invalid or missing manager approval token for '{featureCode}'.");
            }
        }

        if (!await featureAuthorizationPolicy.CanUseFeatureAsync(authorizingUserId, featureCode, cancellationToken).ConfigureAwait(false))
        {
            throw createDeniedException($"User '{authorizingUserId}' is not authorized for '{featureCode}'.");
        }

        return new VerifiedAuthorization(effectiveActorId, authorizingUserId) { HasVerifiedApproval = requiresApprovalToken };
    }
}
