using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Identity.Application.Authorization;
using Xunit;

namespace Clovent.Identity.Application.Tests.Authorization;

/// <summary>
/// TASK-42 &amp; TASK-50 regression tests for <see cref="ManagerApprovalTokenService"/>,
/// <see cref="EphemeralApprovalSigningKeyProvider"/>, and <see cref="CommandIdentityAuthorizationGuard"/>.
/// </summary>
public sealed class ManagerApprovalTokenSecurityTests
{
    private sealed class MutableTimeProvider(DateTimeOffset initialUtc) : TimeProvider
    {
        private DateTimeOffset _utcNow = initialUtc;
        public override DateTimeOffset GetUtcNow() => _utcNow;
        public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
    }

    private sealed class UnconfiguredKeyProvider(string? keyId, byte[]? keyBytes) : IApprovalSigningKeyProvider
    {
        public string? CurrentKeyId => keyId;
        public ReadOnlyMemory<byte> GetCurrentSigningKey() => keyBytes ?? ReadOnlyMemory<byte>.Empty;
        public bool TryGetSigningKey(string requestedKeyId, out ReadOnlyMemory<byte> key)
        {
            key = ReadOnlyMemory<byte>.Empty;
            return false;
        }
    }

    private sealed class StubFeaturePolicy(params (Guid UserId, string FeatureCode)[] grants) : IFeatureAuthorizationPolicy
    {
        private readonly (Guid UserId, string FeatureCode)[] _grants = grants;
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(_grants.Contains((userId, featureCode)));
    }

