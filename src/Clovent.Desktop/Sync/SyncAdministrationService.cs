using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Sync;
using Clovent.Restaurant.Outbox;

namespace Clovent.Desktop.Sync;

/// <summary>
/// Default implementation of authorized synchronization administration.
/// Enforces fail-closed feature authorization, keeps undelivered jobs honest
/// (never marking them Completed), and records every retry/archival action in
/// the durable audit ledger. Archival records the administrative decision only
/// and never mutates or deletes the underlying outbox row.
/// </summary>
public sealed class SyncAdministrationService : ISyncAdministrationService
{
    private readonly IOutboxRepository? _outboxRepository;
    private readonly IFeatureAuthorizationPolicy? _featurePolicy;
    private readonly ICurrentSession? _currentSession;
    private readonly ISyncAdminAuditStore? _auditStore;
    private readonly SyncTransportOptions? _transportOptions;
    private readonly ISyncPacketDispatcher? _syncDispatcher;
    private readonly INetworkConnectivityProbe? _connectivityProbe;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the synchronization administration service.</summary>
    public SyncAdministrationService(
        IOutboxRepository? outboxRepository,
        IFeatureAuthorizationPolicy? featurePolicy,
        ICurrentSession? currentSession,
        ISyncAdminAuditStore? auditStore = null,
        SyncTransportOptions? transportOptions = null,
        ISyncPacketDispatcher? syncDispatcher = null,
        INetworkConnectivityProbe? connectivityProbe = null,
        TimeProvider? timeProvider = null)
    {
        _outboxRepository = outboxRepository;
        _featurePolicy = featurePolicy;
        _currentSession = currentSession;
        _auditStore = auditStore;
        _transportOptions = transportOptions;
        _syncDispatcher = syncDispatcher;
        _connectivityProbe = connectivityProbe;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc/>
    public async Task<SyncAdministrationSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        if (!await IsAuthorizedAsync(SyncAdminFeatureCodes.View, cancellationToken).ConfigureAwait(false))
        {
            return new SyncAdministrationSnapshot
            {
                AccessDenied = true,
                AccessMessage = "Access denied: feature.branchsync.view is required to view synchronization administration.",
                DeploymentMode = "Unavailable",
                EffectiveMode = "Unavailable",
                ConnectionStatus = "Unavailable",
                LastSuccessfulSync = "Unavailable",
                FailureReason = "Unavailable"
            };
        }

        var canRetry = await IsAuthorizedAsync(SyncAdminFeatureCodes.Sync, cancellationToken).ConfigureAwait(false);
        var canArchive = await IsAuthorizedAsync(SyncAdminFeatureCodes.Archive, cancellationToken).ConfigureAwait(false);

        var options = _transportOptions;
        var isStandalone = options != null &&
            (options.DeploymentMode == SyncDeploymentMode.Standalone || !options.Enabled);
        var deploymentMode = options?.DeploymentMode.ToString() ?? "Unknown";
        var effectiveMode = options == null
            ? "Unknown (configuration not bound)"
            : isStandalone ? "Standalone (Local Only)" : "Connected";
        var replicationEnabled = options?.Enabled ?? false;

        OutboxStatistics? statistics = null;
        IReadOnlyList<OutboxMessage> failedMessages = [];
        if (_outboxRepository != null)
        {
            statistics = await _outboxRepository.GetStatisticsAsync(cancellationToken).ConfigureAwait(false);
            failedMessages = await _outboxRepository.GetDeadLetterAndFailedMessagesAsync(100, cancellationToken)
                .ConfigureAwait(false);
        }

        var auditEntries = _auditStore != null
            ? await _auditStore.GetAllAsync(cancellationToken).ConfigureAwait(false)
            : [];

        var archiveByJob = auditEntries
            .Where(e => string.Equals(e.Action, SyncAuditActions.Archived, StringComparison.Ordinal))
            .GroupBy(e => e.JobId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(e => e.TimestampUtc).First());

        var jobs = failedMessages
            .Select(message => MapJob(message, archiveByJob))
            .ToList();

        var pendingCount = statistics == null
            ? 0
            : statistics.PendingCount + statistics.RetryScheduledCount;
        var failedCount = statistics == null
            ? jobs.Count
            : statistics.FailedCount + statistics.DeadLetterCount;

        var failureReason = jobs
            .FirstOrDefault(j => !j.IsArchived && !string.IsNullOrWhiteSpace(j.FailureReason) &&
                                 !string.Equals(j.FailureReason, "None", StringComparison.Ordinal))
            ?.FailureReason
            ?? (failedCount == 0 ? "None" : "No failure reason recorded");

        var (connectionStatus, lastSuccessfulSync, lastSuccessfulSyncUtc) =
            DescribeConnection(isStandalone, options);

        var history = auditEntries
            .OrderByDescending(e => e.TimestampUtc)
            .Select(MapHistory)
            .ToList();

        return new SyncAdministrationSnapshot
        {
            DeploymentMode = deploymentMode,
            EffectiveMode = effectiveMode,
            IsStandalone = isStandalone,
            ReplicationEnabled = replicationEnabled,
            ConnectionStatus = connectionStatus,
            LastSuccessfulSync = lastSuccessfulSync,
            LastSuccessfulSyncUtc = lastSuccessfulSyncUtc,
            PendingJobCount = pendingCount,
            FailedJobCount = failedCount,
            ArchivedFailedJobCount = jobs.Count(j => j.IsArchived),
            FailureReason = failureReason,
            ConfigurationNotice = DescribeConfiguration(options, isStandalone),
            CanRetry = canRetry,
            CanArchive = canArchive,
            Jobs = jobs,
            History = history
        };
    }

