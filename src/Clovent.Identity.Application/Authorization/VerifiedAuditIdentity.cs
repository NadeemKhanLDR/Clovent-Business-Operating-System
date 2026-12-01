using Clovent.Identity.Users;

namespace Clovent.Identity.Application.Authorization;

/// <summary>Resolves audit labels from user IDs established by authorization.</summary>
public static class VerifiedAuditIdentity
{
    /// <summary>Returns the stored display name, or the verified ID when no user record is available.</summary>
    public static async Task<string> ResolveLabelAsync(
        Guid verifiedUserId, IUserRepository? users, CancellationToken cancellationToken)
    {
        var user = users is null
            ? null
            : await users.GetByIdAsync(new UserId(verifiedUserId), cancellationToken).ConfigureAwait(false);

        return user?.DisplayName.Value ?? verifiedUserId.ToString();
    }

    /// <summary>Returns an audit label for an explicitly verified approval.</summary>
    public static async Task<string?> ResolveApproverLabelAsync(
        CommandIdentityAuthorizationGuard.VerifiedAuthorization authorization,
        IUserRepository? users,
        CancellationToken cancellationToken)
    {
        return authorization.HasVerifiedApproval
            ? await ResolveLabelAsync(authorization.AuthorizingUserId, users, cancellationToken).ConfigureAwait(false)
            : null;
    }
}
