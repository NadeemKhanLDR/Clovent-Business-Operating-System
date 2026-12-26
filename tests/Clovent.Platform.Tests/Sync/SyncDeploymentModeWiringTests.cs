using Clovent.Platform.CircuitBreakers;
using Clovent.Platform.Sync;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clovent.Platform.Tests.Sync;

public sealed class SyncDeploymentModeWiringTests
{
    private static ServiceProvider BuildProvider(Dictionary<string, string?>? values = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values ?? new Dictionary<string, string?>())
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ICircuitBreakerRegistry, CircuitBreakerRegistry>();
        services.AddPlatformSync(configuration);
        return services.BuildServiceProvider();
    }

    private static SyncPacket CreateSamplePacket() =>
        SyncPacket.Create(
            sourceBranchId: Guid.NewGuid(),
            sourceTerminalId: Guid.NewGuid(),
            entityKind: SyncEntityKinds.ShiftSummary,
            entityId: "SHIFT-1028",
            operation: SyncOperations.Snapshot,
            payload: new { ShiftNumber = 1028 });

    [Fact]
    public async Task AddPlatformSync_StandaloneDisabled_SkipsRemoteCallsWithoutLocalhostAttempt()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Standalone",
            ["Replication:Transport:Enabled"] = "false",
            ["Replication:Transport:EndpointUri"] = "",
            ["Replication:Transport:SharedReplicationSecret"] = ""
        });

        var options = provider.GetRequiredService<IOptions<SyncTransportOptions>>().Value;
        Assert.Equal(SyncDeploymentMode.Standalone, options.DeploymentMode);
        Assert.False(options.Enabled);

        var transport = provider.GetRequiredService<IDeltaSyncTransport>();
        Assert.IsNotType<HttpDeltaSyncSender>(transport);

        var packetResult = await transport.SendPacketAsync(CreateSamplePacket());
        Assert.True(packetResult.Success);
        Assert.Equal(0, packetResult.DeliveredCount);

        var batchResult = await transport.SendBatchAsync([CreateSamplePacket(), CreateSamplePacket()]);
        Assert.True(batchResult.Success);
        Assert.Equal(0, batchResult.DeliveredCount);
    }

    [Fact]
    public async Task AddPlatformSync_StandaloneMode_EvenWhenEnabledFlagTrue_SkipsRemoteCalls()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Standalone",
            ["Replication:Transport:Enabled"] = "true",
            ["Replication:Transport:EndpointUri"] = "",
            ["Replication:Transport:SharedReplicationSecret"] = ""
        });

        var transport = provider.GetRequiredService<IDeltaSyncTransport>();
        Assert.IsNotType<HttpDeltaSyncSender>(transport);

        var result = await transport.SendPacketAsync(CreateSamplePacket());
        Assert.True(result.Success);
        Assert.Equal(0, result.DeliveredCount);
    }

    [Fact]
    public async Task AddPlatformSync_ConnectedButDisabled_SkipsRemoteCalls()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Connected",
            ["Replication:Transport:Enabled"] = "false",
            ["Replication:Transport:EndpointUri"] = "",
            ["Replication:Transport:SharedReplicationSecret"] = ""
        });

        var transport = provider.GetRequiredService<IDeltaSyncTransport>();
        Assert.IsNotType<HttpDeltaSyncSender>(transport);

        var result = await transport.SendPacketAsync(CreateSamplePacket());
        Assert.True(result.Success);
        Assert.Equal(0, result.DeliveredCount);
    }

    [Fact]
    public void AddPlatformSync_UnconfiguredDefaults_PreserveConnectedHttpSender()
    {
        using var provider = BuildProvider();

        var options = provider.GetRequiredService<IOptions<SyncTransportOptions>>().Value;
        Assert.Equal(SyncDeploymentMode.Connected, options.DeploymentMode);
        Assert.True(options.Enabled);
        Assert.Equal(SyncTransportOptions.DefaultEndpointUri, options.EndpointUri);
        Assert.True(options.IsDefaultLoopbackEndpoint);

        var transport = provider.GetRequiredService<IDeltaSyncTransport>();
        Assert.IsType<HttpDeltaSyncSender>(transport);
    }

    [Fact]
    public void AddPlatformSync_ConnectedWithValidHttpsEndpointAndSecret_ResolvesHttpSender()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Connected",
            ["Replication:Transport:Enabled"] = "true",
            ["Replication:Transport:EndpointUri"] = "https://sync.branch.example/api/sync/deltas/",
            ["Replication:Transport:SharedReplicationSecret"] = "test-branch-secret"
        });

        var options = provider.GetRequiredService<IOptions<SyncTransportOptions>>().Value;
        Assert.Equal(SyncDeploymentMode.Connected, options.DeploymentMode);
        Assert.False(options.IsDefaultLoopbackEndpoint);

        var transport = provider.GetRequiredService<IDeltaSyncTransport>();
        Assert.IsType<HttpDeltaSyncSender>(transport);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-uri")]
    public void AddPlatformSync_ConnectedWithInvalidEndpoint_ThrowsOptionsValidationException(string endpoint)
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Connected",
            ["Replication:Transport:Enabled"] = "true",
            ["Replication:Transport:EndpointUri"] = endpoint,
            ["Replication:Transport:SharedReplicationSecret"] = "test-branch-secret"
        });

        var ex = Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<SyncTransportOptions>>().Value);
        Assert.Contains("EndpointUri", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddPlatformSync_ConnectedWithEmptySecret_ThrowsOptionsValidationException()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Connected",
            ["Replication:Transport:Enabled"] = "true",
            ["Replication:Transport:EndpointUri"] = "https://sync.branch.example/api/sync/deltas/",
            ["Replication:Transport:SharedReplicationSecret"] = "   "
        });

        var ex = Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<SyncTransportOptions>>().Value);
        Assert.Contains("SharedReplicationSecret", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddPlatformSync_StandaloneWithMalformedEndpoint_ThrowsOptionsValidationException()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Standalone",
            ["Replication:Transport:Enabled"] = "false",
            ["Replication:Transport:EndpointUri"] = "invalid-uri"
        });

        var ex = Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<SyncTransportOptions>>().Value);
        Assert.Contains("EndpointUri", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Dispatcher_WithStandaloneTransport_DoesNotTripCircuitBreakerOrCountDeliveredPackets()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Standalone",
            ["Replication:Transport:Enabled"] = "false",
            ["Replication:Transport:EndpointUri"] = "",
            ["Replication:Transport:SharedReplicationSecret"] = ""
        });

        var dispatcher = provider.GetRequiredService<ISyncPacketDispatcher>();
        var result = await dispatcher.DispatchPacketAsync(CreateSamplePacket());

        Assert.True(result.Success);
        Assert.Equal(0, result.DeliveredCount);

        var status = dispatcher.GetHandshakeStatus();
        Assert.Equal("Closed", status.CircuitBreakerState);
        Assert.Equal(0, status.ConsecutiveFailures);
        Assert.Equal(0, status.TotalPacketsDispatched);
    }
}
