using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Clovent.Identity.Application.Authorization;

/// <summary>
/// Provides HMAC signing keys (with rotation history) for <see cref="IManagerApprovalTokenService"/>.
/// Implementations must never hardcode keys or log key material.
/// </summary>
public interface IApprovalSigningKeyProvider
{
    /// <summary>Identifier of the active signing key, or <see langword="null"/> when unconfigured.</summary>
    string? CurrentKeyId { get; }

    /// <summary>Returns the active signing key bytes (at least 32 bytes), or empty when unconfigured.</summary>
    ReadOnlyMemory<byte> GetCurrentSigningKey();

    /// <summary>Looks up a signing key by <paramref name="keyId"/> (supporting rotated previous keys).</summary>
    bool TryGetSigningKey(string keyId, out ReadOnlyMemory<byte> key);
}

/// <summary>
/// Default CSPRNG-backed in-memory signing key provider with key rotation support.
/// Never hardcodes key material. Intentionally scoped to the current process:
/// tokens issued with this provider fail closed after a process restart or on another terminal.
/// </summary>
public sealed class EphemeralApprovalSigningKeyProvider : IApprovalSigningKeyProvider
{
    private readonly object _gate = new();
    private readonly ConcurrentDictionary<string, byte[]> _keys = new(StringComparer.Ordinal);
    private string _currentKeyId;
    private byte[] _currentKey;

    /// <summary>Initializes the provider with a fresh 256-bit CSPRNG signing key.</summary>
    public EphemeralApprovalSigningKeyProvider()
    {
        _currentKeyId = "k1";
        _currentKey = RandomNumberGenerator.GetBytes(32);
        _keys[_currentKeyId] = _currentKey;
    }

    /// <summary>Initializes the provider with an explicitly supplied key (for configuration/testing).</summary>
    public EphemeralApprovalSigningKeyProvider(string keyId, byte[]? keyBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyId);
        var trimmedKeyId = keyId.Trim();
        if (trimmedKeyId.Contains('|'))
        {
            throw new ArgumentException("KeyId cannot contain '|'.", nameof(keyId));
        }

        _currentKeyId = trimmedKeyId;
        _currentKey = keyBytes is { Length: > 0 } ? (byte[])keyBytes.Clone() : [];
        if (_currentKey.Length > 0)
        {
            _keys[_currentKeyId] = _currentKey;
        }
    }

    /// <inheritdoc/>
    public string? CurrentKeyId
    {
        get
        {
            lock (_gate)
            {
                return _currentKey.Length >= 32 ? _currentKeyId : null;
            }
        }
    }

    /// <inheritdoc/>
    public ReadOnlyMemory<byte> GetCurrentSigningKey()
    {
        lock (_gate)
        {
            return _currentKey;
        }
    }

    /// <inheritdoc/>
    public bool TryGetSigningKey(string keyId, out ReadOnlyMemory<byte> key)
    {
        if (!string.IsNullOrWhiteSpace(keyId) && _keys.TryGetValue(keyId, out var found) && found.Length >= 32)
        {
            key = found;
            return true;
        }

        key = ReadOnlyMemory<byte>.Empty;
        return false;
    }

    /// <summary>
    /// Rotates to a new active signing key while retaining previous keys so previously
    /// issued non-expired, unconsumed tokens continue to validate.
    /// </summary>
    public void RotateKey(string newKeyId, byte[]? newKeyBytes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newKeyId);
        var trimmed = newKeyId.Trim();
        if (trimmed.Contains('|'))
        {
            throw new ArgumentException("KeyId cannot contain '|'.", nameof(newKeyId));
        }

        var keyBytes = newKeyBytes is not null ? (byte[])newKeyBytes.Clone() : RandomNumberGenerator.GetBytes(32);
        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException("Approval signing key must be at least 32 bytes.");
        }

        lock (_gate)
        {
            _keys[trimmed] = keyBytes;
            _currentKeyId = trimmed;
            _currentKey = keyBytes;
        }
    }
}

