using System.Text.Json;
using Clovent.Desktop.Commissioning.Security;
using Clovent.Platform.Configuration;

namespace Clovent.Desktop.Commissioning.Database;

/// <summary>
/// Persisted backup destination and schedule settings for CBOS.
/// </summary>
public sealed class BackupConfiguration
{
    /// <summary>Gets or sets the configured backup directory.</summary>
    public string? BackupDirectory { get; set; }
    /// <summary>Gets or sets whether upgrades should create a backup first.</summary>
    public bool AutoBackupBeforeUpgrade { get; set; } = true;
    /// <summary>Gets or sets whether scheduled backups are enabled.</summary>
    public bool ScheduledBackupEnabled { get; set; } = false;
    /// <summary>Gets or sets the interval between scheduled backups in hours.</summary>
    public int ScheduledBackupIntervalHours { get; set; } = 24;
    /// <summary>Gets or sets how many backups rotation retains.</summary>
    public int RetentionCount { get; set; } = 14;
    /// <summary>Gets or sets the UTC timestamp of the last scheduled backup.</summary>
    public DateTimeOffset? LastScheduledBackupUtc { get; set; }
}

/// <summary>
/// Reads and writes <see cref="BackupConfiguration"/> atomically.
/// </summary>
public sealed class BackupConfigurationStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly Lock FileLock = new();

    private readonly string _filePath;
    private readonly string? _fallbackPath;

    /// <summary>Initializes a store with an optional configuration file override.</summary>
    public BackupConfigurationStore(string? filePath = null)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            _filePath = GetDefaultFilePath();
            _fallbackPath = GetFallbackPath();
        }
        else
        {
            _filePath = filePath;
        }
    }

    /// <summary>Returns the machine-level backup configuration file path.</summary>
    public static string GetDefaultFilePath()
    {
        return Path.Combine(ProgramDataAclManager.ConfigDirectory, "backup_settings.json");
    }

    /// <summary>Loads stored backup preferences or returns the defaults.</summary>
    public BackupConfiguration Load()
    {
        lock (FileLock)
        {
            var path = File.Exists(_filePath) ? _filePath : _fallbackPath;
            if (!File.Exists(path))
            {
                return new BackupConfiguration();
            }

            try
            {
                var json = File.ReadAllText(path!);
                return JsonSerializer.Deserialize<BackupConfiguration>(json, JsonOptions) ?? new BackupConfiguration();
            }
            catch
            {
                return new BackupConfiguration();
            }
        }
    }

    /// <summary>Saves backup preferences to the configured storage path.</summary>
    public void Save(BackupConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        lock (FileLock)
        {
            if (configuration.ScheduledBackupIntervalHours < 1)
            {
                configuration.ScheduledBackupIntervalHours = 1;
            }

            if (configuration.RetentionCount < 0)
            {
                configuration.RetentionCount = 0;
            }

            var json = JsonSerializer.Serialize(configuration, JsonOptions);
            try
            {
                AtomicFileWriter.WriteStringAtomic(_filePath, json);
            }
            catch (Exception ex) when (_fallbackPath is not null && ex is (UnauthorizedAccessException or IOException))
            {
                AtomicFileWriter.WriteStringAtomic(_fallbackPath, json);
            }
        }
    }

    private static string GetFallbackPath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "Clovent", "Clovent.BusinessOperatingSystem", "backup_settings.json");
    }
}
