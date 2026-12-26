using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Clovent.Platform.Configuration;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Linq;

namespace Clovent.Desktop.Configuration;

/// <summary>
/// Handles DPAPI encryption of database credentials and management of local database configuration.
/// Implements Requirement 11 by supporting both CurrentUser and LocalMachine DPAPI scopes with automatic fallback.
/// Ensures plain text passwords are never stored in files or logs.
/// </summary>
public static class DatabaseSecretStore
{
    private static readonly byte[] Entropy = "Clovent-BOS-DbEntropy-v1"u8.ToArray();
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static readonly object SyncLock = new();
    private static string? _customUserConfigPath;
    private static string? _customMachineConfigPath;

    /// <summary>
    /// Overrides the configuration file paths for isolated automated test execution.
    /// </summary>
    public static void SetTestingOverrides(string? customUserConfigPath = null, string? customMachineConfigPath = null)
    {
        lock (SyncLock)
        {
            _customUserConfigPath = customUserConfigPath;
            _customMachineConfigPath = customMachineConfigPath;
        }
    }

    /// <summary>
    /// Resets any custom configuration file path overrides back to production defaults.
    /// </summary>
    public static void ResetTestingOverrides()
    {
        lock (SyncLock)
        {
            _customUserConfigPath = null;
            _customMachineConfigPath = null;
        }
    }

    /// <summary>
    /// Gets the path to the machine-level database configuration file in %ProgramData%.
    /// </summary>
    public static string GetMachineConfigFilePath() => GetMachineConfigFilePathCore(createDirectory: true);

