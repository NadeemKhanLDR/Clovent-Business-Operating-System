using System.Security.Cryptography;
using System.Text;

namespace Clovent.Platform.Security;

/// <summary>
/// Manages deployment-specific replication secrets using Windows DPAPI protection.
/// Generates 256-bit cryptographically random secrets and never embeds default keys.
/// </summary>
public sealed class ReplicationSecretStore
{
    private const string Purpose = "replication-transport";
    private readonly IHmacKeyProvider _keyProvider;

    /// <summary>Initializes a new <see cref="ReplicationSecretStore"/>.</summary>
    public ReplicationSecretStore(IHmacKeyProvider? keyProvider = null)
    {
        _keyProvider = keyProvider ?? new DpapiHmacKeyProvider();
    }

    /// <summary>Generates a new cryptographically random deployment replication secret.</summary>
    public static string GenerateNewSecret() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    /// <summary>Provisions or retrieves the current DPAPI-protected replication secret for this deployment.</summary>
    public string GetOrProvisionSecret()
    {
        var key = _keyProvider.GetSigningKey(Purpose);
        return Convert.ToBase64String(key.KeyBytes);
    }

    /// <summary>Rotates the deployment replication secret and returns the new secret.</summary>
    public string RotateSecret()
    {
        var rotated = _keyProvider.RotateKey(Purpose);
        return Convert.ToBase64String(rotated.KeyBytes);
    }

    /// <summary>Computes a key-versioned secret string from raw bytes.</summary>
    public static string EncodeSecret(byte[] keyBytes)
    {
        ArgumentNullException.ThrowIfNull(keyBytes);
        if (keyBytes.Length < 16)
        {
            throw new ArgumentException("Replication secret must be at least 128 bits (16 bytes).", nameof(keyBytes));
        }

        return Convert.ToBase64String(Encoding.UTF8.GetBytes(Convert.ToBase64String(keyBytes)));
    }
}
