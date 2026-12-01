using System;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Identity.Application.Authorization;
using Xunit;

namespace Clovent.Identity.Application.Tests.Authorization;

/// <summary>
/// TASK-40 Phase 2: Verifies full cryptographic binding, single-use replay protection,
/// missing-key fail-closed behavior, and signing-key rotation for <see cref="IManagerApprovalTokenService"/>
/// and <see cref="CommandIdentityAuthorizationGuard"/>.
/// </summary>
public sealed class ApprovalTokenSecurityTests
{
    private sealed class MutableTimeProvider(DateTimeOffset initialUtc) : TimeProvider
    {
        private DateTimeOffset _utc = initialUtc;

        public override DateTimeOffset GetUtcNow() => _utc;

        public void Advance(TimeSpan delta) => _utc = _utc.Add(delta);
    }

    private sealed class StubFeaturePolicy(Func<Guid, string, bool> predicate) : IFeatureAuthorizationPolicy
    {
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(predicate(userId, featureCode));
    }

    [Theory]
    [InlineData("policy")]
    [InlineData("token service")]
    [InlineData("ambient user")]
    [InlineData("context accessor")]
    [InlineData("invalid token")]
    [InlineData("invalid self token")]
    public async Task Guard_DeniesWhenAnAuthorizationPrerequisiteIsMissingOrInvalid(string missing)
    {
        var actor = Guid.NewGuid();
        var manager = missing == "invalid self token" ? actor : Guid.NewGuid();
        var order = Guid.NewGuid();
        var tokens = new ManagerApprovalTokenService();
        var token = tokens.IssueApprovalToken(actor, manager, "pos.void", order);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CommandIdentityAuthorizationGuard.AuthorizeAsync(
                "pos.void", order, actor, manager, missing is "invalid token" or "invalid self token" ? "invalid" : token,
                missing == "policy" ? null : new StubFeaturePolicy((id, feature) => id == manager && feature == "pos.void"),
                missing != "context accessor", missing is "ambient user" or "context accessor" ? null : actor,
                missing == "token service" ? null : tokens, message => new UnauthorizedAccessException(message),
                CancellationToken.None));
    }

    [Fact]
    public async Task ApprovalToken_EnforcesAll10Phase2SecurityInvariants()
    {
        var requesterId = Guid.NewGuid();
        var otherRequesterId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var unauthorizedManagerId = Guid.NewGuid();
        var order1Id = Guid.NewGuid();
        var order2Id = Guid.NewGuid();

        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero));
        var keyProvider = new EphemeralApprovalSigningKeyProvider();
        var tokenService = new ManagerApprovalTokenService(keyProvider, clock);
        var policy = new StubFeaturePolicy((uid, feature) => uid == managerId && feature is "pos.void" or "pos.discount");

        // 1. Valid manager approval succeeds
        var validToken = tokenService.IssueApprovalToken(requesterId, managerId, "pos.void", order1Id);
        var auth = await CommandIdentityAuthorizationGuard.AuthorizeAsync(
            "pos.void",
            order1Id,
            requesterId,
            managerId,
            validToken,
            policy,
            hasContextAccessor: true,
            ambientUserId: requesterId,
            tokenService,
            msg => new UnauthorizedAccessException(msg),
            CancellationToken.None);
        Assert.Equal(requesterId, auth.EffectiveActorId);
        Assert.Equal(managerId, auth.AuthorizingUserId);
        Assert.True(auth.HasVerifiedApproval);

        // 5. Replayed token is rejected (even for identical requester, manager, feature, target)
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CommandIdentityAuthorizationGuard.AuthorizeAsync(
                "pos.void", order1Id, requesterId, managerId, validToken, policy, true, requesterId, tokenService,
                msg => new UnauthorizedAccessException(msg), CancellationToken.None));

        // 2. Forged approver identity (valid token issued for managerId, caller passes different ApprovingUserId)
        var tokenForManager = tokenService.IssueApprovalToken(requesterId, managerId, "pos.void", order1Id);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CommandIdentityAuthorizationGuard.AuthorizeAsync(
                "pos.void", order1Id, requesterId, Guid.NewGuid(), tokenForManager, policy, true, requesterId, tokenService,
                msg => new UnauthorizedAccessException(msg), CancellationToken.None));

        // 3. Missing approval token when elevating fails closed
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CommandIdentityAuthorizationGuard.AuthorizeAsync(
                "pos.void", order1Id, requesterId, managerId, null, policy, true, requesterId, tokenService,
                msg => new UnauthorizedAccessException(msg), CancellationToken.None));

        // 4. Expired token fails closed
        var shortLivedToken = tokenService.IssueApprovalToken(requesterId, managerId, "pos.void", order1Id, TimeSpan.FromMinutes(2));
        clock.Advance(TimeSpan.FromMinutes(3));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CommandIdentityAuthorizationGuard.AuthorizeAsync(
                "pos.void", order1Id, requesterId, managerId, shortLivedToken, policy, true, requesterId, tokenService,
                msg => new UnauthorizedAccessException(msg), CancellationToken.None));

        // 6. Token reused for a different operation (issued for pos.void, used for pos.discount) fails closed
        var voidOnlyToken = tokenService.IssueApprovalToken(requesterId, managerId, "pos.void", order1Id);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CommandIdentityAuthorizationGuard.AuthorizeAsync(
                "pos.discount", order1Id, requesterId, managerId, voidOnlyToken, policy, true, requesterId, tokenService,
                msg => new UnauthorizedAccessException(msg), CancellationToken.None));

        // 7. Token reused for a different order or stock adjustment (issued for order1, used for order2) fails closed
        var order1Token = tokenService.IssueApprovalToken(requesterId, managerId, "pos.void", order1Id);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CommandIdentityAuthorizationGuard.AuthorizeAsync(
                "pos.void", order2Id, requesterId, managerId, order1Token, policy, true, requesterId, tokenService,
                msg => new UnauthorizedAccessException(msg), CancellationToken.None));

        // Also different requesting user fails closed
        var boundRequesterToken = tokenService.IssueApprovalToken(requesterId, managerId, "pos.void", order1Id);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CommandIdentityAuthorizationGuard.AuthorizeAsync(
                "pos.void", order1Id, otherRequesterId, managerId, boundRequesterToken, policy, true, otherRequesterId, tokenService,
                msg => new UnauthorizedAccessException(msg), CancellationToken.None));

        // 8. Unauthorized manager (valid token signed for user lacking feature permission) fails closed
        var unauthMgrToken = tokenService.IssueApprovalToken(requesterId, unauthorizedManagerId, "pos.void", order1Id);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CommandIdentityAuthorizationGuard.AuthorizeAsync(
                "pos.void", order1Id, requesterId, unauthorizedManagerId, unauthMgrToken, policy, true, requesterId, tokenService,
                msg => new UnauthorizedAccessException(msg), CancellationToken.None));

        // 9. Missing signing-key configuration fails closed on issue and validate
        var emptyKeyProvider = new EphemeralApprovalSigningKeyProvider("unconfigured", Array.Empty<byte>());
        var unconfiguredService = new ManagerApprovalTokenService(emptyKeyProvider, clock);
        Assert.Throws<InvalidOperationException>(() =>
            unconfiguredService.IssueApprovalToken(requesterId, managerId, "pos.void", order1Id));
        Assert.False(unconfiguredService.ValidateApprovalToken(order1Token, requesterId, managerId, "pos.void", order1Id));

        // 10. Signing-key rotation: previously issued tokens validate after rotation; new tokens use new keyId
        var preRotationToken = tokenService.IssueApprovalToken(requesterId, managerId, "pos.void", order1Id);
        keyProvider.RotateKey("k2", RandomNumberGenerator.GetBytes(32));
        var postRotationToken = tokenService.IssueApprovalToken(requesterId, managerId, "pos.void", order2Id);

        Assert.StartsWith("k2|", postRotationToken, StringComparison.Ordinal);
        Assert.True(tokenService.ValidateApprovalToken(preRotationToken, requesterId, managerId, "pos.void", order1Id));
        Assert.True(tokenService.ValidateApprovalToken(postRotationToken, requesterId, managerId, "pos.void", order2Id));
    }
}
