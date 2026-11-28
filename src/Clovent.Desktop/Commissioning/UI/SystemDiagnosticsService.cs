using System.IO.Compression;
using System.Reflection;
using System.Text;
using Clovent.Desktop.Commissioning.Database;
using Clovent.Desktop.Commissioning.Security;
using Clovent.Desktop.Commissioning.Services;
using Clovent.Desktop.Configuration;
using Clovent.Desktop.Licensing;
using Clovent.Platform.CircuitBreakers;
using Clovent.Platform.Logging;
using Clovent.Platform.Printing;
using Microsoft.Data.SqlClient;

namespace Clovent.Desktop.Commissioning.UI;

/// <summary>
/// Collects non-sensitive operational, database, backup, disk-space, and log-health diagnostics
/// suitable for support engineers. Guarantees no passwords or connection strings are exposed.
/// </summary>
public sealed class SystemDiagnosticsService
{
    private const double LowDiskWarningPercent = 10.0;
    private const long LowDiskWarningBytes = 5L * 1024 * 1024 * 1024; // 5 GB
    private const long LargeLogWarningBytes = 500L * 1024 * 1024;   // 500 MB

    private readonly BackupHistoryStore _backupHistoryStore;
    private readonly BackupConfigurationStore _backupConfigStore;
    private readonly string _userLogsDirectory;
    private readonly ICircuitBreakerRegistry? _circuitBreakerRegistry;
    private readonly IPrintJobQuarantineStore? _printQuarantineStore;

    public SystemDiagnosticsService(
        BackupHistoryStore? backupHistoryStore = null,
        BackupConfigurationStore? backupConfigStore = null,
        string? userLogsDirectory = null,
        ICircuitBreakerRegistry? circuitBreakerRegistry = null,
        IPrintJobQuarantineStore? printQuarantineStore = null)
    {
        _backupHistoryStore = backupHistoryStore ?? new BackupHistoryStore();
        _backupConfigStore = backupConfigStore ?? new BackupConfigurationStore();
        _userLogsDirectory = string.IsNullOrWhiteSpace(userLogsDirectory)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Clovent", "Logs")
            : userLogsDirectory;
        _circuitBreakerRegistry = circuitBreakerRegistry;
        _printQuarantineStore = printQuarantineStore;
    }

