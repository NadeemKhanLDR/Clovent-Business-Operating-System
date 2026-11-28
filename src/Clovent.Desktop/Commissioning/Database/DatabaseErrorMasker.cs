using Clovent.Platform.Logging;

namespace Clovent.Desktop.Commissioning.Database;

/// <summary>
/// Utility for sanitizing database error messages and connection strings.
/// Ensures plain text passwords, credentials, and sensitive connection details are never leaked.
/// </summary>
public static class DatabaseErrorMasker
{
    /// <summary>
    /// Masks sensitive parts of an error message, removing any occurrences of the provided password
    /// or connection string parameters.
    /// </summary>
    /// <param name="rawMessage">The original exception or log message.</param>
    /// <param name="sensitiveInput">An optional password or raw connection string to strip from the message.</param>
    /// <returns>A sanitized string safe for user display or persistent logging.</returns>
    public static string Mask(string? rawMessage, string? sensitiveInput = null) =>
        SensitiveDataRedactor.Redact(rawMessage, sensitiveInput);
}
