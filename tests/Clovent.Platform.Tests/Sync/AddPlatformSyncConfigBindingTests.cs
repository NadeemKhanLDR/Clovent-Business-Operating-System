using Clovent.Platform.DependencyInjection;
using Clovent.Platform.Sync;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clovent.Platform.Tests.Sync;

public sealed class AddPlatformSyncConfigBindingTests
{
    private static ServiceProvider BuildProviderViaAddApplication(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void AddApplication_StandaloneDeploymentMode_ResolvesStandaloneDeltaSyncTransport()
    {
        using var provider = BuildProviderViaAddApplication(new Dictionary<string, string?>
        {
            ["Platform:Environment"] = "Testing",
            ["Replication:Transport:DeploymentMode"] = "Standalone",
            ["Replication:Transport:Enabled"] = "false",
            ["Replication:Transport:EndpointUri"] = "",
            ["Replication:Transport:SharedReplicationSecret"] = ""
        });

        var options = provider.GetRequiredService<IOptions<SyncTransportOptions>>().Value;
        Assert.Equal(SyncDeploymentMode.Standalone, options.DeploymentMode);
        Assert.False(options.Enabled);

        var transport = provider.GetRequiredService<IDeltaSyncTransport>();
        Assert.Equal("StandaloneDeltaSyncTransport", transport.GetType().Name);
        Assert.IsNotType<HttpDeltaSyncSender>(transport);
    }

    [Fact]
    public void AddApplication_ConnectedDeploymentModeWithValidEndpointAndSecret_ResolvesHttpDeltaSyncSender()
    {
        using var provider = BuildProviderViaAddApplication(new Dictionary<string, string?>
        {
            ["Platform:Environment"] = "Testing",
            ["Replication:Transport:DeploymentMode"] = "Connected",
            ["Replication:Transport:Enabled"] = "true",
            ["Replication:Transport:EndpointUri"] = "https://sync.branch.example/api/sync/deltas/",
            ["Replication:Transport:SharedReplicationSecret"] = "rc21-valid-branch-secret"
        });

        var options = provider.GetRequiredService<IOptions<SyncTransportOptions>>().Value;
        Assert.Equal(SyncDeploymentMode.Connected, options.DeploymentMode);
        Assert.True(options.Enabled);
        Assert.Equal("https://sync.branch.example/api/sync/deltas/", options.EndpointUri);
        Assert.Equal("rc21-valid-branch-secret", options.SharedReplicationSecret);

        var transport = provider.GetRequiredService<IDeltaSyncTransport>();
        Assert.IsType<HttpDeltaSyncSender>(transport);
    }

    [Theory]
    [InlineData("", "rc21-valid-branch-secret", "EndpointUri")]
    [InlineData("not-a-valid-uri", "rc21-valid-branch-secret", "EndpointUri")]
    [InlineData("https://sync.branch.example/api/sync/deltas/", "", "SharedReplicationSecret")]
    public void AddApplication_InvalidConnectedConfig_FailsOptionsValidation(
        string endpointUri,
        string sharedSecret,
        string expectedField)
    {
        using var provider = BuildProviderViaAddApplication(new Dictionary<string, string?>
        {
            ["Platform:Environment"] = "Testing",
            ["Replication:Transport:DeploymentMode"] = "Connected",
            ["Replication:Transport:Enabled"] = "true",
            ["Replication:Transport:EndpointUri"] = endpointUri,
            ["Replication:Transport:SharedReplicationSecret"] = sharedSecret
        });

        var ex = Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<SyncTransportOptions>>().Value);
        Assert.Contains(expectedField, ex.Message, StringComparison.Ordinal);
    }
}
