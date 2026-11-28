using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Clovent.Platform.Configuration;

namespace Clovent.Platform.Security;

/// <summary>
/// DPAPI-backed, versioned HMAC key ring stored atomically per installation.
/// Generates cryptographically random 256-bit keys on demand and retains prior
/// key versions for backward-compatible verification after rotation.
/// Fails closed if the key ring file is corrupted or cannot be unprotected.
/// </summary>
public sealed class DpapiHmacKeyProvider : IHmacKeyProvider
{
    private static readonly byte[] Entropy = "Clovent-CBOS-HmacKeyRing-v1"u8.ToArray();
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    private readonly string _keyRingPath;
    private readonly DataProtectionScope _scope;
    private readonly Lock _gate = new();

    private sealed class KeyRingDocument
    {
        public Dictionary<string, PurposeEntry> Purposes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed class PurposeEntry
    {
        public string CurrentKeyId { get; set; } = string.Empty;
        public Dictionary<string, KeyVersionEntry> Keys { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed class KeyVersionEntry
    {
        public string ProtectedKeyBase64 { get; set; } = string.Empty;
        public DateTimeOffset CreatedAtUtc { get; set; }
    }

    /// <summary>Initializes a new <see cref="DpapiHmacKeyProvider"/> using the active instance config directory.</summary>
    public DpapiHmacKeyProvider()
        : this(null, OperatingSystem.IsWindows() ? DataProtectionScope.LocalMachine : default)
    {
    }

    /// <summary>Initializes a new <see cref="DpapiHmacKeyProvider"/> with an explicit key-ring file path and DPAPI scope.</summary>
    public DpapiHmacKeyProvider(string? customKeyRingPath, DataProtectionScope scope)
    {
        _scope = scope;
        if (!string.IsNullOrWhiteSpace(customKeyRingPath))
        {
            _keyRingPath = customKeyRingPath;
        }
        else
        {
            var instanceScope = CbosInstanceScope.Current;
            _keyRingPath = Path.Combine(instanceScope.ConfigDirectory, "hmac-keyring.dat");
        }
    }

    /// <summary>Gets the path to the DPAPI-protected key ring file.</summary>
    public string KeyRingPath => _keyRingPath;

    /// <inheritdoc/>
    public HmacSigningKey GetSigningKey(string purpose)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);

        lock (_gate)
        {
            var doc = LoadOrCreateDocument();
            if (doc.Purposes.TryGetValue(purpose, out var entry) &&
                !string.IsNullOrWhiteSpace(entry.CurrentKeyId) &&
                entry.Keys.TryGetValue(entry.CurrentKeyId, out var currentVersion))
            {
                var keyBytes = UnprotectKey(currentVersion.ProtectedKeyBase64, purpose, entry.CurrentKeyId);
                return new HmacSigningKey(entry.CurrentKeyId, keyBytes);
            }

            return ProvisionNewKeyInternal(doc, purpose);
        }
    }

    /// <inheritdoc/>
    public byte[]? GetVerificationKey(string purpose, string keyId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);
        if (string.IsNullOrWhiteSpace(keyId))
        {
            return null;
        }

        lock (_gate)
        {
            if (!File.Exists(_keyRingPath))
            {
                return null;
            }

            var doc = LoadExistingDocument();
            if (!doc.Purposes.TryGetValue(purpose, out var entry) ||
                !entry.Keys.TryGetValue(keyId, out var version))
            {
                return null;
            }

            return UnprotectKey(version.ProtectedKeyBase64, purpose, keyId);
        }
    }

    /// <inheritdoc/>
    public HmacSigningKey RotateKey(string purpose)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);

        lock (_gate)
        {
            var doc = LoadOrCreateDocument();
            return ProvisionNewKeyInternal(doc, purpose);
        }
    }

    private HmacSigningKey ProvisionNewKeyInternal(KeyRingDocument doc, string purpose)
    {
        if (!doc.Purposes.TryGetValue(purpose, out var entry))
        {
            entry = new PurposeEntry();
            doc.Purposes[purpose] = entry;
        }

        var nextVersionNumber = entry.Keys.Count + 1;
        var keyId = $"v{nextVersionNumber}";
        while (entry.Keys.ContainsKey(keyId))
        {
            nextVersionNumber++;
            keyId = $"v{nextVersionNumber}";
        }

        var rawKey = RandomNumberGenerator.GetBytes(32);
        var protectedBase64 = ProtectKey(rawKey);

        entry.Keys[keyId] = new KeyVersionEntry
        {
            ProtectedKeyBase64 = protectedBase64,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        entry.CurrentKeyId = keyId;

        SaveDocument(doc);
        return new HmacSigningKey(keyId, rawKey);
    }

    private KeyRingDocument LoadOrCreateDocument()
    {
        if (!File.Exists(_keyRingPath))
        {
            return new KeyRingDocument();
        }

        return LoadExistingDocument();
    }

    private KeyRingDocument LoadExistingDocument()
    {
        var json = File.ReadAllText(_keyRingPath, Encoding.UTF8);
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new CryptographicException($"HMAC key ring at '{_keyRingPath}' is empty or corrupted.");
        }

        var doc = JsonSerializer.Deserialize<KeyRingDocument>(json, JsonOpts)
            ?? throw new CryptographicException($"HMAC key ring at '{_keyRingPath}' could not be deserialized.");
        return doc;
    }

    private void SaveDocument(KeyRingDocument doc)
    {
        var dir = Path.GetDirectoryName(_keyRingPath);
        if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(doc, JsonOpts);
        AtomicFileWriter.WriteStringAtomic(_keyRingPath, json);
    }

    private string ProtectKey(byte[] rawKey)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("DPAPI key protection is supported on Windows.");
        }

        try
        {
            var cipher = ProtectedData.Protect(rawKey, Entropy, _scope);
            return Convert.ToBase64String(cipher);
        }
        catch (CryptographicException) when (_scope == DataProtectionScope.LocalMachine)
        {
            var cipher = ProtectedData.Protect(rawKey, Entropy, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(cipher);
        }
    }

    private static byte[] UnprotectKey(string protectedBase64, string purpose, string keyId)
    {
        if (string.IsNullOrWhiteSpace(protectedBase64))
        {
            throw new CryptographicException($"Protected key material for '{purpose}:{keyId}' is missing.");
        }

        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("DPAPI key unprotection is supported on Windows.");
        }

        byte[] cipherBytes;
        try
        {
            cipherBytes = Convert.FromBase64String(protectedBase64);
        }
        catch (FormatException ex)
        {
            throw new CryptographicException($"Protected key material for '{purpose}:{keyId}' is corrupted (invalid Base64).", ex);
        }

        try
        {
            return ProtectedData.Unprotect(cipherBytes, Entropy, DataProtectionScope.LocalMachine);
        }
        catch (CryptographicException)
        {
            return ProtectedData.Unprotect(cipherBytes, Entropy, DataProtectionScope.CurrentUser);
        }
    }
}