    [Fact]
    public void ValidateApprovalToken_ExpiredToken_ReturnsFalse()
    {
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 11, 29, 10, 0, 0, TimeSpan.Zero));
        var service = new ManagerApprovalTokenService(new EphemeralApprovalSigningKeyProvider(), clock);
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var token = service.IssueApprovalToken(cashierId, managerId, "pos.void", orderId, TimeSpan.FromMinutes(2));
        clock.Advance(TimeSpan.FromMinutes(2) + TimeSpan.FromSeconds(1));

        Assert.False(service.ValidateApprovalToken(token, cashierId, managerId, "pos.void", orderId));
    }

    [Fact]
    public void ValidateApprovalToken_InvalidSignature_ReturnsFalse()
    {
        var service = new ManagerApprovalTokenService();
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var token = service.IssueApprovalToken(cashierId, managerId, "pos.void", orderId);
        var parts = token.Split('|');
        Assert.Equal(9, parts.Length);

        var sigChars = parts[8].ToCharArray();
        sigChars[0] = sigChars[0] == 'A' ? 'B' : 'A';
        parts[8] = new string(sigChars);
        var tamperedToken = string.Join('|', parts);

        Assert.False(service.ValidateApprovalToken(tamperedToken, cashierId, managerId, "pos.void", orderId));
        Assert.True(service.ValidateApprovalToken(token, cashierId, managerId, "pos.void", orderId));
    }

    [Fact]
    public void ValidateApprovalToken_WrongManager_ReturnsFalseWithoutConsumingNonce()
    {
        var service = new ManagerApprovalTokenService();
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var otherManagerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var token = service.IssueApprovalToken(cashierId, managerId, "pos.void", orderId);

        Assert.False(service.ValidateApprovalToken(token, cashierId, otherManagerId, "pos.void", orderId));
        Assert.True(service.ValidateApprovalToken(token, cashierId, managerId, "pos.void", orderId));
    }

    [Fact]
    public void ValidateApprovalToken_WrongRequestingCashier_ReturnsFalseWithoutConsumingNonce()
    {
        var service = new ManagerApprovalTokenService();
        var cashier1 = Guid.NewGuid();
        var cashier2 = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var token = service.IssueApprovalToken(cashier1, managerId, "pos.discount", orderId);

        Assert.False(service.ValidateApprovalToken(token, cashier2, managerId, "pos.discount", orderId));
        Assert.True(service.ValidateApprovalToken(token, cashier1, managerId, "pos.discount", orderId));
    }

    [Fact]
    public void ValidateApprovalToken_WrongOperation_ReturnsFalseWithoutConsumingNonce()
    {
        var service = new ManagerApprovalTokenService();
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var token = service.IssueApprovalToken(cashierId, managerId, "pos.discount", orderId);

        Assert.False(service.ValidateApprovalToken(token, cashierId, managerId, "pos.void", orderId));
        Assert.True(service.ValidateApprovalToken(token, cashierId, managerId, "pos.discount", orderId));
    }

    [Fact]
    public void ValidateApprovalToken_WrongTargetEntity_ReturnsFalseWithoutConsumingNonce()
    {
        var service = new ManagerApprovalTokenService();
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var order1 = Guid.NewGuid();
        var order2 = Guid.NewGuid();

        var token = service.IssueApprovalToken(cashierId, managerId, "pos.void", order1);

        Assert.False(service.ValidateApprovalToken(token, cashierId, managerId, "pos.void", order2));
        Assert.True(service.ValidateApprovalToken(token, cashierId, managerId, "pos.void", order1));
    }

    [Fact]
    public void ValidateApprovalToken_ReusedToken_FailsSecondAttempt()
    {
        var service = new ManagerApprovalTokenService();
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var token = service.IssueApprovalToken(cashierId, managerId, "pos.void", orderId);

        Assert.True(service.ValidateApprovalToken(token, cashierId, managerId, "pos.void", orderId));
        Assert.False(service.ValidateApprovalToken(token, cashierId, managerId, "pos.void", orderId));
    }

    [Fact]
    public async Task ValidateApprovalToken_ConcurrentDuplicateConsumption_AllowsExactlyOne()
    {
        var service = new ManagerApprovalTokenService();
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var token = service.IssueApprovalToken(cashierId, managerId, "pos.void", orderId);
        using var startGate = new ManualResetEventSlim(false);
        var results = new ConcurrentBag<bool>();

        var tasks = Enumerable.Range(0, 16).Select(_ => Task.Run(() =>
        {
            startGate.Wait();
            results.Add(service.ValidateApprovalToken(token, cashierId, managerId, "pos.void", orderId));
        })).ToArray();

        startGate.Set();
        await Task.WhenAll(tasks);

        Assert.Equal(1, results.Count(r => r));
        Assert.Equal(15, results.Count(r => !r));
    }

    [Fact]
    public async Task Guard_MissingTokenService_FailsClosedForManagerElevation()
    {
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var policy = new StubFeaturePolicy((managerId, "pos.void"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CommandIdentityAuthorizationGuard.AuthorizeAsync(
                "pos.void",
                orderId,
                cashierId,
                managerId,
                "any-token",
                policy,
                hasContextAccessor: true,
                ambientUserId: cashierId,
                approvalTokenService: null,
                msg => new UnauthorizedAccessException(msg),
                CancellationToken.None));
    }

    [Fact]
    public void TokenService_MissingOrInsufficientSigningKeyConfig_FailsClosed()
    {
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var emptyProvider = new UnconfiguredKeyProvider(null, null);
        var emptyService = new ManagerApprovalTokenService(emptyProvider);
        Assert.Throws<InvalidOperationException>(() =>
            emptyService.IssueApprovalToken(cashierId, managerId, "pos.void", orderId));
        Assert.False(emptyService.ValidateApprovalToken("k1|a|b|pos.void|c|1|2|1234567890abcdef|sig", cashierId, managerId, "pos.void", orderId));

        var shortKeyProvider = new EphemeralApprovalSigningKeyProvider("k1", RandomNumberGenerator.GetBytes(16));
        var shortKeyService = new ManagerApprovalTokenService(shortKeyProvider);
        Assert.Throws<InvalidOperationException>(() =>
            shortKeyService.IssueApprovalToken(cashierId, managerId, "pos.void", orderId));
    }

    [Fact]
    public void TokenService_KeyRotation_ValidatesPriorNonExpiredTokensAndRejectsUnknownKeyId()
    {
        var keyProvider = new EphemeralApprovalSigningKeyProvider();
        var service = new ManagerApprovalTokenService(keyProvider);
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var order1 = Guid.NewGuid();
        var order2 = Guid.NewGuid();

        var tokenUnderK1 = service.IssueApprovalToken(cashierId, managerId, "pos.void", order1);
        Assert.StartsWith("k1|", tokenUnderK1, StringComparison.Ordinal);

        keyProvider.RotateKey("k2");
        Assert.Equal("k2", keyProvider.CurrentKeyId);

        var tokenUnderK2 = service.IssueApprovalToken(cashierId, managerId, "pos.void", order2);
        Assert.StartsWith("k2|", tokenUnderK2, StringComparison.Ordinal);

        Assert.True(service.ValidateApprovalToken(tokenUnderK1, cashierId, managerId, "pos.void", order1));
        Assert.True(service.ValidateApprovalToken(tokenUnderK2, cashierId, managerId, "pos.void", order2));

        var unknownKeyToken = "k999|" + tokenUnderK2[(tokenUnderK2.IndexOf('|') + 1)..];
        Assert.False(service.ValidateApprovalToken(unknownKeyToken, cashierId, managerId, "pos.void", order2));
    }

    [Fact]
    public void TokenService_ProcessRestartBehavior_FailsClosedOnFreshProcessProvider()
    {
        var process1Service = new ManagerApprovalTokenService(new EphemeralApprovalSigningKeyProvider());
        var process2AfterRestartService = new ManagerApprovalTokenService(new EphemeralApprovalSigningKeyProvider());
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var token = process1Service.IssueApprovalToken(cashierId, managerId, "pos.void", orderId);

        Assert.False(process2AfterRestartService.ValidateApprovalToken(token, cashierId, managerId, "pos.void", orderId));
    }

    [Fact]
    public void TokenService_MultipleTerminalBehavior_TokenNotTransferableAcrossTerminals()
    {
        var terminalAService = new ManagerApprovalTokenService(new EphemeralApprovalSigningKeyProvider());
        var terminalBService = new ManagerApprovalTokenService(new EphemeralApprovalSigningKeyProvider());
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var tokenFromTerminalA = terminalAService.IssueApprovalToken(cashierId, managerId, "pos.discount", orderId);

        Assert.False(terminalBService.ValidateApprovalToken(tokenFromTerminalA, cashierId, managerId, "pos.discount", orderId));
        Assert.True(terminalAService.ValidateApprovalToken(tokenFromTerminalA, cashierId, managerId, "pos.discount", orderId));
    }

    [Fact]
    public void TokenService_DelimiterAndInvalidLifetimeInputs_Rejected()
    {
        var keyProvider = new EphemeralApprovalSigningKeyProvider();
        Assert.Throws<ArgumentException>(() => new EphemeralApprovalSigningKeyProvider("k|1", RandomNumberGenerator.GetBytes(32)));
        Assert.Throws<ArgumentException>(() => keyProvider.RotateKey("k|2"));

        var service = new ManagerApprovalTokenService(keyProvider);
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() => service.IssueApprovalToken(cashierId, managerId, "pos|void", orderId));
        Assert.Throws<ArgumentOutOfRangeException>(() => service.IssueApprovalToken(cashierId, managerId, "pos.void", orderId, TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => service.IssueApprovalToken(cashierId, managerId, "pos.void", orderId, TimeSpan.FromHours(2)));
    }

    [Fact]
    public async Task ValidateApprovalToken_BoundedExpiredNonceCleanupUnderConcurrency_RemovesExpiredWithoutPermittingUnexpiredReplay()
    {
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 11, 29, 10, 0, 0, TimeSpan.Zero));
        var service = new ManagerApprovalTokenService(new EphemeralApprovalSigningKeyProvider(), clock);
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        // Fill > 256 consumed nonces with 1-minute lifetime, then expire them.
        var expiredTokens = Enumerable.Range(0, 270)
            .Select(_ => service.IssueApprovalToken(cashierId, managerId, "pos.void", orderId, TimeSpan.FromMinutes(1)))
            .ToArray();

        foreach (var t in expiredTokens)
        {
            Assert.True(service.ValidateApprovalToken(t, cashierId, managerId, "pos.void", orderId));
        }

        clock.Advance(TimeSpan.FromMinutes(2));

        // Issue a fresh batch of unexpired tokens and consume them concurrently, triggering pruning.
        var freshTokens = Enumerable.Range(0, 32)
            .Select(_ => service.IssueApprovalToken(cashierId, managerId, "pos.void", orderId, TimeSpan.FromMinutes(5)))
            .ToArray();

        await Task.WhenAll(freshTokens.Select(t => Task.Run(() =>
            Assert.True(service.ValidateApprovalToken(t, cashierId, managerId, "pos.void", orderId)))));

        // Neither expired tokens nor freshly consumed unexpired tokens may replay.
        Assert.False(service.ValidateApprovalToken(expiredTokens[0], cashierId, managerId, "pos.void", orderId));
        Assert.False(service.ValidateApprovalToken(freshTokens[0], cashierId, managerId, "pos.void", orderId));

        var nonceField = typeof(ManagerApprovalTokenService).GetField("_consumedNonces", BindingFlags.Instance | BindingFlags.NonPublic);
        var nonces = Assert.IsType<ConcurrentDictionary<string, long>>(nonceField!.GetValue(service));
        Assert.True(nonces.Count <= 32, $"Expected expired nonces to be pruned, leaving <= 32 entries, but found {nonces.Count}.");
    }
}
