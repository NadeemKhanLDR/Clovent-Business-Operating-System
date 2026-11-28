using System.Security.Cryptography;
using Clovent.Platform.Security;
using Clovent.Restaurant.Continuity;
using Clovent.Restaurant.Infrastructure.Continuity;
using Xunit;

namespace Clovent.Restaurant.Infrastructure.Tests.Continuity;

[Collection("ContinuityIsolation")]
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public sealed class ContinuityKeyManagementAndMigrationTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _journalPath;
    private readonly string _keyRingPath;

    public ContinuityKeyManagementAndMigrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CBOS_KeyMgmtTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _journalPath = Path.Combine(_tempDir, "journal.dat");
        _keyRingPath = Path.Combine(_tempDir, "hmac-keyring.dat");
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
        }
    }

    private static EmergencyTransaction CreateLegacyTransaction(long seq, string prevHash)
    {
        var txId = Guid.NewGuid();
        var ts = DateTimeOffset.UtcNow;
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        const decimal total = 450.00m;

        var checksum = EmergencyTransaction.ComputeChecksum(txId, seq, ts, "TERM-1", branchId, warehouseId, "Cashier", total, "Cash");
        var hmac = EmergencyTransaction.ComputeHmacSignature(txId, seq, prevHash, ts, "TERM-1", branchId, warehouseId, "Cashier", total, "Cash");

        return new EmergencyTransaction
        {
            TransactionId = txId,
            SequenceNumber = seq,
            TimestampUtc = ts,
            TerminalId = "TERM-1",
            BranchId = branchId,
            WarehouseId = warehouseId,
            CashierId = Guid.NewGuid(),
            CashierName = "Cashier",
            OrderSnapshot = new EmergencyOrderSnapshot("TakeAway", null, null, [], 450m, 0m, 0m, 0m, total, null, null),
            PaymentType = "Cash",
            AmountTendered = 500m,
            ChangeGiven = 50m,
            PreviousTransactionHash = prevHash,
            KeyId = null, // Legacy v0
            HmacSignature = hmac,
            Checksum = checksum
        };
    }

    [Fact]
    public async Task ContinuityJournal_LegacyV0Entry_MigratesToDpapiKeyRing_AndSupportsRotation()
    {
        var keyProvider = new DpapiHmacKeyProvider(_keyRingPath, DataProtectionScope.CurrentUser);
        var store = new ProtectedContinuityJournalStore(_journalPath, DataProtectionScope.CurrentUser, hmacKeyProvider: keyProvider);

        var legacyTx = CreateLegacyTransaction(1, EmergencyTransaction.GenesisHash);
        await store.AppendAsync(legacyTx);

        var migratedCount = await store.MigrateLegacySignaturesAsync();
        Assert.Equal(1, migratedCount);

        var all = await store.GetAllAsync();
        Assert.Single(all);
        Assert.Equal("v1", all[0].KeyId);
        Assert.NotEqual(legacyTx.HmacSignature, all[0].HmacSignature);

        // Rotate key to v2; appending a new v2 entry succeeds while v1 remains verifiable
        var v2 = keyProvider.RotateKey("continuity-journal");
        Assert.Equal("v2", v2.KeyId);

        var tx2Id = Guid.NewGuid();
        var ts2 = DateTimeOffset.UtcNow;
        var branch2 = Guid.NewGuid();
        var wh2 = Guid.NewGuid();
        var checksum2 = EmergencyTransaction.ComputeChecksum(tx2Id, 2, ts2, "TERM-1", branch2, wh2, "Cashier", 200m, "Cash");
        var hmac2 = EmergencyTransaction.ComputeHmacSignature(tx2Id, 2, all[0].HmacSignature, ts2, "TERM-1", branch2, wh2, "Cashier", 200m, "Cash", v2.KeyBytes);

        var tx2 = new EmergencyTransaction
        {
            TransactionId = tx2Id,
            SequenceNumber = 2,
            TimestampUtc = ts2,
            TerminalId = "TERM-1",
            BranchId = branch2,
            WarehouseId = wh2,
            CashierId = Guid.NewGuid(),
            CashierName = "Cashier",
            OrderSnapshot = new EmergencyOrderSnapshot("TakeAway", null, null, [], 200m, 0m, 0m, 0m, 200m, null, null),
            PaymentType = "Cash",
            AmountTendered = 200m,
            ChangeGiven = 0m,
            PreviousTransactionHash = all[0].HmacSignature,
            KeyId = v2.KeyId,
            HmacSignature = hmac2,
            Checksum = checksum2
        };

        await store.AppendAsync(tx2);
        var reloaded = await store.GetAllAsync();
        Assert.Equal(2, reloaded.Count);
        Assert.Equal("v1", reloaded[0].KeyId);
        Assert.Equal("v2", reloaded[1].KeyId);
    }

    [Fact]
    public async Task OperationalCache_LegacyV0Snapshot_MigratesToDpapiKeyRing()
    {
        var keyProvider = new DpapiHmacKeyProvider(_keyRingPath, DataProtectionScope.CurrentUser);
        var store = new ProtectedOperationalCacheStore(_tempDir, DataProtectionScope.CurrentUser, hmacKeyProvider: keyProvider);

        var payload = new OperationalCachePayload();
        var checksum = OperationalCacheSnapshot.ComputePayloadChecksum(payload);
        var terminalId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var legacyHmac = OperationalCacheSnapshot.ComputeHmacSignature(
            OperationalCacheSnapshot.CurrentSchemaVersion,
            "1.0",
            now,
            companyId,
            branchId,
            terminalId,
            warehouseId,
            checksum);

        var metadata = new OperationalCacheMetadata(
            OperationalCacheSnapshot.CurrentSchemaVersion, "1.0", now, now,
            companyId, "Co", branchId, "Br", terminalId, "T1", "T1", warehouseId, "W1",
            "PKR", "Rs.", 2, "DB", "Rev1", 0, 0, 0, 0, checksum, legacyHmac, KeyId: null);

        await store.SaveSnapshotAsync(new OperationalCacheSnapshot(metadata, payload));
        var migrated = await store.MigrateLegacySnapshotAsync(terminalId);

        Assert.True(migrated);
        var loaded = await store.LoadSnapshotAsync(terminalId);
        Assert.NotNull(loaded);
        Assert.Equal("v1", loaded.Metadata.KeyId);
        Assert.NotEqual(legacyHmac, loaded.Metadata.HmacSignature);
    }
}
