#if DEBUG && CBOS_QA_DEBUG
using Clovent.Desktop.Sessions;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using System.Text.RegularExpressions;

namespace Clovent.Desktop.Login;

internal sealed class QaLoginOptions
{
    public bool Enabled { get; set; }
    public string Username { get; set; } = "";
    public string AuthenticationMode { get; set; } = "";
    public string CredentialKey { get; set; } = "";
    public string StartupForm { get; set; } = "";

    internal bool UsePin => string.Equals(AuthenticationMode, "PIN", StringComparison.OrdinalIgnoreCase);
    internal string? Module => StartupForm?.ToUpperInvariant() switch
    {
        "POS" => "pos", "MAIN" or "BO" => "backoffice", _ => null
    };

    internal bool Valid => !string.IsNullOrWhiteSpace(Username) && Username == Username.Trim() &&
        Module != null && (UsePin || string.Equals(AuthenticationMode, "Password", StringComparison.OrdinalIgnoreCase)) &&
        Regex.IsMatch(CredentialKey ?? "", @"\ACBOS-QA-[A-Za-z0-9._-]{1,96}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}

// Startup runs once per process. Explicit shortcuts still require a fresh authentication.
internal sealed class QaAutoLogin(IConfiguration config, string environment, string connection,
    bool licensed, Func<string, Task<Guid?>> verifyDatabase, Func<QaLoginOptions, Guid, string?> readSecret)
{
    private int attempted;
    internal const string Indicator = "QA AUTO LOGIN ACTIVE";
    private const string Invalid = "QA settings are invalid. Check the username, mode, key and startup form.";
    private const string Failed = "QA sign-in failed. Check the saved credentials or sign in manually.";

    internal static bool OnTestMachine(string machine) =>
        string.Equals(machine, "DESKTOP-BPP5KM1", StringComparison.OrdinalIgnoreCase);

    internal bool Available => licensed && OnTestMachine(Environment.MachineName)
        && string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase)
        && string.Equals(config["Platform:EnvironmentName"], "Development", StringComparison.OrdinalIgnoreCase);

    internal static bool IsShortcut(string input) => input.ToUpperInvariant() is "MAIN" or "BO" or "POS";

    internal async Task<bool> ApprovedForDraftsAsync()
    {
        if (!Available || !Local(connection)) return false;
        var settings = config.GetSection("QaAutoLogin").Get<QaLoginOptions>();
        return settings is { Valid: true } && await verifyDatabase(connection) is Guid id &&
               id != Guid.Empty && !string.IsNullOrWhiteSpace(readSecret(settings, id));
    }

    internal static bool Local(string connection)
    {
        var c = new SqlConnectionStringBuilder(connection);
        return (c.DataSource == "." || c.DataSource.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                c.DataSource.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase)) &&
            c.InitialCatalog.Equals("Clovent_BusinessOperatingSystem", StringComparison.OrdinalIgnoreCase) &&
            c.FailoverPartner.Length == 0 && c.AttachDBFilename.Length == 0 && !c.UserInstance;
    }

    internal static async Task<Guid?> VerifyDatabaseAsync(string connection)
    {
        await using var db = new SqlConnection(connection);
        await db.OpenAsync();
        await using var command = db.CreateCommand();
        command.CommandText = """
            SELECT database_guid FROM sys.database_recovery_status
            WHERE database_id = DB_ID() AND DB_NAME() = @catalog
              AND CONVERT(nvarchar(128),SERVERPROPERTY('MachineName')) = @machine
              AND SERVERPROPERTY('InstanceName') IS NULL
              AND COALESCE(CONNECTIONPROPERTY('physical_net_transport'), CONNECTIONPROPERTY('net_transport')) = 'Shared memory'
            """;
        command.Parameters.AddWithValue("@machine", Environment.MachineName);
        command.Parameters.AddWithValue("@catalog", "Clovent_BusinessOperatingSystem");
        return await command.ExecuteScalarAsync() as Guid?;
    }

    internal async Task<(string? Module, string? Error)> TryAsync(ILoginService login, ICurrentSession session,
        Func<string, Task<bool>> authorize, Func<bool> canContinue, string? shortcut = null)
    {
        if (session.IsAuthenticated || (shortcut == null && Interlocked.Exchange(ref attempted, 1) != 0)) return default;
        QaLoginOptions? settings;
        try
        {
            settings = config.GetSection("QaAutoLogin").Get<QaLoginOptions>();
            if (shortcut == null && settings?.Enabled != true) return default;
            if (settings == null) return (null, Invalid);
            if (shortcut != null) settings.StartupForm = shortcut;
            if (!settings.Valid) return (null, Invalid);
        }
        catch (Exception) { return (null, Invalid); }

        var accepted = false;
        var started = false;
        try
        {
            if (!Available || !Local(connection) || await verifyDatabase(connection) is not Guid database || database == Guid.Empty)
                return (null, "QA login requires licensed Development and an approved local test database.");
            if (!canContinue() || session.IsAuthenticated) return default;
            var secret = readSecret(settings, database);
            if (string.IsNullOrWhiteSpace(secret))
                return (null, "No matching QA credential or database approval. Run the QA setup utility.");
            var request = new LoginRequest(settings.Username, settings.UsePin ? null : secret,
                settings.UsePin ? secret : null, false);
            started = true;
            var result = await login.LoginAsync(request);
            if (!result.Succeeded || !session.IsAuthenticated || session.SessionId == null || !canContinue())
                return (null, Failed);
            if (!await authorize(settings.Module!) || !canContinue())
                return (null, "QA access to the selected module was denied. Sign in manually.");
            accepted = true;
            return (settings.Module, null);
        }
        catch (Exception) { return (null, Failed); }
        finally
        {
            if (started && !accepted && session.IsAuthenticated)
            {
                try { await login.SignOutAsync(); }
                finally { if (session.IsAuthenticated) session.SignOut(); }
            }
        }
    }
}
#endif
