using System.Net;
using Clovent.Platform.Sync;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clovent.Platform.Tests.Sync;

public sealed class HttpDeltaSyncReceiverSecurityTests
{
    private const string TestSecret = "test-deployment-replication-secret-32chars!";

    private sealed class NoopIngestionEngine : ISyncIngestionEngine
    {
        public Task<SyncIngestionResult> IngestAsync(SyncPacket packet, CancellationToken cancellationToken = default) =>
            Task.FromResult(SyncIngestionResult.Applied(packet, "ok"));

        public Task<IReadOnlyList<SyncIngestionResult>> IngestBatchAsync(IReadOnlyList<SyncPacket> packets, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SyncIngestionResult>>(packets.Select(p => SyncIngestionResult.Applied(p, "ok")).ToList());

        public Task<SyncIngestionResult> ResolveStagedConflictAsync(
            Guid conflictId,
            SyncConflictStatus decision,
            Guid reviewerUserId,
            string? notes = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    [Fact]
    public void SyncTransportOptions_DisabledByDefault_AndHasNoHardcodedSecret()
    {
        var defaults = new SyncTransportOptions();

        Assert.False(defaults.Enabled);
        Assert.True(string.IsNullOrEmpty(defaults.SharedReplicationSecret));
    }

    [Fact]
    public async Task HttpDeltaSyncReceiver_StartAsync_WhenDisabledOrSecretMissing_FailsClosed()
    {
        var options = Options.Create(new SyncTransportOptions());
        using var receiver = new HttpDeltaSyncReceiver(new NoopIngestionEngine(), options, NullLogger<HttpDeltaSyncReceiver>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => receiver.StartAsync(CancellationToken.None));
    }

    [Fact]
    public async Task HttpDeltaSyncSender_SendBatchAsync_WhenDisabledOrSecretMissing_FailsClosed()
    {
        var options = Options.Create(new SyncTransportOptions());
        using var sender = new HttpDeltaSyncSender(options, NullLogger<HttpDeltaSyncSender>.Instance);
        var packet = SyncPacket.Create(Guid.NewGuid(), Guid.NewGuid(), "TestEntity", "E-1", SyncOperations.Delta, new { Val = 1 });

        var result = await sender.SendPacketAsync(packet);

        Assert.False(result.Success);
        Assert.Contains("disabled", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidateRequestHeaders_WithForgedHmacSignature_ReturnsUnauthorized()
    {
        var options = Options.Create(new SyncTransportOptions { Enabled = true, SharedReplicationSecret = TestSecret });
        var scope = new SyncScopeContext { OrganizationId = Guid.NewGuid() };
        using var receiver = new HttpDeltaSyncReceiver(new NoopIngestionEngine(), options, NullLogger<HttpDeltaSyncReceiver>.Instance, scope);

        var body = "[]";
        var timestamp = DateTimeOffset.UtcNow.ToString("O");
        var forgedSig = HttpDeltaSyncSender.ComputeHmacSignature(timestamp, body, "wrong-secret-key");

        var result = receiver.ValidateRequestHeaders(timestamp, forgedSig, scope.OrganizationId.ToString(), body);

        Assert.NotNull(result);
        Assert.Equal(HttpStatusCode.Unauthorized, result.Value.StatusCode);
    }

    [Fact]
    public void ValidateRequestHeaders_WithMalformedTimestampHeader_ReturnsUnauthorized()
    {
        var options = Options.Create(new SyncTransportOptions { Enabled = true, SharedReplicationSecret = TestSecret });
        var scope = new SyncScopeContext { OrganizationId = Guid.NewGuid() };
        using var receiver = new HttpDeltaSyncReceiver(new NoopIngestionEngine(), options, NullLogger<HttpDeltaSyncReceiver>.Instance, scope);

        var body = "[]";
        var timestamp = "not-a-valid-timestamp";
        var sig = HttpDeltaSyncSender.ComputeHmacSignature(timestamp, body, TestSecret);

        var result = receiver.ValidateRequestHeaders(timestamp, sig, scope.OrganizationId.ToString(), body);

        Assert.NotNull(result);
        Assert.Equal(HttpStatusCode.Unauthorized, result.Value.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void ValidateRequestHeaders_WithMissingOrEmptyOrgHeaderWhenHostScoped_ReturnsForbidden(string? orgHeader)
    {
        var options = Options.Create(new SyncTransportOptions { Enabled = true, SharedReplicationSecret = TestSecret });
        var scope = new SyncScopeContext { OrganizationId = Guid.NewGuid() };
        using var receiver = new HttpDeltaSyncReceiver(new NoopIngestionEngine(), options, NullLogger<HttpDeltaSyncReceiver>.Instance, scope);

        var body = "[]";
        var timestamp = DateTimeOffset.UtcNow.ToString("O");
        var sig = HttpDeltaSyncSender.ComputeHmacSignature(timestamp, body, TestSecret);

        var result = receiver.ValidateRequestHeaders(timestamp, sig, orgHeader, body);

        Assert.NotNull(result);
        Assert.Equal(HttpStatusCode.Forbidden, result.Value.StatusCode);
    }

    [Fact]
    public void ValidateRequestHeaders_WithValidHeadersAndMatchingOrg_ReturnsNull()
    {
        var options = Options.Create(new SyncTransportOptions { Enabled = true, SharedReplicationSecret = TestSecret });
        var scope = new SyncScopeContext { OrganizationId = Guid.NewGuid() };
        using var receiver = new HttpDeltaSyncReceiver(new NoopIngestionEngine(), options, NullLogger<HttpDeltaSyncReceiver>.Instance, scope);

        var body = "[]";
        var timestamp = DateTimeOffset.UtcNow.ToString("O");
        var sig = HttpDeltaSyncSender.ComputeHmacSignature(timestamp, body, TestSecret);

        var result = receiver.ValidateRequestHeaders(timestamp, sig, scope.OrganizationId.ToString(), body);

        Assert.Null(result);
    }
}
