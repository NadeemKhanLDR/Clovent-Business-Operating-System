using System.Text.Json;
using Clovent.Desktop.Commissioning.Security;
using Clovent.Platform.Configuration;

namespace Clovent.Desktop.Commissioning.Database;

/// <summary>
/// Represents a recorded backup, verification, or restore operation.
/// </summary>
public sealed record BackupHistoryEntry(
    Guid Id,
    DateTimeOffset TimestampUtc,
    string Operation,
    string DatabaseName,
    string BackupPath,
    long? SizeBytes,
    bool Verified,
    bool Success,
    string Message,
    string PerformedBy);

/// <summary>
/// Persists recent database backup, verification, and restore history entries atomically
/// without storing credentials or connection strings.
/// </summary>
public sealed class BackupHistoryStore
{
    private const int MaxEntries = 200;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly Lock FileLock = new();

    private readonly string _filePath;
    private readonly string? _fallbackPath;

    /// <summary>Initializes a store with an optional backup history file override.</summary>
    public BackupHistoryStore(string? filePath = null)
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

    /// <summary>Returns the machine-level backup history file path.</summary>
    public static string GetDefaultFilePath()
    {
        return Path.Combine(ProgramDataAclManager.ConfigDirectory, "backup_history.json");
    }

    /// <summary>Loads the recorded backup history.</summary>
    public IReadOnlyList<BackupHistoryEntry> LoadAll()
    {
        lock (FileLock)
        {
            var path = ResolveReadablePath();
            if (path is null)
            {
                return [];
            }

            try
            {
                var json = File.ReadAllText(path);
                var entries = JsonSerializer.Deserialize<List<BackupHistoryEntry>>(json, JsonOptions);
                return entries?
                    .OrderByDescending(e => e.TimestampUtc)
                    .ToList() ?? [];
            }
            catch
            {
                return [];
            }
        }
    }

    /// <summary>Returns the latest successful backup, if one exists.</summary>
    public BackupHistoryEntry? GetLastSuccessfulBackup()
    {
        return LoadAll().FirstOrDefault(e =>
            string.Equals(e.Operation, "Backup", StringComparison.OrdinalIgnoreCase) &&
            e.Success);
    }

    /// <summary>Adds an entry to the persisted backup history.</summary>
    public void Record(BackupHistoryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        lock (FileLock)
        {
            var entries = LoadAll().ToList();
            entries.Insert(0, entry);
            if (entries.Count > MaxEntries)
            {
                entries = entries.Take(MaxEntries).ToList();
            }

            var json = JsonSerializer.Serialize(entries, JsonOptions);
            WriteHistory(json);
        }
    }

    private string? ResolveReadablePath()
    {
        if (File.Exists(_filePath))
        {
            return _filePath;
        }

        return File.Exists(_fallbackPath) ? _fallbackPath : null;
    }

    private static string GetFallbackPath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "Clovent", "Clovent.BusinessOperatingSystem", "backup_history.json");
    }

    private void WriteHistory(string json)
    {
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