    /// <inheritdoc/>
    public async Task<SyncAdminOperationResult> RetryJobAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        if (!await IsAuthorizedAsync(SyncAdminFeatureCodes.Sync, cancellationToken).ConfigureAwait(false))
        {
            return new SyncAdminOperationResult(
                false,
                "Access denied: feature.branchsync.sync is required to retry synchronization jobs.",
                AccessDenied: true);
        }

        if (_outboxRepository == null)
        {
            return new SyncAdminOperationResult(false, "Outbox repository is unavailable; retry was not applied.");
        }

        if (_auditStore == null)
        {
            return new SyncAdminOperationResult(false, "Audit ledger is unavailable; retry was not applied.");
        }

        var options = _transportOptions;
        if (options == null)
        {
            return new SyncAdminOperationResult(
                false,
                "Retry denied: replication configuration is not available (deployment mode unknown). The job was left unchanged.");
        }

        if (options.DeploymentMode != SyncDeploymentMode.Connected || !options.Enabled)
        {
            return new SyncAdminOperationResult(
                false,
                "Retry denied: deployment mode is Standalone or replication is disabled, so remote delivery is not configured. The job was left unchanged.");
        }

        if (!options.Validate(out var configurationErrors))
        {
            return new SyncAdminOperationResult(
                false,
                $"Retry denied: invalid replication configuration ({string.Join(" ", configurationErrors)}). The job was left unchanged.");
        }

        var message = await _outboxRepository.GetByIdAsync(new OutboxMessageId(jobId), cancellationToken)
            .ConfigureAwait(false);
        if (message == null)
        {
            return new SyncAdminOperationResult(false, $"Synchronization job {jobId} was not found.");
        }

        if (message.Status == OutboxMessageStatus.Completed)
        {
            return new SyncAdminOperationResult(
                false,
                "Completed jobs cannot be retried; only Failed or DeadLetter jobs are eligible.");
        }

        if (message.Status is not (OutboxMessageStatus.Failed or OutboxMessageStatus.DeadLetter))
        {
            return new SyncAdminOperationResult(
                false,
                $"Only Failed or DeadLetter jobs can be retried. Current status is {message.Status}.");
        }

        var previousStatus = message.Status.ToString();
        var actor = ResolveActor();
        var now = _timeProvider.GetUtcNow();

        message.RetryNow();
        await _outboxRepository.UpdateAsync(message, cancellationToken).ConfigureAwait(false);

        var entry = new SyncAdminAuditEntry(
            AuditId: Guid.NewGuid(),
            TimestampUtc: now,
            Action: SyncAuditActions.RetryRequested,
            JobId: jobId,
            MessageType: message.MessageType,
            PreviousStatus: previousStatus,
            ResultingStatus: message.Status.ToString(),
            ActorUserId: actor.UserId,
            ActorDisplayName: actor.DisplayName,
            Reason: null,
            Outcome: SyncDeliveryStatusFormatter.Describe(message.Status));