/// <summary>
/// Issues and verifies single-use, short-lived, target- and actor-bound cryptographic
/// approval tokens when a manager elevates a restricted operation.
/// </summary>
public interface IManagerApprovalTokenService
{
    /// <summary>
    /// Issues a single-use HMAC-SHA256 approval token bound to <paramref name="requestingUserId"/>,
    /// <paramref name="managerUserId"/>, <paramref name="featureCode"/>, <paramref name="targetEntityId"/>,
    /// issued-at and expiration timestamps, and a unique nonce.
    /// </summary>
    string IssueApprovalToken(
        Guid requestingUserId,
        Guid managerUserId,
        string featureCode,
        Guid targetEntityId,
        TimeSpan? lifetime = null);

    /// <summary>
    /// Validates and consumes <paramref name="token"/>, ensuring exact binding to
    /// <paramref name="expectedRequestingUserId"/>, <paramref name="expectedManagerUserId"/>,
    /// <paramref name="featureCode"/>, and <paramref name="expectedTargetEntityId"/>, valid
    /// timestamps, valid signature, and single-use replay protection.
    /// </summary>
    bool ValidateApprovalToken(
        string? token,
        Guid expectedRequestingUserId,
        Guid expectedManagerUserId,
        string featureCode,
        Guid expectedTargetEntityId);
}

/// <summary>Default HMAC-SHA256 implementation of <see cref="IManagerApprovalTokenService"/>.</summary>
public sealed class ManagerApprovalTokenService : IManagerApprovalTokenService
{
    private static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan MaxLifetime = TimeSpan.FromHours(1);
    private const int PruneThreshold = 256;

    private readonly IApprovalSigningKeyProvider _keyProvider;
    private readonly TimeProvider _timeProvider;
    private readonly ConcurrentDictionary<string, long> _consumedNonces = new(StringComparer.Ordinal);
    private int _pruning;

    /// <summary>Initializes the service with a CSPRNG signing key provider and system time.</summary>
    public ManagerApprovalTokenService()
        : this(new EphemeralApprovalSigningKeyProvider(), TimeProvider.System)
    {
    }