    private static string GetMachineConfigFilePathCore(bool createDirectory)
    {
        lock (SyncLock)
        {
            if (!string.IsNullOrEmpty(_customMachineConfigPath))
            {
                if (createDirectory)
                {
                    var customDir = Path.GetDirectoryName(_customMachineConfigPath);
                    if (!string.IsNullOrEmpty(customDir) && !Directory.Exists(customDir))
                    {
                        Directory.CreateDirectory(customDir);
                    }
                }
                return _customMachineConfigPath;
            }
        }

        var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        var dir = Path.Combine(programData, "Clovent", "BusinessOperatingSystem");
        if (createDirectory && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
        return Path.Combine(dir, "database.config.json");
    }

    /// <summary>
    /// Gets the path to the local user database configuration file in %LocalAppData%.
    /// </summary>
    public static string GetUserConfigFilePath() => GetUserConfigFilePathCore(createDirectory: true);

    private static string GetUserConfigFilePathCore(bool createDirectory)
    {
        lock (SyncLock)
        {
            if (!string.IsNullOrEmpty(_customUserConfigPath))
            {
                if (createDirectory)
                {
                    var customDir = Path.GetDirectoryName(_customUserConfigPath);
                    if (!string.IsNullOrEmpty(customDir) && !Directory.Exists(customDir))
                    {
                        Directory.CreateDirectory(customDir);
                    }
                }
                return _customUserConfigPath;
            }
        }

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dir = Path.Combine(localAppData, "Clovent", "Clovent.BusinessOperatingSystem");
        if (createDirectory && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
        return Path.Combine(dir, "database.config.json");
    }

    /// <summary>
    /// Gets the commissioned path when present, otherwise the user fallback path.
    /// </summary>
    public static string GetConfigFilePath()
    {
        var machinePath = GetMachineConfigFilePathCore(createDirectory: false);
        return File.Exists(machinePath) ? machinePath : GetUserConfigFilePathCore(createDirectory: false);
    }

    /// <summary>
    /// Encrypts plaintext using Windows DPAPI with the specified scope (default: CurrentUser).
    /// </summary>
    public static string Protect(string plainText, DataProtectionScope scope = DataProtectionScope.CurrentUser)
    {
        if (string.IsNullOrEmpty(plainText))
        {
            return string.Empty;
        }

        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = ProtectedData.Protect(plainBytes, Entropy, scope);
        return Convert.ToBase64String(cipherBytes);
    }

    /// <summary>
    /// Decrypts DPAPI-encrypted ciphertext with automatic fallback between CurrentUser and LocalMachine scopes.
    /// </summary>
    public static string Unprotect(string? cipherTextBase64)
    {
        if (string.IsNullOrWhiteSpace(cipherTextBase64))
        {
            return string.Empty;
        }

        try
        {
            var cipherBytes = Convert.FromBase64String(cipherTextBase64);

            // Attempt CurrentUser scope first
            try
            {
                var plainBytes = ProtectedData.Unprotect(cipherBytes, Entropy, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(plainBytes);
            }
            catch (CryptographicException)
            {
                // Fall back to LocalMachine scope
                var plainBytes = ProtectedData.Unprotect(cipherBytes, Entropy, DataProtectionScope.LocalMachine);
                return Encoding.UTF8.GetString(plainBytes);
            }
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>
    /// Loads the commissioned database settings or, when absent, the user fallback.
    /// </summary>
    public static DatabaseConnectionSettings? Load()
    {
        var machinePath = GetMachineConfigFilePathCore(createDirectory: false);
        if (File.Exists(machinePath))
        {
            try
            {
                return JsonSerializer.Deserialize<DatabaseConnectionSettings>(File.ReadAllText(machinePath))
                    ?? throw new InvalidDataException("The machine database configuration is empty.");
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException("The machine database configuration contains invalid JSON.", ex);
            }
        }

        var userPath = GetUserConfigFilePathCore(createDirectory: false);
        if (!File.Exists(userPath))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<DatabaseConnectionSettings>(File.ReadAllText(userPath));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Atomically saves database settings using the commissioned path if one exists,
    /// or the explicitly selected scope. Passwords are protected with the corresponding DPAPI scope.
    /// </summary>
    public static void Save(DatabaseConnectionSettings settings, bool? machineLevel = null)
    {
        var useMachine = machineLevel ?? File.Exists(GetMachineConfigFilePathCore(createDirectory: false));
        var toSave = settings.Clone();
        var scope = useMachine ? DataProtectionScope.LocalMachine : DataProtectionScope.CurrentUser;

        if (!string.IsNullOrEmpty(toSave.PlainTextPassword))
        {
            toSave.EncryptedPassword = Protect(toSave.PlainTextPassword, scope);
        }

        toSave.PlainTextPassword = null;
        var path = useMachine ? GetMachineConfigFilePath() : GetUserConfigFilePath();
        AtomicFileWriter.WriteJsonAtomic(path, toSave, JsonOptions);
    }

    /// <summary>
    /// Resolves the effective SQL Server connection string.
    /// Prioritizes saved local connection configuration over appsettings.json.
    /// </summary>
    public static string ResolveConnectionString(IConfiguration? configuration = null)
    {
        var localSettings = Load();
        if (localSettings != null)
        {
            return localSettings.BuildConnectionString();
        }

        var defaultFromConfig = configuration?.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(defaultFromConfig))
        {
            return defaultFromConfig;
        }

        return "Server=.;Database=Clovent_BusinessOperatingSystem;Trusted_Connection=True;TrustServerCertificate=True;";
    }

    /// <summary>
    /// Tests connectivity to the SQL Server database.
    /// </summary>
    public static bool TestConnection(string connectionString, out string? errorMessage)
    {
        try
        {
            using var connection = new SqlConnection(connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1;";
            command.ExecuteScalar();
            errorMessage = null;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// Attempts to enumerate online user databases from the specified SQL Server instance.
    /// Gracefully returns an empty list if the server cannot be reached or permissions are insufficient.
    /// </summary>
    public static IReadOnlyList<string> EnumerateDatabases(DatabaseConnectionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var masterSettings = settings.Clone();
            masterSettings.Database = "master";
            masterSettings.ConnectionTimeout = 3;

            var builder = new SqlConnectionStringBuilder(masterSettings.BuildConnectionString())
            {
                ConnectTimeout = 3
            };

            using var connection = new SqlConnection(builder.ConnectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandTimeout = 3;
            command.CommandText = "SELECT name FROM sys.databases WHERE state_desc = 'ONLINE' AND name NOT IN ('master', 'tempdb', 'model', 'msdb') ORDER BY name;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (!reader.IsDBNull(0))
                {
                    var name = reader.GetString(0);
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        result.Add(name);
                    }
                }
            }
        }
        catch
        {
            // Fallback: server may be unreachable, offline, or user lacks VIEW ANY DATABASE permissions on master
        }

        return result.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
