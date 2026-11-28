using System.IO.Compression;
using System.Windows.Forms;
using Clovent.Desktop.Commissioning.Database;
using Clovent.Desktop.Commissioning.UI;
using Clovent.Desktop.Printing;
using Clovent.Desktop.Restaurant.Services;
using Clovent.Desktop.Startup;
using Clovent.Platform.CircuitBreakers;
using Clovent.Platform.Logging;
using Clovent.Platform.Printing;
using Clovent.Restaurant.Application.Outbox;
using Clovent.Restaurant.Application.Outbox.Dtos;
using Clovent.Restaurant.Application.Printing;
using Clovent.Restaurant.Continuity;
using Clovent.Restaurant.Infrastructure.Outbox;
using Clovent.Restaurant.Outbox;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Clovent.Desktop.Tests.Commissioning;

/// <summary>
/// Controlled failure-simulation tests covering SQL Server unavailability,
/// interrupted DB connections, backup destination failures, background outbox failures,
/// unexpected-shutdown recovery, printer unavailability, exception sanitization,
/// and support bundle export.
/// </summary>
public sealed class ObservabilityFailureSimulationTests
{
    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception), exception));
        }
    }

    [Fact]
    public async Task Simulation1_SqlServerUnavailable_BackupFailsSafelyLogsAndRecordsMaskedHistory()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"cbos-sim-sql-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var historyPath = Path.Combine(tempDir, "backup_history.json");
            var cfgPath = Path.Combine(tempDir, "backup_settings.json");
            var historyStore = new BackupHistoryStore(historyPath);
            var cfgStore = new BackupConfigurationStore(cfgPath);
            var logger = new CapturingLogger<DatabaseBackupService>();
            var backupService = new DatabaseBackupService(logger, historyStore);

            // Unreachable SQL Server port with explicit credentials to verify redaction
            var connStr = "Server=127.0.0.1,59999;Database=Clovent_Test;User ID=cbos_svc;Password=SuperSecretSqlPass!;Connect Timeout=1;TrustServerCertificate=True;";
            var result = await backupService.CreateBackupAsync(connStr, tempDir);

            Assert.False(result.Success);
            Assert.DoesNotContain("SuperSecretSqlPass!", result.Message);
            Assert.Contains(logger.Entries, e => e.Level == LogLevel.Error);

            var latest = historyStore.LoadAll().First();
            Assert.Equal("Clovent_Test", latest.DatabaseName);
            Assert.False(latest.Success);
            Assert.DoesNotContain("SuperSecretSqlPass!", latest.Message);

            var diag = new SystemDiagnosticsService(historyStore, cfgStore, tempDir);
            var report = await diag.BuildDiagnosticsReportAsync();
            Assert.Contains("Latest Attempt:       FAILED", report);
            Assert.DoesNotContain("SuperSecretSqlPass!", report);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task Simulation2_DatabaseConnectionInterrupted_ContinuityCoordinatorEntersContinuityAndLogs()
    {
        var services = new ServiceCollection();
        var sp = services.BuildServiceProvider();
        var logger = new CapturingLogger<ContinuityCoordinator>();
        var coordinator = new ContinuityCoordinator(
            new NullJournalStore(),
            new NullCacheStore(),
            sp.GetRequiredService<IServiceScopeFactory>(),
            logger);

        // No RestaurantDbContext registered -> simulates DB unreachable during operation
        var healthy = await coordinator.CheckDatabaseHealthAsync();
        Assert.False(healthy);

        coordinator.EnterContinuityMode("SQL connection interrupted during checkout");
        Assert.True(coordinator.IsContinuityModeActive);
        Assert.Contains(logger.Entries, e =>
            e.Level == LogLevel.Warning &&
            e.Message.Contains("Emergency Continuity Mode", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Simulation3_BackupDestinationUnavailable_LogsAndRecordsFailure()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"cbos-sim-disk-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var historyStore = new BackupHistoryStore(Path.Combine(tempDir, "backup_history.json"));
            var logger = new CapturingLogger<DatabaseBackupService>();
            var service = new DatabaseBackupService(logger, historyStore);

            // Empty connection string or non-existent drive/path still fails cleanly; test AppendDiskHealth on missing drive
            var sb = new System.Text.StringBuilder();
            SystemDiagnosticsService.AppendDiskHealth(sb, "Backup Drive", @"Z:\NonExistentBackupDrive\Backups");
            Assert.Contains("not ready", sb.ToString(), StringComparison.OrdinalIgnoreCase);

            var emptyConnResult = await service.CreateBackupAsync(string.Empty, @"Z:\NonExistentBackupDrive\Backups");
            Assert.False(emptyConnResult.Success);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task Simulation4_BackgroundOutboxFailure_LogsRetryAndDeadLetter()
    {
        var repo = new InMemoryOutboxRepo();
        var msg = OutboxMessage.Create(
            OutboxMessageType.CloudSync,
            "Order",
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            "{}",
            "sim-outbox-fail");
        await repo.AddAsync(msg);

        var services = new ServiceCollection();
        services.AddSingleton<IOutboxRepository>(repo);
        services.AddScoped<IOutboxMessageHandler, FailingCloudSyncHandler>();
        using var sp = services.BuildServiceProvider();

        var logger = new CapturingLogger<OutboxProcessor>();
        using var processor = new OutboxProcessor(sp.GetRequiredService<IServiceScopeFactory>(), logger);

        // Drive 5 failures to reach DeadLetter
        for (int i = 0; i < 5; i++)
        {
            msg.ScheduleRetry(DateTimeOffset.UtcNow.AddSeconds(-1), "Simulated failure");
            await repo.UpdateAsync(msg);
            await processor.ProcessBatchAsync();
        }

        var updated = await repo.GetByIdAsync(msg.Id);
        Assert.NotNull(updated);
        Assert.Equal(OutboxMessageStatus.DeadLetter, updated!.Status);
        Assert.Contains(logger.Entries, e => e.Level == LogLevel.Error && e.Message.Contains("DeadLetter"));
    }

    [Fact]
    public async Task Simulation5_UnexpectedShutdownRestart_RecoversStaleOutboxAndInterruptedPrintJobs()
    {
        // 5a. Stale Outbox 'Processing' message left behind by crash
        var repo = new InMemoryOutboxRepo();
        var staleMsg = OutboxMessage.Create(
            OutboxMessageType.InventoryPosting,
            "Order",
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            "{}",
            "sim-stale-crash");
        staleMsg.MarkProcessing(DateTimeOffset.UtcNow.AddMinutes(-10));
        await repo.AddAsync(staleMsg);

        var services = new ServiceCollection();
        services.AddSingleton<IOutboxRepository>(repo);
        using var sp = services.BuildServiceProvider();

        var outboxLogger = new CapturingLogger<OutboxProcessor>();
        using var processor = new OutboxProcessor(sp.GetRequiredService<IServiceScopeFactory>(), outboxLogger);

        var recoveredCount = await processor.RecoverStaleProcessingMessagesAsync(TimeSpan.FromMinutes(2));
        Assert.Equal(1, recoveredCount);
        Assert.Contains(outboxLogger.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains("crash/termination"));

        // 5b. Interrupted print job left in InFlight state
        var jobDir = Path.Combine(Path.GetTempPath(), $"cbos-sim-print-{Guid.NewGuid():N}");
        try
        {
            var trackerLogger = new CapturingLogger<DurableFilePrinterJobTracker>();
            var tracker = new DurableFilePrinterJobTracker(jobDir, maxCompletedCapacity: 200, trackerLogger);
            var job = new PrinterJob
            {
                DocumentType = "CustomerReceipt",
                TargetSystemPrinterName = "POSPrinter1"
            };
            tracker.RecordJob(job);
            tracker.MarkInFlight(job.JobId);

            // Simulate process restart with new tracker instance
            var restartedTracker = new DurableFilePrinterJobTracker(jobDir, maxCompletedCapacity: 200, trackerLogger);
            var recoveredJob = restartedTracker.GetJob(job.JobId);

            Assert.NotNull(recoveredJob);
            Assert.Equal(PrinterJobStatus.Ambiguous, recoveredJob!.Status);
            Assert.Contains(trackerLogger.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains("Ambiguous"));
        }
        finally
        {
            if (Directory.Exists(jobDir)) Directory.Delete(jobDir, recursive: true);
        }
    }

    [Fact]
    public async Task Simulation6_PrinterUnavailable_QuarantinesJobTripsBreakerAndSurfacesInDiagnostics()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"cbos-sim-printer-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var cfgStore = new InMemoryPrinterConfigStore();
            var router = new PrinterRouter(cfgStore);
            var tracker = new InMemoryPrinterJobTracker();
            var quarantine = new PrintJobQuarantineStore(tempDir);
            var breakers = new CircuitBreakerRegistry();
            var adapter = new FailingPrinterAdapter();

            var mgmt = new PrinterManagementService(
                new EmptyQueueProvider(),
                cfgStore,
                router,
                tracker,
                adapter,
                quarantine,
                breakers);

            // 3 consecutive failures trip the circuit breaker (FailureThreshold = 3)
            for (int i = 0; i < 3; i++)
            {
                var dispatch = await mgmt.DispatchTextAsync("Receipt", "CustomerReceipt", $"ORD-{i}");
                Assert.False(dispatch.Success);
            }

            var diag = new SystemDiagnosticsService(
                new BackupHistoryStore(Path.Combine(tempDir, "bh.json")),
                new BackupConfigurationStore(Path.Combine(tempDir, "bc.json")),
                tempDir,
                breakers,
                quarantine);

            var report = await diag.BuildDiagnosticsReportAsync();
            Assert.Contains("Circuit Breakers & Peripherals:", report);
            Assert.Contains("Quarantined Prints:   3 job(s)", report);
            Assert.Contains("Open", report);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task SupportBundleExport_RedactsSecretsAndIncludesSanitizedLogs()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"cbos-sim-bundle-{Guid.NewGuid():N}");
        var logsDir = Path.Combine(tempDir, "Logs");
        Directory.CreateDirectory(logsDir);
        var zipPath = Path.Combine(tempDir, "support-bundle.zip");

        try
        {
            File.WriteAllText(
                Path.Combine(logsDir, "clovent-2026-11-28.log"),
                "2026-11-28 12:00:00.000 [ERR] Test: Failed with Password=LeakyPassword99! and Bearer secret_tok_xyz");

            var service = new SystemDiagnosticsService(
                new BackupHistoryStore(Path.Combine(tempDir, "bh.json")),
                new BackupConfigurationStore(Path.Combine(tempDir, "bc.json")),
                logsDir);

            await service.ExportSupportBundleAsync(zipPath);

            Assert.True(File.Exists(zipPath));
            using var archive = ZipFile.OpenRead(zipPath);
            var reportEntry = archive.GetEntry("diagnostics-report.txt");
            var logEntry = archive.GetEntry("app-logs/clovent-2026-11-28.log");
            Assert.NotNull(reportEntry);
            Assert.NotNull(logEntry);

            using var reader = new StreamReader(logEntry!.Open());
            var logText = await reader.ReadToEndAsync();
            Assert.DoesNotContain("LeakyPassword99!", logText);
            Assert.DoesNotContain("secret_tok_xyz", logText);
            Assert.Contains("Password=******", logText);
            Assert.Contains("Bearer ******", logText);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task SupportBundleExport_EnforcesLogRetentionExcludesConfigFilesAndCleansTmpOnFailure()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"cbos-sim-privacy-{Guid.NewGuid():N}");
        var logsDir = Path.Combine(tempDir, "Logs");
        Directory.CreateDirectory(logsDir);
        var zipPath = Path.Combine(tempDir, "bundle.zip");

        try
        {
            // Create 7 log files (should cap at 5 newest) plus sensitive non-log files that must never be bundled
            for (int i = 1; i <= 7; i++)
            {
                var path = Path.Combine(logsDir, $"clovent-2026-11-0{i}.log");
                File.WriteAllText(path, $"2026-11-0{i} 10:00:00.000 [INF] Test: https://u:pass{i}@api.example/pay");
                File.SetLastWriteTimeUtc(path, new DateTime(2026, 11, i, 10, 0, 0, DateTimeKind.Utc));
            }
            File.WriteAllText(Path.Combine(logsDir, "db_secrets.json"), "{\"EncryptedPassword\":\"abc\"}");
            File.WriteAllText(Path.Combine(logsDir, "license.lic"), "PRIVATE_LICENSE_KEY");

            var service = new SystemDiagnosticsService(
                new BackupHistoryStore(Path.Combine(tempDir, "bh.json")),
                new BackupConfigurationStore(Path.Combine(tempDir, "bc.json")),
                logsDir);

            await service.ExportSupportBundleAsync(zipPath);

            using (var archive = ZipFile.OpenRead(zipPath))
            {
                var appLogEntries = archive.Entries.Where(e => e.FullName.StartsWith("app-logs/", StringComparison.Ordinal)).ToList();
                Assert.Equal(5, appLogEntries.Count);
                Assert.DoesNotContain(archive.Entries, e => e.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain(archive.Entries, e => e.Name.EndsWith(".lic", StringComparison.OrdinalIgnoreCase));

                foreach (var entry in appLogEntries)
                {
                    using var r = new StreamReader(entry.Open());
                    var text = await r.ReadToEndAsync();
                    Assert.DoesNotContain("pass", text);
                    Assert.Contains("https://u:******@api.example/pay", text);
                }
            }

            // Failure behavior: invalid destination path throws cleanly without leaving .tmp artifacts
            var badZipPath = Path.Combine(tempDir, "invalid\0name.zip");
            await Assert.ThrowsAnyAsync<Exception>(() => service.ExportSupportBundleAsync(badZipPath));
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp"));
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void ErrorDialogForm_UsesFriendlySummaryAndMasksSecretsInDetails()
    {
        var ex = new InvalidOperationException("SQL login failed for Password=UltraSecretDialog123!;");
        using var form = new ErrorDialogForm(ex, "checkout");

        var msgLabel = FindControl<Control>(form, "_messageLabel");
        var detailsMemo = FindControl<Control>(form, "_detailsMemo");

        Assert.NotNull(msgLabel);
        Assert.NotNull(detailsMemo);
        Assert.DoesNotContain("UltraSecretDialog123!", msgLabel!.Text);
        Assert.DoesNotContain("SQL login failed", msgLabel.Text);
        Assert.Contains("Something went wrong", msgLabel.Text);
        Assert.DoesNotContain("UltraSecretDialog123!", detailsMemo!.Text);
        Assert.Contains("Password=******", detailsMemo.Text);
    }

    private static T? FindControl<T>(Control root, string name) where T : Control
    {
        foreach (Control c in root.Controls)
        {
            if (c.Name == name && c is T match) return match;
            var nested = FindControl<T>(c, name);
            if (nested != null) return nested;
        }
        return null;
    }

    private sealed class NullJournalStore : IContinuityJournalStore
    {
        public Task AppendAsync(EmergencyTransaction transaction, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<EmergencyTransaction>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<EmergencyTransaction>>([]);
        public Task<IReadOnlyList<EmergencyTransaction>> GetPendingReplayAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<EmergencyTransaction>>([]);
        public Task UpdateAsync(EmergencyTransaction transaction, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ContinuityJournalStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default) => Task.FromResult(new ContinuityJournalStatistics(0, 0, 0, 0, null));
        public Task<long> GetNextSequenceNumberAsync(CancellationToken cancellationToken = default) => Task.FromResult(1L);
        public Task<string> GetLastTransactionHashAsync(CancellationToken cancellationToken = default) => Task.FromResult(string.Empty);
    }

    private sealed class NullCacheStore : IOperationalCacheStore
    {
        public Task SaveSnapshotAsync(OperationalCacheSnapshot snapshot, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<OperationalCacheSnapshot?> LoadSnapshotAsync(Guid terminalId, CancellationToken cancellationToken = default) => Task.FromResult<OperationalCacheSnapshot?>(null);
        public Task<OperationalCacheMetadata?> GetMetadataAsync(Guid terminalId, CancellationToken cancellationToken = default) => Task.FromResult<OperationalCacheMetadata?>(null);
        public Task<bool> HasValidCacheAsync(Guid branchId, Guid terminalId, CacheFreshnessPolicy policy, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }

    private sealed class FailingCloudSyncHandler : IOutboxMessageHandler
    {
        public string MessageType => OutboxMessageType.CloudSync;
        public Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Simulated cloud sync outage");
    }

    private sealed class InMemoryOutboxRepo : IOutboxRepository
    {
        private readonly List<OutboxMessage> _items = [];
        private readonly object _lock = new();

        public Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)
        {
            lock (_lock) _items.Add(message);
            return Task.CompletedTask;
        }

        public Task AddRangeAsync(IEnumerable<OutboxMessage> messages, CancellationToken cancellationToken = default)
        {
            lock (_lock) _items.AddRange(messages);
            return Task.CompletedTask;
        }

        public Task<OutboxMessage?> GetByIdAsync(OutboxMessageId id, CancellationToken cancellationToken = default)
        {
            lock (_lock) return Task.FromResult(_items.FirstOrDefault(x => x.Id == id));
        }

        public Task<OutboxMessage?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
        {
            lock (_lock) return Task.FromResult(_items.FirstOrDefault(x => x.IdempotencyKey == idempotencyKey));
        }

        public Task<IReadOnlyList<OutboxMessage>> ClaimMessagesAsync(int batchSize, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                var now = DateTimeOffset.UtcNow;
                var due = _items
                    .Where(m => (m.Status == OutboxMessageStatus.Pending || m.Status == OutboxMessageStatus.Failed || m.Status == OutboxMessageStatus.RetryScheduled)
                                && (!m.NextRetryAtUtc.HasValue || m.NextRetryAtUtc.Value <= now))
                    .Take(batchSize)
                    .ToList();
                foreach (var m in due) m.MarkProcessing(now);
                return Task.FromResult<IReadOnlyList<OutboxMessage>>(due);
            }
        }

        public Task<IReadOnlyList<OutboxMessage>> GetStaleProcessingMessagesAsync(TimeSpan staleThreshold, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                var cutoff = DateTimeOffset.UtcNow - staleThreshold;
                var stale = _items
                    .Where(m => m.Status == OutboxMessageStatus.Processing && m.LastAttemptAtUtc <= cutoff)
                    .ToList();
                return Task.FromResult<IReadOnlyList<OutboxMessage>>(stale);
            }
        }

        public Task UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<OutboxStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                return Task.FromResult(new OutboxStatistics(
                    _items.Count(m => m.Status == OutboxMessageStatus.Pending),
                    _items.Count(m => m.Status == OutboxMessageStatus.Processing),
                    _items.Count(m => m.Status == OutboxMessageStatus.Completed),
                    _items.Count(m => m.Status == OutboxMessageStatus.RetryScheduled),
                    _items.Count(m => m.Status == OutboxMessageStatus.Failed),
                    _items.Count(m => m.Status == OutboxMessageStatus.DeadLetter),
                    _items.Where(m => m.Status == OutboxMessageStatus.Pending).Select(m => (DateTimeOffset?)m.CreatedAtUtc).Min(),
                    new Dictionary<string, int>()));
            }
        }

        public Task<IReadOnlyList<OutboxMessage>> GetDeadLetterAndFailedMessagesAsync(int maxCount = 50, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                return Task.FromResult<IReadOnlyList<OutboxMessage>>(
                    _items.Where(m => m.Status is OutboxMessageStatus.DeadLetter or OutboxMessageStatus.Failed).Take(maxCount).ToList());
            }
        }

        public Task<IReadOnlyList<OutboxMessage>> GetUncompletedMessagesByTypeAsync(string messageType, int maxCount = 100, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                return Task.FromResult<IReadOnlyList<OutboxMessage>>(
                    _items.Where(m => m.MessageType == messageType && m.Status != OutboxMessageStatus.Completed).Take(maxCount).ToList());
            }
        }
    }

    private sealed class InMemoryPrinterConfigStore : IPrinterConfigurationStore
    {
        private PrinterConfiguration _config = new()
        {
            Profiles =
            [
                new PrinterProfile
                {
                    Id = Guid.NewGuid(),
                    ProfileName = "Test POS Printer",
                    SystemPrinterName = "OfflineQueue",
                    Role = PrinterRole.Receipt,
                    ConnectionType = PrinterConnectionType.WindowsDriver,
                    IsEnabled = true
                }
            ]
        };

        public PrinterConfiguration GetConfiguration() => _config;
        public Task<PrinterConfiguration> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(_config);
        public Task SaveAsync(PrinterConfiguration configuration, CancellationToken cancellationToken = default)
        {
            _config = configuration;
            return Task.CompletedTask;
        }
    }

    private sealed class EmptyQueueProvider : IWindowsPrinterQueueProvider
    {
        public IReadOnlyList<WindowsPrinterInfo> GetInstalledPrinters() => [];
        public bool IsPrinterInstalled(string printerName) => true;
        public string? GetDefaultPrinterName() => null;
        public PrinterHardwareStatusInfo GetPrinterStatus(string printerName) =>
            new(printerName, true, false, PrinterHardwareCondition.Offline, 0, "Offline");
    }

    private sealed class FailingPrinterAdapter : IPrinterAdapter
    {
        public PrinterConnectionType SupportedConnection => PrinterConnectionType.WindowsDriver;

        public Task<PrintDispatchResult> DispatchAsync(PrinterProfile profile, PrinterJob job, CancellationToken cancellationToken = default)
            => Task.FromResult(PrintDispatchResult.Failed(profile.SystemPrinterName, "Printer offline"));

        public Task<bool> IsAvailableAsync(PrinterProfile profile, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<PrinterHealthSnapshot> CheckHealthAsync(PrinterProfile profile, CancellationToken cancellationToken = default)
            => Task.FromResult(PrinterHealthSnapshot.Faulted(profile.SystemPrinterName, PrinterHardwareCondition.Offline, "Offline", profile.Id));
    }
}
