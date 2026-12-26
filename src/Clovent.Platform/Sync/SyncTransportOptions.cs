namespace Clovent.Platform.Sync;

/// <summary>Explicit replication deployment mode for a CBOS terminal.</summary>
public enum SyncDeploymentMode
{
    /// <summary>Single-terminal standalone mode; no remote delta-sync receiver is expected.</summary>
    Standalone = 0,

    /// <summary>Connected multi-terminal mode; a valid HTTP/HTTPS replication endpoint is required when enabled.</summary>
    Connected = 1
}

/// <summary>Configuration options for authenticated HTTP transport between branch terminals.</summary>
public sealed class SyncTransportOptions
{
    /// <summary>Default loopback receiver URI retained for backward compatibility when unconfigured.</summary>
    public const string DefaultEndpointUri = "http://localhost:14443/api/sync/deltas/";

    /// <summary>Explicit deployment mode (defaults to <see cref="SyncDeploymentMode.Connected"/> so replication is never silently disabled).</summary>
    public SyncDeploymentMode DeploymentMode { get; set; } = SyncDeploymentMode.Connected;

    /// <summary>Explicit toggle enabling outbound delta-sync HTTP transport (defaults to <c>true</c>).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Endpoint URI for the receiver HTTP listener or reverse proxy.</summary>
    public string EndpointUri { get; set; } = DefaultEndpointUri;

    /// <summary>Shared cryptographic secret used for HMAC-SHA256 payload signing and tamper verification.</summary>
    public string SharedReplicationSecret { get; set; } = "CBOS_BRANCH_REPLICATION_SECRET_KEY_PROD_2026";

    /// <summary>Maximum allowed payload size in bytes to prevent denial of service (default 1 MB).</summary>
    public int MaxPayloadSizeBytes { get; set; } = 1024 * 1024;

    /// <summary>Network request timeout in seconds (default 10s).</summary>
    public int RequestTimeoutSeconds { get; set; } = 10;

    /// <summary>Maximum acceptable clock skew between sender and receiver in seconds (default 300s = 5m).</summary>
    public int AllowedClockSkewSeconds { get; set; } = 300;

    /// <summary>Bounded maximum retry attempts before routing a failed sync job to DeadLetter (default 5).</summary>
    public int MaxRetryAttempts { get; set; } = 5;

    /// <summary>Returns <c>true</c> when <see cref="EndpointUri"/> points to the unconfigured default loopback receiver.</summary>
    public bool IsDefaultLoopbackEndpoint =>
        Uri.TryCreate(EndpointUri, UriKind.Absolute, out var uri) &&
        uri.IsLoopback &&
        uri.Port == 14443;

    /// <summary>Validates transport options against the configured deployment mode and bounded retry/limit invariants.</summary>
    public bool Validate(out IReadOnlyList<string> errors)
    {
        var list = new List<string>();

        if (!Enum.IsDefined(DeploymentMode))
        {
            list.Add($"Unsupported DeploymentMode value '{DeploymentMode}'.");
        }

        if (MaxPayloadSizeBytes <= 0)
        {
            list.Add("MaxPayloadSizeBytes must be greater than zero.");
        }

        if (RequestTimeoutSeconds <= 0 || RequestTimeoutSeconds > 300)
        {
            list.Add("RequestTimeoutSeconds must be between 1 and 300.");
        }

        if (AllowedClockSkewSeconds <= 0 || AllowedClockSkewSeconds > 3600)
        {
            list.Add("AllowedClockSkewSeconds must be between 1 and 3600.");
        }

        if (MaxRetryAttempts < 0 || MaxRetryAttempts > 20)
        {
            list.Add("MaxRetryAttempts must be between 0 and 20.");
        }

        var requiresEndpoint = DeploymentMode == SyncDeploymentMode.Connected && Enabled;
        if (requiresEndpoint)
        {
            if (string.IsNullOrWhiteSpace(EndpointUri))
            {
                list.Add("EndpointUri is required when DeploymentMode is Connected and Enabled is true.");
            }
            else if (!IsValidHttpEndpoint(EndpointUri))
            {
                list.Add($"EndpointUri '{EndpointUri}' must be a valid absolute http or https URI.");
            }

            if (string.IsNullOrWhiteSpace(SharedReplicationSecret))
            {
                list.Add("SharedReplicationSecret is required when DeploymentMode is Connected and Enabled is true.");
            }
        }
        else if (!string.IsNullOrWhiteSpace(EndpointUri) && !IsValidHttpEndpoint(EndpointUri))
        {
            list.Add($"EndpointUri '{EndpointUri}' must be a valid absolute http or https URI when specified.");
        }

        errors = list;
        return list.Count == 0;
    }

    /// <summary>Throws <see cref="InvalidOperationException"/> if the options are invalid for the configured deployment mode.</summary>
    public void EnsureValid()
    {
        if (!Validate(out var errors))
        {
            throw new InvalidOperationException($"Invalid SyncTransportOptions: {string.Join(" ", errors)}");
        }
    }

    private static bool IsValidHttpEndpoint(string uriText) =>
        Uri.TryCreate(uriText, UriKind.Absolute, out var uri) &&
        (uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
         uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase));
}
