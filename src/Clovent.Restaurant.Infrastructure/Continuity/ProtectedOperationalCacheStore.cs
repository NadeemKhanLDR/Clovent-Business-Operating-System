using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Clovent.Platform.Security;
using Clovent.Restaurant.Continuity;
using Microsoft.Extensions.Logging;

namespace Clovent.Restaurant.Infrastructure.Continuity;

/// <summary>
/// Thread-safe, DPAPI-protected, file-backed local operational cache store.
/// Stores terminal-scoped operational snapshots encrypted with machine-level DPAPI
/// and verified with keyed HMAC-SHA256 signatures and atomic file replacements.
/// </summary>
public sealed class ProtectedOperationalCacheStore : IOperationalCacheStore
{
    private const string HmacPurpose = "operational-cache";
    private static readonly byte[] Entropy = "Clovent-OperationalCache-2026-Secret"u8.ToArray();
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    private readonly string _cacheDirectory;
    private readonly DataProtectionScope _protectionScope;
    private readonly ILogger<ProtectedOperationalCacheStore>? _logger;
    private readonly IHmacKeyProvider _hmacKeyProvider;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private sealed class SerializedEnvelope
    {
        public OperationalCacheMetadata Metadata { get; set; } = null!;
        public OperationalCachePayload Payload { get; set; } = null!;
    }

    /// <summary>Initializes a new instance of <see cref="ProtectedOperationalCacheStore"/> using machine-level DPAPI protection.</summary>
    public ProtectedOperationalCacheStore(ILogger<ProtectedOperationalCacheStore>? logger = null)
        : this(null, logger)
    {
    }

    /// <summary>Initializes a new instance of <see cref="ProtectedOperationalCacheStore"/> with a custom directory and machine-level DPAPI protection.</summary>
    public ProtectedOperationalCacheStore(
        string? customDirectory,
        ILogger<ProtectedOperationalCacheStore>? logger = null)
        : this(customDirectory, OperatingSystem.IsWindows() ? DataProtectionScope.LocalMachine : default, logger)
    {
    }

    /// <summary>Initializes a new instance of <see cref="ProtectedOperationalCacheStore"/>.</summary>
    public ProtectedOperationalCacheStore(
        string? customDirectory,
        DataProtectionScope protectionScope,
        ILogger<ProtectedOperationalCacheStore>? logger = null,
        IHmacKeyProvider? hmacKeyProvider = null)
    {
        _logger = logger;
        _protectionScope = protectionScope;

        var scope = Clovent.Platform.Configuration.CbosInstanceScope.Current;
        if (!string.IsNullOrWhiteSpace(customDirectory))
        {
            _cacheDirectory = scope.IsQaMode
                ? scope.EnsurePathInsideQaRoot(customDirectory, "operational cache directory")
                : customDirectory;
        }
        else if (!scope.IsQaMode && string.IsNullOrWhiteSpace(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)))
        {
            var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _cacheDirectory = Path.Combine(localData, "Clovent", "BusinessOperatingSystem", "OperationalCache");
        }
        else
        {
            _cacheDirectory = scope.IsQaMode
                ? scope.EnsurePathInsideQaRoot(scope.OperationalCacheDirectory, "operational cache directory")
                : scope.OperationalCacheDirectory;
        }

        if (!Directory.Exists(_cacheDirectory))
        {
            if (scope.IsQaMode)
            {
                Directory.CreateDirectory(_cacheDirectory);
            }
            else
            {
                try
                {
                    Directory.CreateDirectory(_cacheDirectory);
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
                {
                    _cacheDirectory = scope.FallbackOperationalCacheDirectory;
                    Directory.CreateDirectory(_cacheDirectory);
                    _logger?.LogWarning(ex, "Failed to create directory in ProgramData. Falling back to LocalAppData: {FallbackPath}", _cacheDirectory);
                }
            }
        }

        _hmacKeyProvider = hmacKeyProvider ?? new DpapiHmacKeyProvider(
            !string.IsNullOrWhiteSpace(customDirectory)
                ? Path.Combine(_cacheDirectory, "hmac-keyring.dat")
                : null,
            protectionScope);
    }

    /// <summary>Gets the directory where terminal cache files are stored.</summary>
    public string CacheDirectory => _cacheDirectory;

    /// <summary>Gets the active HMAC key provider used for versioned signing and legacy migration.</summary>
    public IHmacKeyProvider HmacKeyProvider => _hmacKeyProvider;