        var auditWarning = await TryAppendAuditAsync(entry, cancellationToken).ConfigureAwait(false);
        return new SyncAdminOperationResult(
            true,
            $"Retry requested for {message.MessageType} job {jobId}. Status is now {message.Status} (not yet delivered).{auditWarning}");
    }

    /// <inheritdoc/>
    public async Task<SyncAdminOperationResult> ArchiveJobAsync(
        Guid jobId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        if (!await IsAuthorizedAsync(SyncAdminFeatureCodes.Archive, cancellationToken).ConfigureAwait(false))
        {
            return new SyncAdminOperationResult(
                false,
                "Access denied: feature.branchsync.archive is required to archive synchronization jobs.",
                AccessDenied: true);
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return new SyncAdminOperationResult(false, "An archival reason is required. The job was not archived.");
        }

        var trimmedReason = reason.Trim();
        if (trimmedReason.Length > 500)
        {
            return new SyncAdminOperationResult(false, "Archival reason must be 500 characters or fewer.");
        }

        if (_outboxRepository == null)
        {
            return new SyncAdminOperationResult(false, "Outbox repository is unavailable; archival was not recorded.");
        }

        if (_auditStore == null)
        {
            return new SyncAdminOperationResult(false, "Audit ledger is unavailable; archival was not recorded.");
        }

        var message = await _outboxRepository.GetByIdAsync(new OutboxMessageId(jobId), cancellationToken)
            .ConfigureAwait(false);
        if (message == null)
        {
            return new SyncAdminOperationResult(false, $"Synchronization job {jobId} was not found.");
        }

        if (message.Status == OutboxMessageStatus.Completed)
        {
            return new SyncAdminOperationResult(
                false,
                "Completed jobs are immutable history and cannot be archived.");
        }

        if (message.Status is not (OutboxMessageStatus.Failed or OutboxMessageStatus.DeadLetter))
        {
            return new SyncAdminOperationResult(
                false,
                $"Only Failed or DeadLetter jobs can be archived. Current status is {message.Status}.");
        }

        var existing = await _auditStore.GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (existing.Any(e =>
                e.JobId == jobId &&
                string.Equals(e.Action, SyncAuditActions.Archived, StringComparison.Ordinal)))
        {
            return new SyncAdminOperationResult(false, $"Synchronization job {jobId} is already archived.");
        }

        var actor = ResolveActor();
        var status = message.Status.ToString();
        var entry = new SyncAdminAuditEntry(
            AuditId: Guid.NewGuid(),
            TimestampUtc: _timeProvider.GetUtcNow(),
            Action: SyncAuditActions.Archived,
            JobId: jobId,
            MessageType: message.MessageType,
            PreviousStatus: status,
            ResultingStatus: status,
            ActorUserId: actor.UserId,
            ActorDisplayName: actor.DisplayName,
            Reason: trimmedReason,
            Outcome: $"Row preserved in {status} (not delivered); administrative archive only - not marked Completed.");

        await _auditStore.AppendAsync(entry, cancellationToken).ConfigureAwait(false);
        return new SyncAdminOperationResult(
            true,
            $"Archived {message.MessageType} job {jobId} with reason. The outbox row remains preserved in {status} and was not marked Completed.");
    }

    private async Task<bool> IsAuthorizedAsync(string featureCode, CancellationToken cancellationToken)
    {
        if (_featurePolicy == null)
        {
            return false;
        }

        if (_currentSession?.UserId is not Guid userId || userId == Guid.Empty)
        {
            return false;
        }

        try
        {
            return await _featurePolicy.CanUseFeatureAsync(userId, featureCode, cancellationToken)
                .ConfigureAwait(false);
        }
        catch
        {
            // Authorization must fail closed on any unexpected error.
            return false;
        }
    }

    private (Guid UserId, string DisplayName) ResolveActor()
    {
        var userId = _currentSession?.UserId ?? Guid.Empty;
        var displayName = _currentSession?.DisplayName;
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = _currentSession?.UserName;
        }

        return (userId, string.IsNullOrWhiteSpace(displayName) ? userId.ToString("D") : displayName);
    }

    private async Task<string> TryAppendAuditAsync(SyncAdminAuditEntry entry, CancellationToken cancellationToken)
    {
        try
        {
            await _auditStore!.AppendAsync(entry, cancellationToken).ConfigureAwait(false);
            return string.Empty;
        }
        catch (Exception ex)
        {
            return $" Warning: audit history could not be persisted ({ex.Message}).";
        }
    }

    private string DescribeConfiguration(SyncTransportOptions? options, bool isStandalone)
    {
        if (options == null)
        {
            return "Replication configuration is not bound; deployment mode is unknown.";
        }

        if (!options.Validate(out var errors))
        {
            return $"Invalid replication configuration: {string.Join(" ", errors)}";
        }

        if (isStandalone)
        {
            return "Standalone mode: remote replication is disabled. Existing pending or dead-letter sync rows are preserved and are never marked Completed without delivery.";
        }

        if (options.IsDefaultLoopbackEndpoint)
        {
            return $"Connected mode is using the default loopback endpoint ({options.EndpointUri}); configure Replication:Transport:EndpointUri for a real branch receiver.";
        }

        return "Connected mode: replication endpoint is configured.";
    }

    private (string ConnectionStatus, string LastSuccessfulSync, DateTimeOffset? LastSuccessfulSyncUtc) DescribeConnection(
        bool isStandalone,
        SyncTransportOptions? options)
    {
        if (isStandalone)
        {
            return ("Local Only (no remote endpoint)", "Not applicable (Standalone Local Only)", null);
        }

        if (options == null)
        {
            return ("Unknown (configuration not bound)", "Unknown", null);
        }

        if (_syncDispatcher == null)
        {
            return ("Unknown (dispatcher unavailable)", "Unknown", null);
        }

        var handshake = _syncDispatcher.GetHandshakeStatus();
        var lastSync = handshake.LastHandshakeUtc;
        var lastSyncDescription = lastSync.HasValue
            ? FormatUtc(lastSync.Value)
            : "Never (no successful synchronization recorded)";

        string connection;
        if (_connectivityProbe != null && !_connectivityProbe.IsConnected)
        {
            connection = "Offline (network link down)";
        }
        else if (string.Equals(handshake.CircuitBreakerState, "Open", StringComparison.OrdinalIgnoreCase))
        {
            connection = "Degraded (circuit breaker Open; retry awaiting cooldown)";
        }
        else if (!lastSync.HasValue)
        {
            connection = $"Ready (circuit {handshake.CircuitBreakerState}; no handshake yet)";
        }
        else
        {
            connection = $"Online (circuit {handshake.CircuitBreakerState})";
        }

        return (connection, lastSyncDescription, lastSync);
    }

    private SyncAdminJobItem MapJob(OutboxMessage message, Dictionary<Guid, SyncAdminAuditEntry> archiveByJob)
    {
        archiveByJob.TryGetValue(message.Id.Value, out var archive);
        return new SyncAdminJobItem
        {
            JobId = message.Id.Value,
            MessageType = message.MessageType,
            RawStatus = message.Status.ToString(),
            DeliveryStatus = SyncDeliveryStatusFormatter.Describe(message.Status),
            AttemptCount = message.AttemptCount,
            CreatedAt = FormatUtc(message.CreatedAtUtc),
            LastAttemptAt = message.LastAttemptAtUtc.HasValue ? FormatUtc(message.LastAttemptAtUtc.Value) : "None",
            NextRetryAt = message.NextRetryAtUtc.HasValue ? FormatUtc(message.NextRetryAtUtc.Value) : "None",
            FailureReason = string.IsNullOrWhiteSpace(message.LastError) ? "None" : message.LastError!,
            IsArchived = archive != null,
            ArchivedReason = archive?.Reason ?? string.Empty,
            ArchivedBy = archive?.ActorDisplayName ?? string.Empty,
            ArchivedAt = archive != null ? FormatUtc(archive.TimestampUtc) : string.Empty
        };
    }

    private static SyncAdminHistoryItem MapHistory(SyncAdminAuditEntry entry) => new()
    {
        AuditId = entry.AuditId,
        Timestamp = FormatUtc(entry.TimestampUtc),
        Action = entry.Action,
        JobId = entry.JobId,
        MessageType = entry.MessageType,
        PreviousStatus = entry.PreviousStatus,
        ResultingStatus = entry.ResultingStatus,
        Actor = $"{entry.ActorDisplayName} ({ShortId(entry.ActorUserId)})",
        Reason = string.IsNullOrWhiteSpace(entry.Reason) ? "None" : entry.Reason!,
        Outcome = entry.Outcome
    };

    private static string FormatUtc(DateTimeOffset value) =>
        FormattableString.Invariant($"{value.UtcDateTime:yyyy-MM-dd HH:mm:ss} UTC");

    private static string ShortId(Guid id) => id == Guid.Empty ? "unknown" : id.ToString("D")[..8];

    /// <summary>Canonical audit action names.</summary>
    public static class SyncAuditActions
    {
        /// <summary>A manual retry request was applied to an outbox row.</summary>
        public const string RetryRequested = "RetryRequested";

        /// <summary>An administrative archive decision was recorded for an outbox row.</summary>
        public const string Archived = "Archived";
    }
}
