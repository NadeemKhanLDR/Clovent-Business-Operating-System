#if DEBUG
using Clovent.Desktop.Sync;
using Clovent.Platform.Sync;
using Clovent.Restaurant.Application.Outbox.Dtos;
using Xunit;

namespace Clovent.Desktop.Tests.Printing;

public class QaShiftTransportTests
{
    [Fact]
    public async Task OnlyCurrentQaShiftIsAcceptedAndRetriesAreIdempotent()
    {
        var terminal = Guid.NewGuid();
        var branch = Guid.NewGuid();
        var user = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var shift = new ShiftSummaryDeltaSyncPayload(terminal, branch, 1, user, "QA", now.AddHours(-1), now,
            0, 0, 0, 0, 0, 0, now);
        SyncPacket Packet(ShiftSummaryDeltaSyncPayload s) => SyncPacket.Create(branch, terminal,
            SyncEntityKinds.ShiftSummary, $"{branch}:{terminal}:1", SyncOperations.Snapshot, s, idempotencyKey: "test");
        Guid? active = null;
        var receiver = new QaShiftTransport(terminal, folder, now, () => active);
        Assert.False((await receiver.SendPacketAsync(Packet(shift))).Success);
        active = user;
        Assert.False((await receiver.SendPacketAsync(Packet(shift with { TerminalId = Guid.NewGuid() }))).Success);
        Assert.False((await receiver.SendPacketAsync(Packet(shift with { ClosedAtUtc = now.AddDays(-1) }))).Success);
        Assert.False(Directory.Exists(folder));
        try
        {
            Assert.True((await receiver.SendBatchAsync([Packet(shift)])).Success);
            Assert.True((await receiver.SendPacketAsync(Packet(shift))).Success);
            await Assert.ThrowsAsync<InvalidOperationException>(() => receiver.SendPacketAsync(Packet(shift with { NetSales = 1 })));
            Assert.Single(Directory.GetFiles(folder));
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                File.Delete(Path.Combine(folder, SyncPacket.ComputeSha256("test")[..32]+".txt"));
                Directory.Delete(folder);
            }
        }
    }
}
#endif
