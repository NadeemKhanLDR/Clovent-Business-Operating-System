using Clovent.Platform.Sync;
using Xunit;

namespace Clovent.Platform.Tests.Sync;

public sealed class SyncTransportOptionsTests
{
    [Fact]
    public void Defaults_PreserveConnectedModeAndDefaultLoopbackEndpoint()
    {
        var options = new SyncTransportOptions();

        Assert.Equal(SyncDeploymentMode.Connected, options.DeploymentMode);
        Assert.True(options.Enabled);
        Assert.Equal(SyncTransportOptions.DefaultEndpointUri, options.EndpointUri);
        Assert.Equal(5, options.MaxRetryAttempts);
        Assert.True(options.IsDefaultLoopbackEndpoint);
        Assert.True(options.Validate(out var errors));
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-uri")]
    [InlineData("/relative/api/sync")]
    [InlineData("ftp://sync.example.com/api/sync")]
    public void ConnectedMode_RejectsEmptyOrInvalidEndpointUri(string endpoint)
    {
        var options = new SyncTransportOptions
        {
            DeploymentMode = SyncDeploymentMode.Connected,
            Enabled = true,
            EndpointUri = endpoint
        };

        Assert.False(options.Validate(out var errors));
        Assert.Contains(errors, e => e.Contains("EndpointUri", StringComparison.Ordinal));
        Assert.Throws<InvalidOperationException>(() => options.EnsureValid());
    }

    [Fact]
    public void ConnectedMode_RejectsEmptySharedReplicationSecret()
    {
        var options = new SyncTransportOptions
        {
            DeploymentMode = SyncDeploymentMode.Connected,
            Enabled = true,
            EndpointUri = "https://sync.branch.example/api/sync/deltas/",
            SharedReplicationSecret = "   "
        };

        Assert.False(options.Validate(out var errors));
        Assert.Contains(errors, e => e.Contains("SharedReplicationSecret", StringComparison.Ordinal));
    }

    [Fact]
    public void ConnectedMode_AcceptsValidHttpsEndpointAndSecret()
    {
        var options = new SyncTransportOptions
        {
            DeploymentMode = SyncDeploymentMode.Connected,
            Enabled = true,
            EndpointUri = "https://sync.branch.example/api/sync/deltas/",
            SharedReplicationSecret = "test-secret-key"
        };

        Assert.False(options.IsDefaultLoopbackEndpoint);
        Assert.True(options.Validate(out var errors));
        Assert.Empty(errors);
        options.EnsureValid();
    }

    [Fact]
    public void StandaloneMode_AllowsEmptyEndpointAndSecret()
    {
        var options = new SyncTransportOptions
        {
            DeploymentMode = SyncDeploymentMode.Standalone,
            Enabled = false,
            EndpointUri = string.Empty,
            SharedReplicationSecret = string.Empty
        };

        Assert.False(options.IsDefaultLoopbackEndpoint);
        Assert.True(options.Validate(out var errors));
        Assert.Empty(errors);
    }

    [Fact]
    public void StandaloneMode_RejectsMalformedNonEmptyEndpoint()
    {
        var options = new SyncTransportOptions
        {
            DeploymentMode = SyncDeploymentMode.Standalone,
            Enabled = false,
            EndpointUri = "not-a-valid-uri"
        };

        Assert.False(options.Validate(out var errors));
        Assert.Contains(errors, e => e.Contains("EndpointUri", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(21)]
    public void Validate_RejectsOutOfBoundsMaxRetryAttempts(int retries)
    {
        var options = new SyncTransportOptions
        {
            MaxRetryAttempts = retries
        };

        Assert.False(options.Validate(out var errors));
        Assert.Contains(errors, e => e.Contains("MaxRetryAttempts", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(301)]
    public void Validate_RejectsOutOfBoundsRequestTimeoutSeconds(int timeoutSeconds)
    {
        var options = new SyncTransportOptions
        {
            RequestTimeoutSeconds = timeoutSeconds
        };

        Assert.False(options.Validate(out var errors));
        Assert.Contains(errors, e => e.Contains("RequestTimeoutSeconds", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Validate_RejectsNonPositiveMaxPayloadSizeBytes(int maxBytes)
    {
        var options = new SyncTransportOptions
        {
            MaxPayloadSizeBytes = maxBytes
        };

        Assert.False(options.Validate(out var errors));
        Assert.Contains(errors, e => e.Contains("MaxPayloadSizeBytes", StringComparison.Ordinal));
    }
}
