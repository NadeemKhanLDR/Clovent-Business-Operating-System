using System;
using System.IO;
using System.Threading.Tasks;
using Clovent.Desktop.Sync;
using Clovent.Restaurant.Outbox;
using Xunit;

namespace Clovent.Desktop.Tests.Sync;

public sealed class JsonFileSyncAdminAuditStoreTests
{
    [Fact]
    public async Task AppendAndLoad_RoundTripsEntriesAcrossStoreInstances()
    {
        var folder = Path.Combine(Path.GetTempPath(), "CBOS-SyncAdminTests", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(folder, "audit.json");
        var timestamp = new DateTimeOffset(2026, 12, 28, 10, 15, 0, TimeSpan.Zero);
        var entry = new SyncAdminAuditEntry(
            Guid.NewGuid(),
            timestamp,
            "Archived",
            Guid.NewGuid(),
            OutboxMessageType.ShiftSummaryDeltaSync,
            "DeadLetter",
            "DeadLetter",
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            "Acceptance Admin",
            "Owner waiver archived",
            "Row preserved in DeadLetter (not delivered); administrative archive only - not marked Completed.");

        try
        {
            var writer = new JsonFileSyncAdminAuditStore(path);
            await writer.AppendAsync(entry);

            var reader = new JsonFileSyncAdminAuditStore(path);
            var entries = await reader.GetAllAsync();

            var loaded = Assert.Single(entries);
            Assert.Equal(entry.AuditId, loaded.AuditId);
            Assert.Equal(entry.TimestampUtc, loaded.TimestampUtc);
            Assert.Equal("Archived", loaded.Action);
            Assert.Equal(entry.JobId, loaded.JobId);
            Assert.Equal(entry.MessageType, loaded.MessageType);
            Assert.Equal("DeadLetter", loaded.PreviousStatus);
            Assert.Equal("DeadLetter", loaded.ResultingStatus);
            Assert.Equal(entry.ActorUserId, loaded.ActorUserId);
            Assert.Equal("Acceptance Admin", loaded.ActorDisplayName);
            Assert.Equal("Owner waiver archived", loaded.Reason);
            Assert.Equal(entry.Outcome, loaded.Outcome);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    [Fact]
    public async Task GetAll_WhenFileMissing_ReturnsEmpty()
    {
        var path = Path.Combine(Path.GetTempPath(), "CBOS-SyncAdminTests", Guid.NewGuid().ToString("N"), "audit.json");

        var store = new JsonFileSyncAdminAuditStore(path);
        var entries = await store.GetAllAsync();

        Assert.Empty(entries);
        Assert.False(File.Exists(path));
    }
}
