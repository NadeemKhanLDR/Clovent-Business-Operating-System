using Clovent.Restaurant.Outbox;

namespace Clovent.Desktop.Sync;

/// <summary>Feature codes checked through <c>IFeatureAuthorizationPolicy</c> for sync administration.</summary>
public static class SyncAdminFeatureCodes
{
    /// <summary>Permission code <c>feature.branchsync.view</c> - view sync administration data.</summary>
    public const string View = "branchsync.view";

    /// <summary>Permission code <c>feature.branchsync.sync</c> - request manual retry of failed sync jobs.</summary>
    public const string Sync = "branchsync.sync";

    /// <summary>
    /// Permission code <c>feature.branchsync.archive</c> - archive failed sync jobs with a mandatory reason.
    /// Requires a catalog entry under <c>SystemPermissionCatalog</c>; absent grants fail closed.
    /// </summary>
    public const string Archive = "branchsync.archive";
}

/// <summary>Durable audit record of an authorized synchronization administration action.</summary>
public sealed record SyncAdminAuditEntry(
    Guid AuditId,
    DateTimeOffset TimestampUtc,
    string Action,
    Guid JobId,
    string MessageType,
    string PreviousStatus,
    string ResultingStatus,
    Guid ActorUserId,
    string ActorDisplayName,
    string? Reason,
    string Outcome);

/// <summary>Result of an authorized (or denied) sync administration action.</summary>
public sealed record SyncAdminOperationResult(bool Succeeded, string Message, bool AccessDenied = false);

/// <summary>Display model for a failed/dead-letter outbox sync job.</summary>
public sealed class SyncAdminJobItem
{
    /// <summary>Outbox message identifier.</summary>
    public Guid JobId { get; init; }

    /// <summary>Outbox message type discriminator.</summary>
    public string MessageType { get; init; } = string.Empty;

    /// <summary>Raw persisted outbox status name.</summary>
    public string RawStatus { get; init; } = string.Empty;

    /// <summary>Honest delivery state description. Non-completed jobs are never labelled sent.</summary>
    public string DeliveryStatus { get; init; } = string.Empty;

    /// <summary>Number of worker attempts recorded on the outbox row.</summary>
    public int AttemptCount { get; init; }

    /// <summary>Creation timestamp (UTC formatted).</summary>
    public string CreatedAt { get; init; } = string.Empty;

    /// <summary>Last attempt timestamp (UTC formatted) or "None".</summary>
    public string LastAttemptAt { get; init; } = string.Empty;

    /// <summary>Next scheduled retry timestamp (UTC formatted) or "None".</summary>
    public string NextRetryAt { get; init; } = string.Empty;

    /// <summary>Last recorded failure reason, or "None".</summary>
    public string FailureReason { get; init; } = string.Empty;

    /// <summary>Whether an authorized archival decision has been recorded for this job.</summary>
    public bool IsArchived { get; init; }

    /// <summary>Mandatory reason recorded with the archival decision.</summary>
    public string ArchivedReason { get; init; } = string.Empty;

    /// <summary>Display name of the administrator who archived the job.</summary>
    public string ArchivedBy { get; init; } = string.Empty;

    /// <summary>Timestamp of the archival decision (UTC formatted).</summary>
    public string ArchivedAt { get; init; } = string.Empty;
}

/// <summary>Display model for a retry/archival audit history entry.</summary>
public sealed class SyncAdminHistoryItem
{
    /// <summary>Audit entry identifier.</summary>
    public Guid AuditId { get; init; }

    /// <summary>Timestamp of the action (UTC formatted).</summary>
    public string Timestamp { get; init; } = string.Empty;

    /// <summary>Action name (RetryRequested or Archived).</summary>
    public string Action { get; init; } = string.Empty;

    /// <summary>Target outbox job identifier.</summary>
    public Guid JobId { get; init; }

    /// <summary>Outbox message type discriminator.</summary>
    public string MessageType { get; init; } = string.Empty;

    /// <summary>Status before the action.</summary>
    public string PreviousStatus { get; init; } = string.Empty;

    /// <summary>Status after the action.</summary>
    public string ResultingStatus { get; init; } = string.Empty;

    /// <summary>Actor display name (with user identifier).</summary>
    public string Actor { get; init; } = string.Empty;

    /// <summary>Reason supplied for the action, or "None".</summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>Honest delivery outcome recorded by the action.</summary>
    public string Outcome { get; init; } = string.Empty;
}

