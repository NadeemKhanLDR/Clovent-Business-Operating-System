namespace Clovent.Platform.Security;

/// <summary>Represents a versioned HMAC signing key.</summary>
/// <param name="KeyId">Unique version identifier for the key (e.g. <c>v1</c>, <c>v2</c>).</param>
/// <param name="KeyBytes">Cryptographic key material.</param>
public sealed record HmacSigningKey(string KeyId, byte[] KeyBytes);

/// <summary>
/// Provides per-installation, versioned HMAC keys for tamper-evident local persistence
/// and supports key rotation while retaining prior keys for historical verification.
/// </summary>
public interface IHmacKeyProvider
{
    /// <summary>Gets the active signing key for <paramref name="purpose"/>, provisioning one if none exists.</summary>
    HmacSigningKey GetSigningKey(string purpose);

    /// <summary>Gets the verification key for <paramref name="purpose"/> and <paramref name="keyId"/>, or <see langword="null"/> if unknown.</summary>
    byte[]? GetVerificationKey(string purpose, string keyId);

    /// <summary>Rotates the active key for <paramref name="purpose"/>, retaining prior keys for verification.</summary>
    HmacSigningKey RotateKey(string purpose);
}
