using Clovent.Desktop.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Clovent.Desktop.Commissioning.Database;

/// <summary>
/// Periodically executes non-blocking COPY_ONLY database backups when scheduled backups
/// are enabled in <see cref="BackupConfigurationStore"/>.
/// </summary>
public sealed class ScheduledBackupHostedService(
    IDatabaseBackupService backupService,
    IConfiguration configuration,
    ILogger<ScheduledBackupHostedService> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(15);

    private readonly TaskCompletionSource _initialDelayStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal Task InitialDelayStarted => _initialDelayStarted.Task;

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var initialTimer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        using var pollTimer = new PeriodicTimer(PollInterval);
        // Disposing the timers completes any pending wait with false on normal shutdown.
        using var stopRegistration = stoppingToken.Register(() =>
        {
            initialTimer.Dispose();
            pollTimer.Dispose();
        });

        var firstTick = initialTimer.WaitForNextTickAsync();
        _initialDelayStarted.TrySetResult();
        if (!await firstTick.ConfigureAwait(false) || stoppingToken.IsCancellationRequested)
            return;

        initialTimer.Dispose();
        await TryRunScheduledBackupAsync(stoppingToken).ConfigureAwait(false);

        while (await pollTimer.WaitForNextTickAsync().ConfigureAwait(false) && !stoppingToken.IsCancellationRequested)
        {
            await TryRunScheduledBackupAsync(stoppingToken).ConfigureAwait(false);
        }
    }

    internal async Task TryRunScheduledBackupAsync(CancellationToken ct)
    {
        try
        {
            var configStore = new BackupConfigurationStore();
            var config = configStore.Load();
            if (!config.ScheduledBackupEnabled)
            {
                return;
            }

            var interval = TimeSpan.FromHours(Math.Max(1, config.ScheduledBackupIntervalHours));
            var now = DateTimeOffset.UtcNow;
            if (config.LastScheduledBackupUtc.HasValue && (now - config.LastScheduledBackupUtc.Value) < interval)
            {
                return;
            }

            var connectionString = DatabaseSecretStore.ResolveConnectionString(configuration);
            var (success, backupPath, message) = await backupService
                .CreateBackupAsync(connectionString, config.BackupDirectory, ct)
                .ConfigureAwait(false);

            if (success)
            {
                config.LastScheduledBackupUtc = now;
                configStore.Save(config);
                logger.LogInformation("Scheduled backup succeeded: {BackupPath}", backupPath);
            }
            else
            {
                logger.LogWarning("Scheduled backup failed: {Message}", message);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Unhandled error in scheduled backup check.");
        }
    }
}