    public async Task<string> BuildDiagnosticsReportAsync(int deviceDpi = 96, CancellationToken ct = default)
    {
        var sb = new StringBuilder();
        var nowUtc = DateTimeOffset.UtcNow;

        var entryAssembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
        var appVersion = entryAssembly.GetName().Version?.ToString(3) ?? "1.3.0";
        var infoVersion = entryAssembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? appVersion;

        var dbSettings = DatabaseSecretStore.Load();
        var serverName = dbSettings?.Server ?? "Not Configured";
        var dbName = dbSettings?.Database ?? DatabaseConnectionSettings.DefaultDatabaseName;
        var isWindowsAuth = dbSettings?.UseWindowsAuthentication ?? true;
        var authMode = isWindowsAuth
            ? "Windows Authentication (Integrated Security)"
            : "SQL Server Authentication (Credentials encrypted via DPAPI)";

        string connectionStatus;
        string schemaStatus = "Not Checked (No Database Configuration)";
        string sqlVersion = "Unknown";
        string outboxSummary = "Unavailable (Database not connected)";

        if (dbSettings != null)
        {
            var testConnStr = dbSettings.BuildConnectionString();
            bool connected = DatabaseSecretStore.TestConnection(testConnStr, out var connError);
            connectionStatus = connected
                ? "Connected (Verified)"
                : $"Connection Failed: {DatabaseErrorMasker.Mask(connError, testConnStr)}";

            if (connected)
            {
                var validator = new DatabaseSchemaCompatibilityValidator();
                var schemaResult = await validator.ValidateCompatibilityAsync(testConnStr, ct).ConfigureAwait(false);
                schemaStatus = $"{schemaResult.Status} - {DatabaseErrorMasker.Mask(schemaResult.Message, testConnStr)}";
                sqlVersion = await QuerySqlVersionAsync(testConnStr, ct).ConfigureAwait(false);
                outboxSummary = await QueryOutboxSummaryAsync(testConnStr, ct).ConfigureAwait(false);
            }
            else
            {
                schemaStatus = "Unavailable (Connection Failed)";
            }
        }
        else
        {
            connectionStatus = "No Saved Configuration";
        }

        var licenseResult = LicenseService.CurrentResult;
        var lic = licenseResult.License;
        var hardwareId = MachineFingerprint.GetCurrentMachineId();

        var marker = CommissioningStateService.LoadMarker();
        var orgName = marker?.OrganizationName ?? "Default Organization";
        var compName = marker?.CompanyName ?? "Default Company";
        var branchName = marker?.BranchName ?? "Main Branch";
        var terminalName = marker?.TerminalName ?? Environment.MachineName;

        var dpiScalePercent = (int)Math.Round(deviceDpi / 96.0 * 100);
        var allHistory = _backupHistoryStore.LoadAll();
        var lastBackup = _backupHistoryStore.GetLastSuccessfulBackup();
        var latestBackupAttempt = allHistory.FirstOrDefault(e => string.Equals(e.Operation, "Backup", StringComparison.OrdinalIgnoreCase));
        var backupConfig = _backupConfigStore.Load();

        sb.AppendLine("================================================================================");
        sb.AppendLine("CLOVENT BUSINESS OPERATING SYSTEM - SYSTEM SUPPORT DIAGNOSTICS");
        sb.AppendLine($"Timestamp: {nowUtc:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine("================================================================================");
        sb.AppendLine("Application:");
        sb.AppendLine("  Product Name:         Clovent Business Operating System");
        sb.AppendLine($"  Version:              {appVersion} ({infoVersion})");
        sb.AppendLine($"  Target Platform:      win-x64 (.NET {Environment.Version})");
        sb.AppendLine($"  High-DPI Mode:        PerMonitorV2 (Current: {dpiScalePercent}% / {deviceDpi} DPI)");
#if DEBUG
        sb.AppendLine("  Build Configuration:  Debug");
#else
        sb.AppendLine("  Build Configuration:  Release");
#endif

        sb.AppendLine();
        sb.AppendLine("Operating System:");
        sb.AppendLine($"  OS Version:           {Environment.OSVersion.VersionString}");
        sb.AppendLine($"  Host Name:            {Environment.MachineName}");
        sb.AppendLine($"  Current User:         {Environment.UserName}");
        sb.AppendLine($"  Administrator Rights: {(WindowsCommissioningSecurity.IsRunningAsAdministrator() ? "Yes (Elevated)" : "Standard User")}");

        sb.AppendLine();
        sb.AppendLine("Database & Schema:");
        sb.AppendLine($"  Server:               {serverName}");
        sb.AppendLine($"  Database Name:        {dbName}");
        sb.AppendLine($"  Auth Mode:            {authMode}");
        sb.AppendLine($"  Connection Status:    {connectionStatus}");
        sb.AppendLine($"  SQL Server Version:   {sqlVersion}");
        sb.AppendLine($"  Schema Status:        {schemaStatus}");

        sb.AppendLine();
        sb.AppendLine("Backup & Recovery:");
        if (lastBackup != null)
        {
            var sizeMb = lastBackup.SizeBytes.HasValue ? $"{lastBackup.SizeBytes.Value / (1024.0 * 1024.0):F2} MB" : "Unknown";
            sb.AppendLine($"  Last Successful:      {lastBackup.TimestampUtc:yyyy-MM-dd HH:mm:ss} UTC (Verified: {lastBackup.Verified})");
            sb.AppendLine($"  Last Backup File:     {lastBackup.BackupPath} ({sizeMb})");
        }
        else
        {
            sb.AppendLine("  Last Successful:      WARNING - No verified backup recorded");
        }
        if (latestBackupAttempt != null && !latestBackupAttempt.Success)
        {
            sb.AppendLine($"  Latest Attempt:       FAILED ({latestBackupAttempt.TimestampUtc:yyyy-MM-dd HH:mm:ss} UTC) - {DatabaseErrorMasker.Mask(latestBackupAttempt.Message)}");
        }
        sb.AppendLine($"  Backup Directory:     {(string.IsNullOrWhiteSpace(backupConfig.BackupDirectory) ? "SQL Server Default / %ProgramData%\\Clovent\\Backups" : backupConfig.BackupDirectory)}");
        sb.AppendLine($"  Scheduled Backups:    {(backupConfig.ScheduledBackupEnabled ? $"Enabled (Every {backupConfig.ScheduledBackupIntervalHours}h)" : "Disabled")}");

        sb.AppendLine();
        sb.AppendLine("Synchronization & Outbox:");
        sb.AppendLine($"  Outbox Queue:         {outboxSummary}");

        if (_circuitBreakerRegistry != null || _printQuarantineStore != null)
        {
            sb.AppendLine();
            sb.AppendLine("Circuit Breakers & Peripherals:");
            if (_circuitBreakerRegistry != null)
            {
                var breakers = _circuitBreakerRegistry.GetAll();
                if (breakers.Count == 0)
                {
                    sb.AppendLine("  Circuit Breakers:     None registered yet");
                }
                else
                {
                    foreach (var breaker in breakers)
                    {
                        sb.AppendLine($"  Breaker [{breaker.Name}]: {breaker.State} (FailureCount={breaker.FailureCount})");
                    }
                }
            }

            if (_printQuarantineStore != null)
            {
                var quarantinedCount = await _printQuarantineStore.GetQuarantinedJobCountAsync(ct).ConfigureAwait(false);
                sb.AppendLine($"  Quarantined Prints:   {quarantinedCount} job(s)");
            }
        }

        sb.AppendLine();
        sb.AppendLine("Store & Workstation:");
        sb.AppendLine($"  Organization:         {orgName}");
        sb.AppendLine($"  Company:              {compName}");
        sb.AppendLine($"  Branch:               {branchName}");
        sb.AppendLine($"  Terminal:             {terminalName}");

        sb.AppendLine();
        sb.AppendLine("Licensing:");
        sb.AppendLine($"  Status:               {licenseResult.Status}");
        sb.AppendLine($"  License ID:           {(lic != null ? lic.LicenseId.ToString() : "N/A")}");
        sb.AppendLine($"  Licensee:             {(lic != null ? lic.CustomerName : "Unregistered")}");
        sb.AppendLine($"  License Type:         {(lic != null ? lic.LicenseType : "Evaluation / Trial")}");
        sb.AppendLine($"  Expires:              {(lic != null ? lic.ExpiryDate.ToString("yyyy-MM-dd") : "N/A")}");
        sb.AppendLine($"  Hardware ID:          {hardwareId}");
        sb.AppendLine($"  Allowed Terminals:    {(lic != null ? lic.MaxTerminals.ToString() : "N/A")}");

        sb.AppendLine();
        sb.AppendLine("Disk Space Health:");
        AppendDiskHealth(sb, "ProgramData Drive", ProgramDataAclManager.BaseDirectory);
        AppendDiskHealth(sb, "User Logs Drive", _userLogsDirectory);
        if (!string.IsNullOrWhiteSpace(backupConfig.BackupDirectory))
        {
            AppendDiskHealth(sb, "Backup Drive", backupConfig.BackupDirectory);
        }

        sb.AppendLine();
        sb.AppendLine("Log File Health:");
        AppendLogHealth(sb, "Application Logs", _userLogsDirectory);
        AppendLogHealth(sb, "Installer/System Logs", ProgramDataAclManager.LogsDirectory);

        sb.AppendLine();
        sb.AppendLine("Recent Warnings & Errors (Sanitized):");
        AppendRecentErrorsAndWarnings(sb, _userLogsDirectory, maxLines: 15);

        sb.AppendLine();
        sb.AppendLine("Storage & Log Paths:");
        sb.AppendLine($"  ProgramData Directory: {ProgramDataAclManager.BaseDirectory}");
        sb.AppendLine($"  Config Directory:      {ProgramDataAclManager.ConfigDirectory}");
        sb.AppendLine($"  License Directory:     {ProgramDataAclManager.LicenseDirectory}");
        sb.AppendLine($"  System Logs Directory: {ProgramDataAclManager.LogsDirectory}");
        sb.AppendLine($"  App Logs Directory:    {_userLogsDirectory}");
        sb.AppendLine($"  User Config Path:      {DatabaseSecretStore.GetUserConfigFilePath()}");
        sb.AppendLine("================================================================================");

        return sb.ToString();
    }

    internal static void AppendDiskHealth(StringBuilder sb, string label, string path)
    {
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(path));
            if (string.IsNullOrWhiteSpace(root))
            {
                sb.AppendLine($"  {label,-21} Unknown drive");
                return;
            }

            var drive = new DriveInfo(root);
            if (!drive.IsReady)
            {
                sb.AppendLine($"  {label,-21} Drive {root} not ready");
                return;
            }

            double freeGb = drive.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
            double totalGb = drive.TotalSize / (1024.0 * 1024.0 * 1024.0);
            double freePct = drive.TotalSize > 0 ? (drive.AvailableFreeSpace * 100.0 / drive.TotalSize) : 0;

            string status = (drive.AvailableFreeSpace < LowDiskWarningBytes || freePct < LowDiskWarningPercent)
                ? "WARNING - Low Disk Space"
                : "Healthy";

            sb.AppendLine($"  {label,-21} {root} {freeGb:F2} GB free / {totalGb:F2} GB total ({freePct:F1}% free) [{status}]");
        }
        catch (Exception ex)
        {
            sb.AppendLine($"  {label,-21} Unavailable ({ex.Message})");
        }
    }

    internal static void AppendLogHealth(StringBuilder sb, string label, string logDirectory)
    {
        try
        {
            if (!Directory.Exists(logDirectory))
            {
                sb.AppendLine($"  {label,-21} Directory not created yet");
                return;
            }

            var files = new DirectoryInfo(logDirectory).GetFiles("*.log", SearchOption.TopDirectoryOnly);
            long totalBytes = files.Sum(f => f.Length);
            double totalMb = totalBytes / (1024.0 * 1024.0);
            var latest = files.OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault();
            string latestText = latest != null ? $"{latest.Name} ({latest.LastWriteTimeUtc:yyyy-MM-dd HH:mm} UTC)" : "None";
            string status = totalBytes > LargeLogWarningBytes ? "WARNING - High Log Volume" : "Healthy";

            sb.AppendLine($"  {label,-21} {files.Length} file(s), {totalMb:F2} MB total, Latest: {latestText} [{status}]");
        }
        catch (Exception ex)
        {
            sb.AppendLine($"  {label,-21} Unavailable ({ex.Message})");
        }
    }

    private static async Task<string> QuerySqlVersionAsync(string connectionString, CancellationToken ct)
    {
        try
        {
            await using var conn = new SqlConnection(connectionString);
            await conn.OpenAsync(ct).ConfigureAwait(false);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT TOP 1 CONCAT(SERVERPROPERTY('ProductVersion'), ' (', SERVERPROPERTY('Edition'), ')');";
            cmd.CommandTimeout = 10;
            var res = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false) as string;
            return string.IsNullOrWhiteSpace(res) ? "Unknown" : res.Trim();
        }
        catch
        {
            return "Unknown";
        }
    }

    private static async Task<string> QueryOutboxSummaryAsync(string connectionString, CancellationToken ct)
    {
        try
        {
            await using var conn = new SqlConnection(connectionString);
            await conn.OpenAsync(ct).ConfigureAwait(false);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                IF OBJECT_ID(N'[Restaurant].[OutboxMessages]', N'U') IS NULL
                    SELECT -1, 0, 0, 0;
                ELSE
                    SELECT
                        SUM(CASE WHEN [Status] = 'Pending' THEN 1 ELSE 0 END),
                        SUM(CASE WHEN [Status] = 'Processing' THEN 1 ELSE 0 END),
                        SUM(CASE WHEN [Status] = 'Failed' THEN 1 ELSE 0 END),
                        SUM(CASE WHEN [Status] = 'DeadLetter' THEN 1 ELSE 0 END)
                    FROM [Restaurant].[OutboxMessages];
                """;
            cmd.CommandTimeout = 10;
            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                int pending = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                if (pending < 0) return "Outbox table not initialized";
                int processing = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                int failed = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                int deadLetter = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                return $"Pending: {pending}, Processing: {processing}, Failed: {failed}, DeadLetter: {deadLetter}";
            }
            return "No data";
        }
        catch
        {
            return "Unavailable";
        }
    }

    /// <summary>
    /// Exports a sanitized support bundle (.zip) containing the diagnostics report and
    /// recent redacted application/installer log files, excluding credentials, tokens, and customer data.
    /// </summary>
    public async Task ExportSupportBundleAsync(string zipFilePath, int deviceDpi = 96, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(zipFilePath);

        var report = await BuildDiagnosticsReportAsync(deviceDpi, ct).ConfigureAwait(false);
        var tempZip = zipFilePath + $".{Guid.NewGuid():N}.tmp";

        var dir = Path.GetDirectoryName(zipFilePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        try
        {
            using (var fs = new FileStream(tempZip, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                var reportEntry = archive.CreateEntry("diagnostics-report.txt");
                await using (var writer = new StreamWriter(reportEntry.Open(), Encoding.UTF8))
                {
                    await writer.WriteAsync(SensitiveDataRedactor.Redact(report)).ConfigureAwait(false);
                }

                await AddSanitizedLogsAsync(archive, "app-logs", _userLogsDirectory, maxFiles: 5, ct).ConfigureAwait(false);
                await AddSanitizedLogsAsync(archive, "system-logs", ProgramDataAclManager.LogsDirectory, maxFiles: 3, ct).ConfigureAwait(false);
            }

            File.Move(tempZip, zipFilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempZip))
            {
                try { File.Delete(tempZip); } catch { }
            }
        }
    }

    internal static void AppendRecentErrorsAndWarnings(StringBuilder sb, string logDirectory, int maxLines = 15)
    {
        try
        {
            if (!Directory.Exists(logDirectory))
            {
                sb.AppendLine("  None (log directory not created yet)");
                return;
            }

            var latest = new DirectoryInfo(logDirectory)
                .GetFiles("*.log", SearchOption.TopDirectoryOnly)
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .FirstOrDefault();

            if (latest == null)
            {
                sb.AppendLine("  None (no log files found)");
                return;
            }

            var matches = new List<string>();
            using var stream = new FileStream(latest.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            while (reader.ReadLine() is { } line)
            {
                if (line.Contains("[WRN]", StringComparison.Ordinal) ||
                    line.Contains("[ERR]", StringComparison.Ordinal) ||
                    line.Contains("[CRT]", StringComparison.Ordinal))
                {
                    matches.Add(SensitiveDataRedactor.Redact(line));
                }
            }

            if (matches.Count == 0)
            {
                sb.AppendLine($"  None recorded in {latest.Name}");
                return;
            }

            foreach (var line in matches.TakeLast(maxLines))
            {
                sb.AppendLine($"  {line}");
            }
        }
        catch (Exception ex)
        {
            sb.AppendLine($"  Unavailable ({ex.Message})");
        }
    }

    private static async Task AddSanitizedLogsAsync(
        ZipArchive archive,
        string folderName,
        string sourceDirectory,
        int maxFiles,
        CancellationToken ct)
    {
        if (!Directory.Exists(sourceDirectory))
        {
            return;
        }

        var logFiles = new DirectoryInfo(sourceDirectory)
            .GetFiles("*.log", SearchOption.TopDirectoryOnly)
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Take(maxFiles);

        foreach (var file in logFiles)
        {
            ct.ThrowIfCancellationRequested();
            var entry = archive.CreateEntry($"{folderName}/{file.Name}");
            await using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
            await using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            while (await reader.ReadLineAsync(ct).ConfigureAwait(false) is { } line)
            {
                await writer.WriteLineAsync(SensitiveDataRedactor.Redact(line)).ConfigureAwait(false);
            }
        }
    }
}
