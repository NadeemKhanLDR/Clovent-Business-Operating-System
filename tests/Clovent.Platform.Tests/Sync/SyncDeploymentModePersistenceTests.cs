using System;
using System.Collections.Generic;
using Clovent.Platform.CircuitBreakers;
using Clovent.Platform.Sync;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clovent.Platform.Tests.Sync;

public sealed class SyncDeploymentModePersistenceTests
{
    private static ServiceProvider BuildProvider(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ICircuitBreakerRegistry, CircuitBreakerRegistry>();
        services.AddPlatformSync(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void PersistedStandaloneConfiguration_ReloadsSameModeAndTransportAfterRestart()
    {
        var persisted = new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Standalone",
            ["Replication:Transport:Enabled"] = "false",
            ["Replication:Transport:EndpointUri"] = "",
            ["Replication:Transport:SharedReplicationSecret"] = ""
        };

        using (var firstProcess = BuildProvider(persisted))
        {
            var options = firstProcess.GetRequiredService<IOptions<SyncTransportOptions>>().Value;
            Assert.Equal(SyncDeploymentMode.Standalone, options.DeploymentMode);
            Assert.False(options.Enabled);
            Assert.IsNotType<HttpDeltaSyncSender>(firstProcess.GetRequiredService<IDeltaSyncTransport>());
        }

        // A fresh host built from the same persisted configuration must resolve the same deployment mode.
        using var restartedProcess = BuildProvider(persisted);
        var reloadedOptions = restartedProcess.GetRequiredService<IOptions<SyncTransportOptions>>().Value;
        Assert.Equal(SyncDeploymentMode.Standalone, reloadedOptions.DeploymentMode);
        Assert.False(reloadedOptions.Enabled);
        var reloadedTransport = restartedProcess.GetRequiredService<IDeltaSyncTransport>();
        Assert.IsNotType<HttpDeltaSyncSender>(reloadedTransport);
        Assert.Equal("StandaloneDeltaSyncTransport", reloadedTransport.GetType().Name);
    }

    [Fact]
    public void PersistedConnectedConfiguration_ReloadsSameModeAndTransportAfterRestart()
    {
        var persisted = new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Connected",
            ["Replication:Transport:Enabled"] = "true",
            ["Replication:Transport:EndpointUri"] = "https://sync.branch.example/api/sync/deltas/",
            ["Replication:Transport:SharedReplicationSecret"] = "test-branch-secret"
        };

        using (var firstProcess = BuildProvider(persisted))
        {
            var options = firstProcess.GetRequiredService<IOptions<SyncTransportOptions>>().Value;
            Assert.Equal(SyncDeploymentMode.Connected, options.DeploymentMode);
            Assert.True(options.Enabled);
            Assert.IsType<HttpDeltaSyncSender>(firstProcess.GetRequiredService<IDeltaSyncTransport>());
        }

        using var restartedProcess = BuildProvider(persisted);
        var reloadedOptions = restartedProcess.GetRequiredService<IOptions<SyncTransportOptions>>().Value;
        Assert.Equal(SyncDeploymentMode.Connected, reloadedOptions.DeploymentMode);
        Assert.True(reloadedOptions.Enabled);
        Assert.Equal("https://sync.branch.example/api/sync/deltas/", reloadedOptions.EndpointUri);
        Assert.False(reloadedOptions.IsDefaultLoopbackEndpoint);
        Assert.IsType<HttpDeltaSyncSender>(restartedProcess.GetRequiredService<IDeltaSyncTransport>());
    }

    [Fact]
    public void PersistedInvalidConnectedConfiguration_FailsClosedOnEveryRestart()
    {
        var persisted = new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Connected",
            ["Replication:Transport:Enabled"] = "true",
            ["Replication:Transport:EndpointUri"] = "not-a-uri",
            ["Replication:Transport:SharedReplicationSecret"] = "test-branch-secret"
        };

        for (var restart = 0; restart < 2; restart++)
        {
            using var process = BuildProvider(persisted);
            var ex = Assert.Throws<OptionsValidationException>(() =>
                process.GetRequiredService<IOptions<SyncTransportOptions>>().Value);
            Assert.Contains("EndpointUri", ex.Message, StringComparison.Ordinal);
        }
    }
}
