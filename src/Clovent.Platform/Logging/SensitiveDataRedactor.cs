using System.Text.RegularExpressions;

namespace Clovent.Platform.Logging;

/// <summary>
/// Redacts passwords, connection-string secrets, API keys, and bearer tokens
/// from diagnostic messages, stack traces, and log entries.
/// </summary>
public static class SensitiveDataRedactor
{
    private static readonly Regex ConnectionSecretExtractPattern = new(
        @"(?i)\b(password|pwd|user id|uid)\s*=\s*([^;]+)",
        RegexOptions.Compiled);

    private static readonly Regex InlineKeyValueSecretPattern = new(
        @"(?i)\b(password|pwd|accountkey|sharedaccesskey|apikey|api_key|secret|client_?secret|private_?key|access_?key|gateway_?key|merchant_?key|passphrase|pin_?code|cashier_?pin|cvv|card_?number|token|authorization)\s*=\s*(""[^""]*""|'[^']*'|[^;\s\r\n]+)",
        RegexOptions.Compiled);

    private static readonly Regex UrlCredentialsPattern = new(
        @"(?i)(https?://[^:/\s@]+:)([^@/\s]+)(@)",
        RegexOptions.Compiled);

    private static readonly Regex BearerTokenPattern = new(
        @"(?i)\bBearer\s+[A-Za-z0-9\-._~+/]+=*",
        RegexOptions.Compiled);

    /// <summary>
    /// Redacts sensitive credential and token patterns from <paramref name="rawText"/>.
    /// When <paramref name="sensitiveInput"/> is supplied (a raw password or connection string),
    /// any matching secret values are also scrubbed.
    /// </summary>
    public static string Redact(string? rawText, string? sensitiveInput = null)
    {
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return string.Empty;
        }

        var sanitized = rawText;

        if (!string.IsNullOrWhiteSpace(sensitiveInput))
        {
            if (sensitiveInput.Contains('='))
            {
                foreach (Match match in ConnectionSecretExtractPattern.Matches(sensitiveInput))
                {
                    var key = match.Groups[1].Value;
                    var secretValue = match.Groups[2].Value.Trim();
                    if (secretValue.Length == 0)
                    {
                        continue;
                    }

                    // Avoid replacing short user IDs (e.g. "sa") across unrelated prose.
                    var isUserKey = key.Equals("user id", StringComparison.OrdinalIgnoreCase)
                        || key.Equals("uid", StringComparison.OrdinalIgnoreCase);
                    if (isUserKey && secretValue.Length < 6)
                    {
                        continue;
                    }

                    sanitized = sanitized.Replace(secretValue, "******", StringComparison.OrdinalIgnoreCase);
                }
            }
            else
            {
                sanitized = sanitized.Replace(sensitiveInput, "******", StringComparison.OrdinalIgnoreCase);
            }
        }

        sanitized = UrlCredentialsPattern.Replace(sanitized, "$1******$3");
        sanitized = BearerTokenPattern.Replace(sanitized, "Bearer ******");
        sanitized = InlineKeyValueSecretPattern.Replace(sanitized, "$1=******");
        return sanitized;
    }
}