    /// <inheritdoc />
    public async Task SaveSnapshotAsync(OperationalCacheSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (!VerifySnapshotIntegrity(snapshot))
        {
            throw new ContinuityTamperException(
                $"Cannot persist operational cache for terminal {snapshot.Metadata.TerminalId}: HMAC signature or checksum verification failed.");
        }

        var terminalId = snapshot.Metadata.TerminalId;
        var filePath = GetCacheFilePath(terminalId);
        var tempPath = filePath + ".tmp";

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var envelope = new SerializedEnvelope
            {
                Metadata = snapshot.Metadata,
                Payload = snapshot.Payload
            };

            var json = JsonSerializer.Serialize(envelope, JsonOpts);
            var encrypted = Encrypt(json);

            await File.WriteAllTextAsync(tempPath, encrypted, Encoding.UTF8, cancellationToken).ConfigureAwait(false);

            // Verify readability of written temp file before atomic swap
            var testRead = await File.ReadAllTextAsync(tempPath, cancellationToken).ConfigureAwait(false);
            var testDecrypted = Decrypt(testRead);
            if (string.IsNullOrWhiteSpace(testDecrypted))
            {
                throw new InvalidOperationException("Atomic cache verification failed: decrypted content is empty.");
            }

            File.Move(tempPath, filePath, overwrite: true);

            _logger?.LogInformation(
                "Successfully saved operational cache for terminal {TerminalId} ({TerminalCode}) [Version: {Version}, Variants: {Count}]",
                terminalId, snapshot.Metadata.TerminalCode, snapshot.Metadata.CacheVersion, snapshot.Payload.Variants.Count);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<OperationalCacheSnapshot?> LoadSnapshotAsync(Guid terminalId, CancellationToken cancellationToken = default)
    {
        var filePath = GetCacheFilePath(terminalId);
        if (!File.Exists(filePath))
        {
            _logger?.LogDebug("No operational cache file found for terminal {TerminalId} at {Path}", terminalId, filePath);
            return null;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var encrypted = await File.ReadAllTextAsync(filePath, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(encrypted))
            {
                _logger?.LogWarning("Operational cache file for terminal {TerminalId} is empty.", terminalId);
                return null;
            }

            var decrypted = Decrypt(encrypted);
            var envelope = JsonSerializer.Deserialize<SerializedEnvelope>(decrypted, JsonOpts);
            if (envelope?.Metadata == null || envelope?.Payload == null)
            {
                _logger?.LogError("Failed to deserialize operational cache envelope for terminal {TerminalId}", terminalId);
                return null;
            }

            var snapshot = new OperationalCacheSnapshot(envelope.Metadata, envelope.Payload);
            if (!VerifySnapshotIntegrity(snapshot))
            {
                _logger?.LogError("Operational cache file for terminal {TerminalId} failed HMAC integrity verification. Possible tampering.", terminalId);
                throw new ContinuityTamperException($"Operational cache for terminal {terminalId} failed cryptographic integrity authentication.");
            }

            return snapshot;
        }
        catch (ContinuityTamperException)
        {
            throw;
        }
        catch (ContinuitySecurityException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to load operational cache for terminal {TerminalId}", terminalId);
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Migrates a legacy v0 operational cache snapshot (where <see cref="OperationalCacheMetadata.KeyId"/> is null)
    /// to the active per-installation DPAPI-protected HMAC key.
    /// </summary>
    public async Task<bool> MigrateLegacySnapshotAsync(Guid terminalId, CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSnapshotAsync(terminalId, cancellationToken).ConfigureAwait(false);
        if (snapshot is null || !string.IsNullOrWhiteSpace(snapshot.Metadata.KeyId))
        {
            return false;
        }

        var signingKey = _hmacKeyProvider.GetSigningKey(HmacPurpose);
        var checksum = OperationalCacheSnapshot.ComputePayloadChecksum(snapshot.Payload);
        var newSig = OperationalCacheSnapshot.ComputeHmacSignature(
            snapshot.Metadata.SchemaVersion,
            snapshot.Metadata.CacheVersion,
            snapshot.Metadata.GeneratedAtUtc,
            snapshot.Metadata.CompanyId,
            snapshot.Metadata.BranchId,
            snapshot.Metadata.TerminalId,
            snapshot.Metadata.WarehouseId,
            checksum,
            signingKey.KeyBytes);

        var updatedMetadata = snapshot.Metadata with
        {
            PayloadChecksum = checksum,
            HmacSignature = newSig,
            KeyId = signingKey.KeyId
        };

        await SaveSnapshotAsync(new OperationalCacheSnapshot(updatedMetadata, snapshot.Payload), cancellationToken).ConfigureAwait(false);
        return true;
    }

    private bool VerifySnapshotIntegrity(OperationalCacheSnapshot snapshot)
    {
        if (!string.IsNullOrWhiteSpace(snapshot.Metadata.KeyId))
        {
            var keyBytes = _hmacKeyProvider.GetVerificationKey(HmacPurpose, snapshot.Metadata.KeyId);
            return keyBytes != null && snapshot.VerifyIntegrity(keyBytes);
        }

        // Legacy v0 fallback (KeyId == null)
        return snapshot.VerifyIntegrity();
    }

    /// <inheritdoc />
    public async Task<OperationalCacheMetadata?> GetMetadataAsync(Guid terminalId, CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSnapshotAsync(terminalId, cancellationToken).ConfigureAwait(false);
        return snapshot?.Metadata;
    }

    /// <inheritdoc />
    public async Task<bool> HasValidCacheAsync(Guid branchId, Guid terminalId, CacheFreshnessPolicy policy, CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSnapshotAsync(terminalId, cancellationToken).ConfigureAwait(false);
        if (snapshot == null) return false;

        var (status, _) = snapshot.Validate(branchId, terminalId, policy);
        return status is CacheValidationStatus.Valid or CacheValidationStatus.StaleWithinPolicy;
    }

    private string GetCacheFilePath(Guid terminalId) =>
        Path.Combine(_cacheDirectory, $"cache_terminal_{terminalId:N}.dat");

    private string Encrypt(string plainText)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("DPAPI operational cache protection is only supported on Windows.");
        }

        var bytes = Encoding.UTF8.GetBytes(plainText);
        try
        {
            var protectedBytes = ProtectedData.Protect(bytes, Entropy, _protectionScope);
            return Convert.ToBase64String(protectedBytes);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "DPAPI encryption failed using scope {Scope}", _protectionScope);
            throw new ContinuitySecurityException($"Operational cache encryption failed: {ex.Message}", ex);
        }
    }

    private string Decrypt(string cipherBase64)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("DPAPI operational cache protection is only supported on Windows.");
        }

        try
        {
            var cipherBytes = Convert.FromBase64String(cipherBase64);
            var plainBytes = ProtectedData.Unprotect(cipherBytes, Entropy, _protectionScope);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "DPAPI decryption failed using scope {Scope}", _protectionScope);
            throw new ContinuitySecurityException($"Operational cache decryption failed: {ex.Message}", ex);
        }
    }
}
