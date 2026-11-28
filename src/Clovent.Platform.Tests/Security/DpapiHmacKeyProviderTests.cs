using System.Security.Cryptography;
using Clovent.Platform.Security;
using Xunit;

namespace Clovent.Platform.Tests.Security;

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public sealed class DpapiHmacKeyProviderTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _keyRingPath;

    public DpapiHmacKeyProviderTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CBOS_KeyRingTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _keyRingPath = Path.Combine(_tempDir, "hmac-keyring.dat");
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
        }
    }

    [Fact]
    public void GetSigningKey_WhenKeyRingMissing_ProvisionsRandom256BitKey()
    {
        var provider = new DpapiHmacKeyProvider(_keyRingPath, DataProtectionScope.CurrentUser);

        var key = provider.GetSigningKey("continuity-journal");

        Assert.Equal("v1", key.KeyId);
        Assert.Equal(32, key.KeyBytes.Length);
        Assert.True(File.Exists(_keyRingPath));

        // Subsequent reads return identical key
        var reloaded = new DpapiHmacKeyProvider(_keyRingPath, DataProtectionScope.CurrentUser).GetSigningKey("continuity-journal");
        Assert.Equal("v1", reloaded.KeyId);
        Assert.Equal(key.KeyBytes, reloaded.KeyBytes);
    }

    [Fact]
    public void RotateKey_IssuesNewVersion_AndRetainsPreviousKeyForVerification()
    {
        var provider = new DpapiHmacKeyProvider(_keyRingPath, DataProtectionScope.CurrentUser);
        var v1 = provider.GetSigningKey("operational-cache");

        var v2 = provider.RotateKey("operational-cache");

        Assert.Equal("v2", v2.KeyId);
        Assert.NotEqual(v1.KeyBytes, v2.KeyBytes);
        Assert.Equal(v1.KeyBytes, provider.GetVerificationKey("operational-cache", "v1"));
        Assert.Equal(v2.KeyBytes, provider.GetVerificationKey("operational-cache", "v2"));
        Assert.Null(provider.GetVerificationKey("operational-cache", "v999"));
    }

    [Fact]
    public void GetSigningKey_WhenKeyRingCorrupted_FailsClosed()
    {
        File.WriteAllText(_keyRingPath, "{ invalid-json ");
        var provider = new DpapiHmacKeyProvider(_keyRingPath, DataProtectionScope.CurrentUser);

        Assert.ThrowsAny<Exception>(() => provider.GetSigningKey("continuity-journal"));
    }

    [Fact]
    public void ReplicationSecretStore_ProvisionsAndRotatesDistinctSecrets()
    {
        var provider = new DpapiHmacKeyProvider(_keyRingPath, DataProtectionScope.CurrentUser);
        var store = new ReplicationSecretStore(provider);

        var s1 = store.GetOrProvisionSecret();
        var s2 = store.RotateSecret();

        Assert.False(string.IsNullOrWhiteSpace(s1));
        Assert.False(string.IsNullOrWhiteSpace(s2));
        Assert.NotEqual(s1, s2);
    }
}
