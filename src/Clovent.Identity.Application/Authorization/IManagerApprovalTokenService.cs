using System.Security.Cryptography;
using System.Text;

namespace Clovent.Identity.Application.Authorization;

/// <summary>
/// Issues and verifies short-lived, action-bound cryptographic approval tokens
/// when a manager elevates a restricted operation, preventing direct MediatR
/// callers from forging <c>ApprovingUserId</c>.
/// </summary>
public interface IManagerApprovalTokenService
{
    /// <summary>Issues a short-lived HMAC-signed token bound to <paramref name="managerUserId"/> and <paramref name="featureCode"/>.</summary>
    string IssueApprovalToken(Guid managerUserId, string featureCode);

    /// <summary>Validates that <paramref name="token"/> was issued for <paramref name="expectedManagerUserId"/> and <paramref name="featureCode"/> and has not expired.</summary>
    bool ValidateApprovalToken(string? token, Guid expectedManagerUserId, string featureCode);
}

/// <summary>Default in-process HMAC-SHA256 implementation of <see cref="IManagerApprovalTokenService"/>.</summary>
public sealed class ManagerApprovalTokenService : IManagerApprovalTokenService
{
    private static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(5);
    private readonly byte[] _hmacKey = RandomNumberGenerator.GetBytes(32);

    /// <inheritdoc/>
    public string IssueApprovalToken(Guid managerUserId, string featureCode)
    {
        if (managerUserId == Guid.Empty)
        {
            throw new ArgumentException("ManagerUserId cannot be empty.", nameof(managerUserId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(featureCode);

        var expiresTicks = DateTimeOffset.UtcNow.Add(DefaultLifetime).UtcTicks;
        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
        var payload = $"{managerUserId:N}|{featureCode.Trim().ToLowerInvariant()}|{expiresTicks}|{nonce}";
        var sig = ComputeSignature(payload);
        return $"{payload}|{sig}";
    }

    /// <inheritdoc/>
    public bool ValidateApprovalToken(string? token, Guid expectedManagerUserId, string featureCode)
    {
        if (string.IsNullOrWhiteSpace(token) || expectedManagerUserId == Guid.Empty || string.IsNullOrWhiteSpace(featureCode))
        {
            return false;
        }

        var parts = token.Split('|');
        if (parts.Length != 5)
        {
            return false;
        }

        if (!Guid.TryParseExact(parts[0], "N", out var tokenUserId) || tokenUserId != expectedManagerUserId)
        {
            return false;
        }

        if (!string.Equals(parts[1], featureCode.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!long.TryParse(parts[2], out var expiresTicks) || DateTimeOffset.UtcNow.UtcTicks > expiresTicks)
        {
            return false;
        }

        var payload = $"{parts[0]}|{parts[1]}|{parts[2]}|{parts[3]}";
        var expectedSig = ComputeSignature(payload);

        var actualBytes = Encoding.UTF8.GetBytes(parts[4]);
        var expectedBytes = Encoding.UTF8.GetBytes(expectedSig);
        return actualBytes.Length == expectedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(actualBytes, expectedBytes);
    }

    private string ComputeSignature(string payload)
    {
        using var hmac = new HMACSHA256(_hmacKey);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }
}
