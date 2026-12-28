using System.Text.Json;
using Clovent.Platform.Configuration;

namespace Clovent.Desktop.Printing;

/// <summary>
/// Durable, crash-resilient JSON-file audit trail for explicit failed-receipt recovery attempts.
/// Each attempt (success, duplicate rejection, or failure) is persisted atomically as an individual
/// document under %ProgramData%\Clovent\BusinessOperatingSystem\PrintJobs\recovery\ so the trail
/// survives process restarts and never rewrites prior history.
/// </summary>
public sealed class ReceiptRecoveryAuditStore
{
    private const string FilePrefix = "recovery_audit_";
    private const string FileExtension = ".json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly string _directory;
    private readonly object _lock = new();

    /// <summary>Resolved directory holding receipt recovery audit documents.</summary>
    public string DirectoryPath => _directory;

    /// <summary>Initializes the durable audit store, optionally using a test-isolated directory.</summary>
    public ReceiptRecoveryAuditStore(string? customDirectoryPath = null)
    {
        _directory = string.IsNullOrWhiteSpace(customDirectoryPath)
            ? ResolveDefaultDirectory()
            : customDirectoryPath;
    }

    private static string ResolveDefaultDirectory()
    {
        var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        if (!string.IsNullOrWhiteSpace(programData))
        {
            return Path.Combine(programData, "Clovent", "BusinessOperatingSystem", "PrintJobs", "recovery");
        }

        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localData, "Clovent", "Clovent.BusinessOperatingSystem", "PrintJobs", "recovery");
    }

    /// <summary>Atomically appends a recovery audit entry as a new immutable document.</summary>
    public void Add(ReceiptRecoveryAuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        lock (_lock)
        {
            if (!Directory.Exists(_directory))
            {
                Directory.CreateDirectory(_directory);
            }

            var fileName = $"{FilePrefix}{DateTimeOffset.UtcNow:yyyyMMddHHmmssfffffff}_{Guid.NewGuid():N}{FileExtension}";
            var path = Path.Combine(_directory, fileName);
            AtomicFileWriter.WriteJsonAtomic(path, entry);
        }
    }

    /// <summary>Reads all durable audit entries ordered newest first.</summary>
    public IReadOnlyList<ReceiptRecoveryAuditEntry> GetAll()
    {
        lock (_lock)
        {
            if (!Directory.Exists(_directory))
            {
                return [];
            }

            var entries = new List<ReceiptRecoveryAuditEntry>();
            foreach (var file in System.IO.Directory.GetFiles(_directory, $"{FilePrefix}*{FileExtension}"))
            {
                try
                {
                    var json = File.ReadAllText(file);
                    var entry = JsonSerializer.Deserialize<ReceiptRecoveryAuditEntry>(json, JsonOptions);
                    if (entry != null)
                    {
                        entries.Add(entry);
                    }
                }
                catch
                {
                    // Corrupt audit documents are skipped so one damaged entry cannot hide history.
                }
            }

            return entries
                .OrderByDescending(e => e.AttemptedAtUtc)
                .ToList();
        }
    }

    /// <summary>Returns durable audit entries for a specific outbox job id, newest first.</summary>
    public IReadOnlyList<ReceiptRecoveryAuditEntry> GetForJob(Guid jobId) =>
        GetAll().Where(e => e.JobId == jobId).OrderByDescending(e => e.AttemptedAtUtc).ToList();
}