/// <summary>Point-in-time administration snapshot for the Back Office synchronization screen.</summary>
public sealed class SyncAdministrationSnapshot
{
    /// <summary>True when the current session is not authorized to view sync administration data.</summary>
    public bool AccessDenied { get; init; }

    /// <summary>Human-readable authorization message when access is denied.</summary>
    public string AccessMessage { get; init; } = string.Empty;

    /// <summary>Configured deployment mode name (Standalone / Connected / Unknown).</summary>
    public string DeploymentMode { get; init; } = string.Empty;

    /// <summary>Effective operating mode (Standalone Local Only vs Connected).</summary>
    public string EffectiveMode { get; init; } = string.Empty;

    /// <summary>True when replication is effectively local-only (Standalone or disabled).</summary>
    public bool IsStandalone { get; init; }

    /// <summary>Whether the configured transport Enabled flag is set.</summary>
    public bool ReplicationEnabled { get; init; }

    /// <summary>Current connection status description.</summary>
    public string ConnectionStatus { get; init; } = string.Empty;

    /// <summary>Last successful synchronization handshake description.</summary>
    public string LastSuccessfulSync { get; init; } = string.Empty;

    /// <summary>Last successful synchronization timestamp when a real handshake exists.</summary>
    public DateTimeOffset? LastSuccessfulSyncUtc { get; init; }

    /// <summary>Count of pending/retry-scheduled outbox jobs.</summary>
    public int PendingJobCount { get; init; }

    /// <summary>Count of failed + dead-letter outbox jobs.</summary>
    public int FailedJobCount { get; init; }

    /// <summary>Count of failed/dead-letter jobs with an authorized archival decision recorded.</summary>
    public int ArchivedFailedJobCount { get; init; }

    /// <summary>Most recent failure reason among active failed jobs, or "None".</summary>
    public string FailureReason { get; init; } = string.Empty;

    /// <summary>Configuration warning/notice (for example unconfigured loopback endpoint).</summary>
    public string ConfigurationNotice { get; init; } = string.Empty;

    /// <summary>Whether the current session may request retries.</summary>
    public bool CanRetry { get; init; }

    /// <summary>Whether the current session may archive failed jobs.</summary>
    public bool CanArchive { get; init; }

    /// <summary>Failed/dead-letter jobs with archived flags applied from the audit ledger.</summary>
    public IReadOnlyList<SyncAdminJobItem> Jobs { get; init; } = [];

    /// <summary>Audit history entries mapped for display, newest first.</summary>
    public IReadOnlyList<SyncAdminHistoryItem> History { get; init; } = [];
}

/// <summary>Application service for authorized synchronization administration.</summary>
public interface ISyncAdministrationService
{
    /// <summary>Builds the administration snapshot, failing closed when the view permission is absent.</summary>
    Task<SyncAdministrationSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default);

    /// <summary>Authorizes and requests retry of a failed/dead-letter sync job without marking it delivered.</summary>
    Task<SyncAdminOperationResult> RetryJobAsync(Guid jobId, CancellationToken cancellationToken = default);

    /// <summary>Authorizes and records an archival decision for a failed/dead-letter job with a mandatory reason.</summary>
    Task<SyncAdminOperationResult> ArchiveJobAsync(Guid jobId, string? reason, CancellationToken cancellationToken = default);
}

/// <summary>Durable audit ledger for sync administration actions.</summary>
public interface ISyncAdminAuditStore
{
    /// <summary>Returns all persisted audit entries.</summary>
    Task<IReadOnlyList<SyncAdminAuditEntry>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Appends a new audit entry durably.</summary>
    Task AppendAsync(SyncAdminAuditEntry entry, CancellationToken cancellationToken = default);
}

/// <summary>Maps outbox lifecycle statuses to honest delivery descriptions.</summary>
public static class SyncDeliveryStatusFormatter
{
    /// <summary>Describes an outbox status without ever classifying an undelivered job as sent.</summary>
    public static string Describe(OutboxMessageStatus status) => status switch
    {
        OutboxMessageStatus.Pending => "Pending (awaiting delivery)",
        OutboxMessageStatus.Processing => "Processing (delivery unconfirmed)",
        OutboxMessageStatus.RetryScheduled => "Retry Scheduled (awaiting delivery)",
        OutboxMessageStatus.Failed => "Failed - not delivered",
        OutboxMessageStatus.DeadLetter => "Dead Letter - not delivered",
        OutboxMessageStatus.Completed => "Completed (receiver acknowledged)",
        _ => "Unknown"
    };
}
