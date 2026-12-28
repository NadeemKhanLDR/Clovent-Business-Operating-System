using Clovent.Platform.CircuitBreakers;
using Clovent.Platform.Sync;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clovent.Platform.Tests.Sync;

public sealed class SyncReliabilitySemanticsTests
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

    private static SyncPacket CreatePacket(string entityId = "ORD-100", object? payload = null) =>
        SyncPacket.Create(
            sourceBranchId: Guid.NewGuid(),
            sourceTerminalId: Guid.NewGuid(),
            entityKind: SyncEntityKinds.InventoryStockDelta,
            entityId: entityId,
            operation: SyncOperations.Delta,
            payload: payload ?? new { Qty = -1 });

    [Fact]
    public async Task StandaloneMode_TransportAndDispatcher_ReportSkippedStandaloneNeverDelivered()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Standalone",
            ["Replication:Transport:Enabled"] = "false",
            ["Replication:Transport:EndpointUri"] = "",
            ["Replication:Transport:SharedReplicationSecret"] = ""
        });

        var transport = provider.GetRequiredService<IDeltaSyncTransport>();
        var packetResult = await transport.SendPacketAsync(CreatePacket("P-1"));

        Assert.True(packetResult.Success);
        Assert.Equal(0, packetResult.DeliveredCount);
        Assert.False(packetResult.IsDelivered);
        Assert.True(packetResult.IsSkippedStandalone);
        Assert.Equal(SyncDeliveryStatus.SkippedStandalone, packetResult.Status);
        Assert.Equal("StandaloneMode", packetResult.SkipReason);

        var batchResult = await transport.SendBatchAsync([CreatePacket("P-2"), CreatePacket("P-3")]);
        Assert.True(batchResult.Success);
        Assert.Equal(0, batchResult.DeliveredCount);
        Assert.False(batchResult.IsDelivered);
        Assert.True(batchResult.IsSkippedStandalone);
        Assert.Equal(SyncDeliveryStatus.SkippedStandalone, batchResult.Status);
        Assert.Equal("StandaloneMode", batchResult.SkipReason);

        var dispatcher = provider.GetRequiredService<ISyncPacketDispatcher>();
        var dispatchResult = await dispatcher.DispatchPacketAsync(CreatePacket("P-4"));

        Assert.True(dispatchResult.Success);
        Assert.Equal(0, dispatchResult.DeliveredCount);
        Assert.False(dispatchResult.IsDelivered);
        Assert.True(dispatchResult.IsSkippedStandalone);
        Assert.Equal(SyncDeliveryStatus.SkippedStandalone, dispatchResult.Status);
        Assert.Equal("StandaloneMode", dispatchResult.SkipReason);
        Assert.Equal(default, dispatchResult.HandshakeTimestampUtc);

        var status = dispatcher.GetHandshakeStatus();
        Assert.Null(status.LastHandshakeUtc);
        Assert.Equal(0, status.TotalPacketsDispatched);
        Assert.Equal(0, status.ConsecutiveFailures);
        Assert.Equal("Closed", status.CircuitBreakerState);
    }

    [Fact]
    public async Task ConnectedDisabledMode_ReportsReplicationDisabledSkipReason()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Replication:Transport:DeploymentMode"] = "Connected",
            ["Replication:Transport:Enabled"] = "false",
            ["Replication:Transport:EndpointUri"] = "",
            ["Replication:Transport:SharedReplicationSecret"] = ""
        });

        var dispatcher = provider.GetRequiredService<ISyncPacketDispatcher>();
        var result = await dispatcher.DispatchPacketAsync(CreatePacket("P-DIS"));

        Assert.True(result.Success);
        Assert.Equal(0, result.DeliveredCount);
        Assert.False(result.IsDelivered);
        Assert.True(result.IsSkippedStandalone);
        Assert.Equal(SyncDeliveryStatus.SkippedStandalone, result.Status);
        Assert.Equal("ReplicationDisabled", result.SkipReason);

        var status = dispatcher.GetHandshakeStatus();
        Assert.Null(status.LastHandshakeUtc);
        Assert.Equal(0, status.TotalPacketsDispatched);
    }

    [Fact]
    public async Task ConnectedMode_InMemoryTransport_DistinguishesDeliveredOfflineCircuitOpenAndFailed()
    {
        var transport = new InMemoryDeltaSyncTransport();
        var probe = new NetworkConnectivityProbe(initialConnected: true);
        var registry = new CircuitBreakerRegistry();
        var dispatcher = new DeltaSyncDispatcher(transport, probe, registry, NullLogger<DeltaSyncDispatcher>.Instance);

        // 1. Delivered
        var delivered = await dispatcher.DispatchPacketAsync(CreatePacket("DEL-1"));
        Assert.True(delivered.Success);
        Assert.True(delivered.IsDelivered);
        Assert.False(delivered.IsSkippedStandalone);
        Assert.Equal(SyncDeliveryStatus.Delivered, delivered.Status);
        Assert.Equal(1, delivered.DeliveredCount);
        Assert.NotEqual(default, delivered.HandshakeTimestampUtc);
        Assert.Equal(1, dispatcher.GetHandshakeStatus().TotalPacketsDispatched);

        // 2. Empty batch
        var empty = await dispatcher.DispatchBatchAsync([]);
        Assert.True(empty.Success);
        Assert.False(empty.IsDelivered);
        Assert.False(empty.IsSkippedStandalone);
        Assert.Equal(SyncDeliveryStatus.SkippedEmpty, empty.Status);
        Assert.Equal(0, empty.DeliveredCount);
        Assert.Equal(1, dispatcher.GetHandshakeStatus().TotalPacketsDispatched);

        // 3. Offline
        probe.SetConnected(false);
        var offline = await dispatcher.DispatchPacketAsync(CreatePacket("OFF-1"));
        Assert.False(offline.Success);
        Assert.False(offline.IsDelivered);
        Assert.True(offline.IsOffline);
        Assert.Equal(SyncDeliveryStatus.DeferredOffline, offline.Status);
        Assert.Equal(1, dispatcher.GetHandshakeStatus().TotalPacketsDispatched);

        // 4. Failed -> Circuit Open
        probe.SetConnected(true);
        transport.SetSimulateFailure(true);
        var f1 = await dispatcher.DispatchPacketAsync(CreatePacket("FAIL-1"));
        var f2 = await dispatcher.DispatchPacketAsync(CreatePacket("FAIL-2"));
        var f3 = await dispatcher.DispatchPacketAsync(CreatePacket("FAIL-3"));
        Assert.All([f1, f2, f3], r =>
        {
            Assert.False(r.Success);
            Assert.False(r.IsDelivered);
            Assert.Equal(SyncDeliveryStatus.Failed, r.Status);
        });

        var cbOpen = await dispatcher.DispatchPacketAsync(CreatePacket("CB-1"));
        Assert.False(cbOpen.Success);
        Assert.False(cbOpen.IsDelivered);
        Assert.True(cbOpen.CircuitOpen);
        Assert.Equal(SyncDeliveryStatus.DeferredCircuitOpen, cbOpen.Status);
        Assert.Equal(1, dispatcher.GetHandshakeStatus().TotalPacketsDispatched);
    }

    [Fact]
    public async Task ZeroDeliveryTransport_DoesNotRecordFakeHandshakeOrIncrementCounter()
    {
        var transport = new ZeroDeliveryStubTransport();
        var probe = new NetworkConnectivityProbe(initialConnected: true);
        var registry = new CircuitBreakerRegistry();
        var dispatcher = new DeltaSyncDispatcher(transport, probe, registry, NullLogger<DeltaSyncDispatcher>.Instance);

        var result = await dispatcher.DispatchPacketAsync(CreatePacket("ZERO-1"));

        Assert.True(result.Success);
        Assert.Equal(0, result.DeliveredCount);
        Assert.False(result.IsDelivered);
        Assert.Equal(SyncDeliveryStatus.SkippedEmpty, result.Status);

        var status = dispatcher.GetHandshakeStatus();
        Assert.Null(status.LastHandshakeUtc);
        Assert.Equal(0, status.TotalPacketsDispatched);
    }

    [Theory]
    [InlineData("ftp://sync.example.com/api/sync/deltas/")]
    [InlineData("file:///c:/sync/deltas")]
    [InlineData("ws://sync.example.com/api/sync/deltas")]
    [InlineData("/relative/path")]
    [InlineData("   ")]
    public void ConnectedMode_RejectsNonHttpAndMalformedEndpoints(string invalidEndpoint)
    {
        var options = new SyncTransportOptions
        {
            DeploymentMode = SyncDeploymentMode.Connected,
            Enabled = true,
            EndpointUri = invalidEndpoint,
            SharedReplicationSecret = "valid-secret"
        };

        Assert.False(options.Validate(out var errors));
        Assert.Contains(errors, e => e.Contains("EndpointUri", StringComparison.Ordinal));
        Assert.Throws<InvalidOperationException>(() => options.EnsureValid());
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(5, true)]
    [InlineData(20, true)]
    [InlineData(-1, false)]
    [InlineData(21, false)]
    public void MaxRetryAttempts_EnforcesBounds(int maxRetries, bool expectedValid)
    {
        var options = new SyncTransportOptions { MaxRetryAttempts = maxRetries };
        var valid = options.Validate(out var errors);

        Assert.Equal(expectedValid, valid);
        if (!expectedValid)
        {
            Assert.Contains(errors, e => e.Contains("MaxRetryAttempts", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(3600, true)]
    [InlineData(3601, false)]
    public void AllowedClockSkewSeconds_EnforcesBounds(int skewSeconds, bool expectedValid)
    {
        var options = new SyncTransportOptions { AllowedClockSkewSeconds = skewSeconds };
        var valid = options.Validate(out var errors);

        Assert.Equal(expectedValid, valid);
        if (!expectedValid)
        {
            Assert.Contains(errors, e => e.Contains("AllowedClockSkewSeconds", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task HttpDeltaSyncSender_RejectsOversizedPayloadWithoutDelivery()
    {
        var options = Options.Create(new SyncTransportOptions
        {
            DeploymentMode = SyncDeploymentMode.Connected,
            Enabled = true,
            EndpointUri = "https://sync.branch.example/api/sync/deltas/",
            SharedReplicationSecret = "test-secret",
            MaxPayloadSizeBytes = 32
        });

        using var sender = new HttpDeltaSyncSender(options, NullLogger<HttpDeltaSyncSender>.Instance);
        var result = await sender.SendPacketAsync(CreatePacket("BIG-1", new { Data = new string('x', 200) }));

        Assert.False(result.Success);
        Assert.False(result.IsDelivered);
        Assert.Equal(SyncDeliveryStatus.Failed, result.Status);
        Assert.Contains("maximum allowable limit", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SyncIngestionEngine_RejectsTamperedPayloadReusingSameIdempotencyKey()
    {
        var handler = new CountingHandler();
        var idempotencyStore = new InMemorySyncIdempotencyStore();
        var engine = new SyncIngestionEngine([handler], idempotencyStore, NullLogger<SyncIngestionEngine>.Instance);

        var branchId = Guid.NewGuid();
        var terminalId = Guid.NewGuid();
        const string sharedKey = "term-a:inv:ORD-777";

        var original = SyncPacket.Create(
            branchId, terminalId, SyncEntityKinds.InventoryStockDelta, "ORD-777",
            SyncOperations.Delta, new { Qty = -1 }, idempotencyKey: sharedKey);

        var tampered = SyncPacket.Create(
            branchId, terminalId, SyncEntityKinds.InventoryStockDelta, "ORD-777",
            SyncOperations.Delta, new { Qty = -999 }, idempotencyKey: sharedKey);

        var first = await engine.IngestAsync(original);
        var duplicate = await engine.IngestAsync(original);
        var reuse = await engine.IngestAsync(tampered);

        Assert.Equal(SyncIngestionStatus.Applied, first.Status);
        Assert.Equal(SyncIngestionStatus.AlreadyProcessed, duplicate.Status);
        Assert.Equal(SyncIngestionStatus.Rejected, reuse.Status);
        Assert.Contains("conflicting payload", reuse.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, handler.CallCount);
    }

    private sealed class ZeroDeliveryStubTransport : IDeltaSyncTransport
    {
        public Task<SyncTransportResult> SendPacketAsync(SyncPacket packet, CancellationToken cancellationToken = default)
            => Task.FromResult(SyncTransportResult.Succeeded(0));

        public Task<SyncTransportResult> SendBatchAsync(IReadOnlyList<SyncPacket> packets, CancellationToken cancellationToken = default)
            => Task.FromResult(SyncTransportResult.Succeeded(0));
    }

    private sealed class CountingHandler : ISyncIngestionHandler
    {
        public string EntityKind => SyncEntityKinds.InventoryStockDelta;
        public int CallCount { get; private set; }

        public Task<SyncIngestionResult> IngestAsync(SyncPacket packet, CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(SyncIngestionResult.Applied(packet));
        }
    }
}