    /// <summary>Initializes the service with explicit signing key provider and optional time provider.</summary>
    public ManagerApprovalTokenService(IApprovalSigningKeyProvider keyProvider, TimeProvider? timeProvider = null)
    {
        _keyProvider = keyProvider ?? throw new ArgumentNullException(nameof(keyProvider));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc/>
    public string IssueApprovalToken(
        Guid requestingUserId,
        Guid managerUserId,
        string featureCode,
        Guid targetEntityId,
        TimeSpan? lifetime = null)
    {
        if (requestingUserId == Guid.Empty)
        {
            throw new ArgumentException("RequestingUserId cannot be empty.", nameof(requestingUserId));
        }

        if (managerUserId == Guid.Empty)
        {
            throw new ArgumentException("ManagerUserId cannot be empty.", nameof(managerUserId));
        }

        if (targetEntityId == Guid.Empty)
        {
            throw new ArgumentException("TargetEntityId cannot be empty.", nameof(targetEntityId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(featureCode);
        if (featureCode.Contains('|'))
        {
            throw new ArgumentException("FeatureCode cannot contain '|'.", nameof(featureCode));
        }

        var effectiveLifetime = lifetime ?? DefaultLifetime;
        if (effectiveLifetime <= TimeSpan.Zero || effectiveLifetime > MaxLifetime)
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime), "Approval token lifetime must be positive and at most 1 hour.");
        }

        var keyId = _keyProvider.CurrentKeyId;
        var key = _keyProvider.GetCurrentSigningKey();
        if (string.IsNullOrWhiteSpace(keyId) || keyId.Contains('|') || key.Length < 32)
        {
            throw new InvalidOperationException("Approval token signing key is not configured or insufficient.");
        }

        var now = _timeProvider.GetUtcNow();
        var issuedTicks = now.UtcTicks;
        var expiresTicks = now.Add(effectiveLifetime).UtcTicks;
        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        var payload = $"{keyId}|{requestingUserId:N}|{managerUserId:N}|{featureCode.Trim().ToLowerInvariant()}|{targetEntityId:N}|{issuedTicks}|{expiresTicks}|{nonce}";
        var sig = ComputeSignature(key.Span, payload);
        return $"{payload}|{sig}";
    }

    /// <inheritdoc/>
    public bool ValidateApprovalToken(
        string? token,
        Guid expectedRequestingUserId,
        Guid expectedManagerUserId,
        string featureCode,
        Guid expectedTargetEntityId)
    {
        if (string.IsNullOrWhiteSpace(token) ||
            expectedRequestingUserId == Guid.Empty ||
            expectedManagerUserId == Guid.Empty ||
            expectedTargetEntityId == Guid.Empty ||
            string.IsNullOrWhiteSpace(featureCode))
        {
            return false;
        }

        var parts = token.Split('|');
        if (parts.Length != 9)
        {
            return false;
        }

        var keyId = parts[0];
        if (!_keyProvider.TryGetSigningKey(keyId, out var key) || key.Length < 32)
        {
            return false;
        }

        if (!Guid.TryParseExact(parts[1], "N", out var tokenRequestingUserId) || tokenRequestingUserId != expectedRequestingUserId)
        {
            return false;
        }

        if (!Guid.TryParseExact(parts[2], "N", out var tokenManagerUserId) || tokenManagerUserId != expectedManagerUserId)
        {
            return false;
        }

        if (!string.Equals(parts[3], featureCode.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!Guid.TryParseExact(parts[4], "N", out var tokenTargetEntityId) || tokenTargetEntityId != expectedTargetEntityId)
        {
            return false;
        }

        if (!long.TryParse(parts[5], out var issuedTicks) || !long.TryParse(parts[6], out var expiresTicks))
        {
            return false;
        }

        var nowTicks = _timeProvider.GetUtcNow().UtcTicks;
        if (issuedTicks > nowTicks || expiresTicks <= issuedTicks || nowTicks > expiresTicks)
        {
            return false;
        }

        var nonce = parts[7];
        if (string.IsNullOrWhiteSpace(nonce) || nonce.Length < 16)
        {
            return false;
        }

        var payload = $"{parts[0]}|{parts[1]}|{parts[2]}|{parts[3]}|{parts[4]}|{parts[5]}|{parts[6]}|{parts[7]}";
        var expectedSig = ComputeSignature(key.Span, payload);

        var actualBytes = Encoding.UTF8.GetBytes(parts[8]);
        var expectedBytes = Encoding.UTF8.GetBytes(expectedSig);
        if (actualBytes.Length != expectedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(actualBytes, expectedBytes))
        {
            return false;
        }

        PruneExpiredNonces(nowTicks);
        var replayKey = $"{keyId}:{nonce}";
        return _consumedNonces.TryAdd(replayKey, expiresTicks);
    }

    private void PruneExpiredNonces(long nowTicks)
    {
        if (_consumedNonces.Count < PruneThreshold)
        {
            return;
        }

        if (Interlocked.CompareExchange(ref _pruning, 1, 0) != 0)
        {
            return;
        }

        try
        {
            foreach (var kvp in _consumedNonces)
            {
                if (kvp.Value < nowTicks)
                {
                    _consumedNonces.TryRemove(new KeyValuePair<string, long>(kvp.Key, kvp.Value));
                }
            }
        }
        finally
        {
            Volatile.Write(ref _pruning, 0);
        }
    }

    private static string ComputeSignature(ReadOnlySpan<byte> key, string payload)
    {
        var payloadBytes = Encoding.UTF8.GetBytes(payload);
        Span<byte> hash = stackalloc byte[32];
        HMACSHA256.HashData(key, payloadBytes, hash);
        return Convert.ToHexString(hash);
    }
}
