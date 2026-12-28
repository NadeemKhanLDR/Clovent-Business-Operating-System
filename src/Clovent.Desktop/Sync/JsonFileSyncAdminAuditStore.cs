using System.Text.Json;

namespace Clovent.Desktop.Sync;

/// <summary>
/// Durable JSON-file audit ledger for authorized synchronization administration
/// actions (manual retries and archival decisions). Deliberately does not mutate
/// outbox rows: archival records the administrative decision while the original
/// outbox row remains preserved in its undelivered status.
/// </summary>
public sealed class JsonFileSyncAdminAuditStore : ISyncAdminAuditStore
{
    private const int MaxEntries = 1000;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly Lock FileLock = new();

    private readonly string _filePath;

    /// <summary>Initializes the store, optionally overriding the audit file path (used by tests).</summary>
    public JsonFileSyncAdminAuditStore(string? filePath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(filePath) ? GetDefaultFilePath() : filePath;
    }

    /// <summary>Returns the per-workstation default audit ledger path.</summary>
    public static string GetDefaultFilePath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Clovent",
            "SyncAdmin",
            "audit.json");

    /// <inheritdoc/>
    public Task<IReadOnlyList<SyncAdminAuditEntry>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(LoadAll());
    }

    /// <inheritdoc/>
    public Task AppendAsync(SyncAdminAuditEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        cancellationToken.ThrowIfCancellationRequested();

        lock (FileLock)
        {
            var entries = LoadAllUnsafe().ToList();
            entries.Add(entry);
            if (entries.Count > MaxEntries)
            {
                entries = entries
                    .OrderByDescending(e => e.TimestampUtc)
                    .Take(MaxEntries)
                    .OrderBy(e => e.TimestampUtc)
                    .ToList();
            }

            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var tempPath = _filePath + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(entries, JsonOptions));
            File.Move(tempPath, _filePath, overwrite: true);
        }

        return Task.CompletedTask;
    }

    private IReadOnlyList<SyncAdminAuditEntry> LoadAll()
    {
        lock (FileLock)
        {
            return LoadAllUnsafe();
        }
    }

    private IReadOnlyList<SyncAdminAuditEntry> LoadAllUnsafe()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return [];
            }

            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<List<SyncAdminAuditEntry>>(json, JsonOptions) ?? [];
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
