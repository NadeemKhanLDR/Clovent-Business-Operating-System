#if DEBUG && CBOS_QA_DEBUG
using System.Text.Json;
using Clovent.Desktop.Printing;
using Clovent.Platform.Sync;
using Clovent.Restaurant.Application.Outbox.Dtos;

namespace Clovent.Desktop.Sync;

internal sealed class QaShiftTransport(Guid terminal, string folder, DateTimeOffset started,
    Func<Guid?> currentQaUser) : IDeltaSyncTransport
{
    public Task<SyncTransportResult> SendBatchAsync(IReadOnlyList<SyncPacket> packets, CancellationToken cancellationToken = default)
        => packets.Count == 1 ? SendPacketAsync(packets[0], cancellationToken)
            : Task.FromResult(SyncTransportResult.Failed("QA shift receiver expects one packet."));

    public async Task<SyncTransportResult> SendPacketAsync(SyncPacket packet, CancellationToken cancellationToken = default)
    {
        if (currentQaUser() is not Guid user || user == Guid.Empty || terminal == Guid.Empty ||
            packet.SourceTerminalId != terminal || packet.SourceBranchId == Guid.Empty ||
            packet.EntityKind != SyncEntityKinds.ShiftSummary || packet.Operation != SyncOperations.Snapshot ||
            string.IsNullOrWhiteSpace(packet.IdempotencyKey) ||
            packet.PayloadHash != SyncPacket.ComputeSha256(packet.PayloadJson))
            return SyncTransportResult.Failed("Packet outside the active QA shift receiver scope.");

        var shift = packet.DeserializePayload<ShiftSummaryDeltaSyncPayload>();
        if (shift == null || shift.CashierId != user || shift.TerminalId != terminal ||
            shift.BranchId != packet.SourceBranchId || shift.ClosedAtUtc is null || shift.ClosedAtUtc < started ||
            packet.EntityId != $"{shift.BranchId}:{terminal}:{shift.ShiftNumber}")
            return SyncTransportResult.Failed("QA shift identity or close time did not match.");

        var id = Guid.ParseExact(SyncPacket.ComputeSha256(packet.IdempotencyKey)[..32], "N");
        var body = JsonSerializer.Serialize(new { Simulation = true, packet.IdempotencyKey, packet.EntityId,
            packet.PayloadHash, packet.PayloadJson });
        await QaFilePrinter.WriteAsync(folder, id, body, cancellationToken).ConfigureAwait(false);
        return SyncTransportResult.Succeeded(1);
    }
}
#endif
