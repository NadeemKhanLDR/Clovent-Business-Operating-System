using System.Net;
using Clovent.Platform.Sync;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clovent.Platform.Tests.Sync;

public sealed class HttpDeltaSyncReceiverSecurityTests
{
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
    public void ValidateRequestHeaders_WithMalformedTimestampHeader_ReturnsUnauthorized()
    {
        var options = Options.Create(new SyncTransportOptions());
        var scope = new SyncScopeContext { OrganizationId = Guid.NewGuid() };
        using var receiver = new HttpDeltaSyncReceiver(new NoopIngestionEngine(), options, NullLogger<HttpDeltaSyncReceiver>.Instance, scope);

        var body = "[]";
        var timestamp = "not-a-valid-timestamp";
        var sig = HttpDeltaSyncSender.ComputeHmacSignature(timestamp, body, options.Value.SharedReplicationSecret);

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
        var options = Options.Create(new SyncTransportOptions());
        var scope = new SyncScopeContext { OrganizationId = Guid.NewGuid() };
        using var receiver = new HttpDeltaSyncReceiver(new NoopIngestionEngine(), options, NullLogger<HttpDeltaSyncReceiver>.Instance, scope);

        var body = "[]";
        var timestamp = DateTimeOffset.UtcNow.ToString("O");
        var sig = HttpDeltaSyncSender.ComputeHmacSignature(timestamp, body, options.Value.SharedReplicationSecret);

        var result = receiver.ValidateRequestHeaders(timestamp, sig, orgHeader, body);

        Assert.NotNull(result);
        Assert.Equal(HttpStatusCode.Forbidden, result.Value.StatusCode);
    }

    [Fact]
    public void ValidateRequestHeaders_WithValidHeadersAndMatchingOrg_ReturnsNull()
    {
        var options = Options.Create(new SyncTransportOptions());
        var scope = new SyncScopeContext { OrganizationId = Guid.NewGuid() };
        using var receiver = new HttpDeltaSyncReceiver(new NoopIngestionEngine(), options, NullLogger<HttpDeltaSyncReceiver>.Instance, scope);

        var body = "[]";
        var timestamp = DateTimeOffset.UtcNow.ToString("O");
        var sig = HttpDeltaSyncSender.ComputeHmacSignature(timestamp, body, options.Value.SharedReplicationSecret);

        var result = receiver.ValidateRequestHeaders(timestamp, sig, scope.OrganizationId.ToString(), body);

        Assert.Null(result);
    }
}
