using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Printing;
using Clovent.Restaurant.Application.Outbox.Dtos;
using Clovent.Restaurant.Application.Printing;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Outbox;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Clovent.Desktop.Printing;

/// <summary>
/// Explicit, authorized recovery interface for failed or dead-letter receipt print jobs.
/// Lists failed jobs from the transactional outbox, previews the immutable receipt snapshot,
/// prints a clearly marked reprint to an explicitly selected printer (configured profile or
/// non-interactive Debug QA simulated file printer), verifies output, records durable audit
/// history, and only then transitions the outbox job to Completed.
/// Automatic routing and fail-closed NULL-terminal behavior are never changed here.
/// </summary>
public sealed class FailedReceiptRecoveryService
{
    /// <summary>Distinct reprint marker embedded in every recovered receipt output.</summary>
    public const string ReprintMarker = "RECOVERED REPRINT";

    /// <summary>Recommended feature permission code for recovery (report to permission catalog owner).</summary>
    public const string RecoveryFeatureCode = "receiptrecovery.recover";

    private static readonly string[] ViewFeatureCandidates =
    [
        "printerhealth.view",
        "printers.view",
        "printers.health",
        "printers.manage",
        RecoveryFeatureCode
    ];

    private static readonly string[] RecoveryFeatureCandidates =
    [
        RecoveryFeatureCode,
        "printers.manage"
    ];

    private readonly IReceiptRecoveryOutboxStore _outboxStore;
    private readonly IServiceScopeFactory? _scopeFactory;
    private readonly IFeatureAuthorizationPolicy? _featurePolicy;
    private readonly ICurrentSession? _currentSession;
    private readonly IPrinterConfigurationStore? _configStore;
    private readonly IPrinterAdapter? _printerAdapter;
    private readonly IPrinterJobTracker? _jobTracker;
    private readonly IWindowsPrinterQueueProvider? _queueProvider;
    private readonly IPrintJobQuarantineStore? _quarantineStore;
    private readonly ReceiptRecoveryAuditStore _auditStore;
    private readonly string _qaOutputDirectory;
    private readonly bool _qaSimulatedSupported;
    private readonly ILogger<FailedReceiptRecoveryService>? _logger;
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _recoveryLocks = new();

    /// <summary>Constructs the recovery service with explicit dependencies.</summary>
    public FailedReceiptRecoveryService(
        IReceiptRecoveryOutboxStore outboxStore,
        IFeatureAuthorizationPolicy? featurePolicy = null,
        ICurrentSession? currentSession = null,
        IServiceScopeFactory? scopeFactory = null,
        IPrinterConfigurationStore? configStore = null,
        IPrinterAdapter? printerAdapter = null,
        IPrinterJobTracker? jobTracker = null,
        IWindowsPrinterQueueProvider? queueProvider = null,
        IPrintJobQuarantineStore? quarantineStore = null,
        ReceiptRecoveryAuditStore? auditStore = null,
        string? auditDirectory = null,
        string? qaOutputDirectory = null,
        bool? qaSimulatedSupportedOverride = null,
        ILogger<FailedReceiptRecoveryService>? logger = null)
    {
        _outboxStore = outboxStore ?? throw new ArgumentNullException(nameof(outboxStore));
        _featurePolicy = featurePolicy;
        _currentSession = currentSession;
        _scopeFactory = scopeFactory;
        _configStore = configStore;
        _printerAdapter = printerAdapter;
        _jobTracker = jobTracker;
        _queueProvider = queueProvider;
        _quarantineStore = quarantineStore;
        _auditStore = auditStore ?? new ReceiptRecoveryAuditStore(auditDirectory);
        _qaOutputDirectory = string.IsNullOrWhiteSpace(qaOutputDirectory)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Clovent", "QA-Receipts", "recovery")
            : qaOutputDirectory;
        _qaSimulatedSupported = qaSimulatedSupportedOverride ?? SimulatedReceiptFilePrinter.IsSupported;
        _logger = logger;
    }

    /// <summary>
    /// Creates a production recovery service when all required desktop services are available;
    /// returns null otherwise so the host screen can report recovery as unavailable.
    /// </summary>
    public static FailedReceiptRecoveryService? TryCreate(
        IServiceScopeFactory? scopeFactory,
        ICurrentSession? currentSession,
        IPrinterConfigurationStore? configStore,
        IPrinterAdapter? printerAdapter,
        IPrinterJobTracker? jobTracker,
        IWindowsPrinterQueueProvider? queueProvider,
        IPrintJobQuarantineStore? quarantineStore = null,
        ILogger<FailedReceiptRecoveryService>? logger = null)
    {
        if (scopeFactory == null || currentSession == null || configStore == null ||
            printerAdapter == null || jobTracker == null || queueProvider == null)
        {
            return null;
        }

        return new FailedReceiptRecoveryService(
            new ScopedOutboxReceiptRecoveryStore(scopeFactory),
            featurePolicy: null,
            currentSession: currentSession,
            scopeFactory: scopeFactory,
            configStore: configStore,
            printerAdapter: printerAdapter,
            jobTracker: jobTracker,
            queueProvider: queueProvider,
            quarantineStore: quarantineStore,
            logger: logger);
    }

    /// <summary>Lists expired/failed/dead-letter receipt print jobs with snapshot previews and audit history.</summary>
    public async Task<IReadOnlyList<FailedReceiptJobRecord>> GetFailedReceiptJobsAsync(
        int maxCount = 200,
        CancellationToken cancellationToken = default)
    {
        await EnsureAuthorizedAsync(ViewFeatureCandidates, "view failed receipt print jobs", cancellationToken).ConfigureAwait(false);

        var messages = await _outboxStore.GetFailedReceiptPrintMessagesAsync(maxCount, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<QuarantinedPrintJob> quarantined = _quarantineStore != null
            ? await _quarantineStore.GetQuarantinedJobsAsync(cancellationToken).ConfigureAwait(false)
            : [];
        var auditHistory = _auditStore.GetAll();

        return messages
            .Where(m => string.Equals(m.MessageType, OutboxMessageType.ReceiptPrint, StringComparison.OrdinalIgnoreCase))
            .Where(m => m.Status is OutboxMessageStatus.DeadLetter or OutboxMessageStatus.Failed)
            .Select(m => FailedReceiptJobMapper.Map(
                m,
                quarantined.FirstOrDefault(q => q.JobId == m.Id.Value),
                auditHistory.Where(a => a.JobId == m.Id.Value).ToList()))
            .OrderByDescending(j => j.LastAttemptAtUtc ?? j.CreatedAtUtc)
            .ToList();
    }

    /// <summary>Returns durable recovery audit history ordered newest first.</summary>
    public async Task<IReadOnlyList<ReceiptRecoveryAuditEntry>> GetAuditHistoryAsync(CancellationToken cancellationToken = default)
    {
        await EnsureAuthorizedAsync(ViewFeatureCandidates, "view receipt recovery audit history", cancellationToken).ConfigureAwait(false);
        return _auditStore.GetAll();
    }

    /// <summary>Lists explicitly selectable recovery printer targets (enabled profiles plus QA simulated printer when supported).</summary>
    public async Task<IReadOnlyList<ReceiptRecoveryTarget>> GetAvailableTargetsAsync(CancellationToken cancellationToken = default)
    {
        await EnsureAuthorizedAsync(ViewFeatureCandidates, "list receipt recovery printers", cancellationToken).ConfigureAwait(false);

        var config = _configStore != null
            ? await _configStore.LoadAsync(cancellationToken).ConfigureAwait(false)
            : new PrinterConfiguration();

        var targets = config.Profiles
            .Where(p => p.IsEnabled)
            .OrderByDescending(p => p.Role == PrinterRole.Receipt)
            .ThenBy(p => p.ProfileName, StringComparer.OrdinalIgnoreCase)
            .Select(p => new ReceiptRecoveryTarget(
                p.Id.ToString("D"),
                $"{p.ProfileName} [{p.Role}] ({p.SystemPrinterName})",
                p.SystemPrinterName,
                p.Id,
                IsQaSimulatedFilePrinter: false))
            .ToList();

        if (_qaSimulatedSupported)
        {
            targets.Add(new ReceiptRecoveryTarget(
                SimulatedReceiptFilePrinter.TargetId,
                SimulatedReceiptFilePrinter.DisplayName,
                SystemPrinterName: null,
                ProfileId: null,
                IsQaSimulatedFilePrinter: true));
        }

        return targets;
    }

    /// <summary>
    /// Executes an explicitly confirmed, authorized recovery reprint for one failed receipt job.
    /// Fails closed on missing permission, missing confirmation, missing reason, invalid snapshot,
    /// unavailable target, duplicate output, or failed output verification. Never marks the job
    /// Completed unless verified output was actually produced.
    /// </summary>
    public async Task<ReceiptRecoveryResult> RecoverAsync(
        ReceiptRecoveryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureAuthorizedAsync(RecoveryFeatureCandidates, "recover failed receipt print jobs", cancellationToken).ConfigureAwait(false);

        if (!request.Confirmed)
        {
            return new ReceiptRecoveryResult(false, false, "Receipt recovery requires explicit operator confirmation.", null, null, false);
        }

        var reason = request.Reason?.Trim() ?? string.Empty;
        if (reason.Length == 0)
        {
            return new ReceiptRecoveryResult(false, false, "A recovery reason is required.", null, null, false);
        }

        if (request.MessageId == Guid.Empty)
        {
            return new ReceiptRecoveryResult(false, false, "A valid outbox job identifier is required.", null, null, false);
        }

        if (string.IsNullOrWhiteSpace(request.TargetId))
        {
            return new ReceiptRecoveryResult(false, false, "An explicit printer selection is required.", null, null, false);
        }

        var gate = _recoveryLocks.GetOrAdd(request.MessageId, _ => new SemaphoreSlim(1, 1));
        if (!await gate.WaitAsync(0, cancellationToken).ConfigureAwait(false))
        {
            return new ReceiptRecoveryResult(false, true, "Recovery for this job is already in progress; duplicate suppressed.", null, null, false);
        }

        try
        {
            return await RecoverCoreAsync(request.MessageId, request.TargetId, reason, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<ReceiptRecoveryResult> RecoverCoreAsync(
        Guid messageId,
        string targetId,
        string reason,
        CancellationToken cancellationToken)
    {
        var message = await _outboxStore.GetMessageAsync(messageId, cancellationToken).ConfigureAwait(false);
        if (message == null)
        {
            return new ReceiptRecoveryResult(false, false, $"Outbox message {messageId} was not found.", null, null, false);
        }

        var statusBefore = message.Status.ToString();
        var inspection = FailedReceiptJobMapper.InspectPayload(message.Payload);
        var orderId = inspection.Snapshot?.OrderId ?? inspection.Payload?.OrderId ?? Guid.Empty;
        var orderNumber = inspection.Snapshot?.OrderNumber ?? inspection.Payload?.OrderNumber ?? string.Empty;

        if (!string.Equals(message.MessageType, OutboxMessageType.ReceiptPrint, StringComparison.OrdinalIgnoreCase))
        {
            return FailWithAudit(messageId, orderId, orderNumber, statusBefore, targetId, null, reason,
                $"Outbox message {messageId} is of type '{message.MessageType}', not a receipt print job.",
                duplicate: false);
        }

        if (message.Status is OutboxMessageStatus.Completed)
        {
            return FailWithAudit(messageId, orderId, orderNumber, statusBefore, targetId, null, reason,
                $"Duplicate recovery suppressed: outbox message {messageId} is already Completed.",
                duplicate: true);
        }

        if (message.Status is not (OutboxMessageStatus.DeadLetter or OutboxMessageStatus.Failed))
        {
            return FailWithAudit(messageId, orderId, orderNumber, statusBefore, targetId, null, reason,
                $"Only DeadLetter or Failed receipt jobs can be recovered; current status is {message.Status}.",
                duplicate: false);
        }

        var history = _auditStore.GetForJob(messageId);
        var priorOutput = history.FirstOrDefault(e => e.OutputProduced);
        if (priorOutput != null)
        {
            return FailWithAudit(messageId, orderId, orderNumber, statusBefore, targetId, priorOutput.TargetPrinterName, reason,
                $"Duplicate recovery suppressed: output was already produced for job {messageId} at {priorOutput.AttemptedAtUtc:O} ({priorOutput.OutputPath ?? priorOutput.TargetPrinterName}).",
                duplicate: true);
        }

        if (inspection.Snapshot == null || !inspection.PreviewAvailable)
        {
            return FailWithAudit(messageId, orderId, orderNumber, statusBefore, targetId, null, reason,
                inspection.PreviewError.Length > 0
                    ? inspection.PreviewError
                    : "Immutable receipt snapshot is missing or invalid; explicit recovery refused.",
                duplicate: false);
        }

        var snapshot = inspection.Snapshot;
        var printable = snapshot.ToPrintable();
        var priorReprints = _jobTracker?.GetReprintCount(snapshot.OrderId) ?? 0;
        var reprintCount = Math.Max(1, priorReprints + 1);

        if (string.Equals(targetId, SimulatedReceiptFilePrinter.TargetId, StringComparison.OrdinalIgnoreCase))
        {
            return await RecoverToQaSimulatedPrinterAsync(
                message, snapshot, printable, reason, reprintCount, statusBefore, cancellationToken).ConfigureAwait(false);
        }

        if (!Guid.TryParse(targetId, out var profileId) || profileId == Guid.Empty)
        {
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore, targetId, null, reason,
                $"Printer selection '{targetId}' is not a valid configured profile id or supported recovery target.",
                duplicate: false);
        }

        return await RecoverToConfiguredProfileAsync(
            message, snapshot, printable, profileId, reason, reprintCount, statusBefore, cancellationToken).ConfigureAwait(false);
    }

    private async Task<ReceiptRecoveryResult> RecoverToQaSimulatedPrinterAsync(
        OutboxMessage message,
        ReceiptSnapshot snapshot,
        PrintableReceiptData printable,
        string reason,
        int reprintCount,
        string statusBefore,
        CancellationToken cancellationToken)
    {
        var messageId = message.Id.Value;

        if (!_qaSimulatedSupported)
        {
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                SimulatedReceiptFilePrinter.TargetId, null, reason,
                "QA simulated file printer is only available in supported Debug QA builds; recovery failed closed.",
                duplicate: false);
        }

        var text = BuildRecoveryText(printable, reason, reprintCount, qaSimulated: true, PaperWidth.Width80mm, 42);
        var fileName = $"recovery_{messageId:N}.txt";
        var expectedPath = Path.Combine(_qaOutputDirectory, fileName);
        if (File.Exists(expectedPath))
        {
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                SimulatedReceiptFilePrinter.TargetId, SimulatedReceiptFilePrinter.DisplayName, reason,
                $"Duplicate recovery suppressed: recovery output file already exists at '{expectedPath}'.",
                duplicate: true);
        }

        string outputPath;
        try
        {
            outputPath = await SimulatedReceiptFilePrinter.WriteVerifiedAsync(_qaOutputDirectory, fileName, text, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogError(ex, "QA simulated receipt recovery output failed for job {JobId}", messageId);
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                SimulatedReceiptFilePrinter.TargetId, SimulatedReceiptFilePrinter.DisplayName, reason,
                $"QA simulated file printer failed: {ex.Message}", duplicate: false);
        }

        var (verified, verificationError) = await VerifyOutputFileAsync(outputPath, text, snapshot.OrderNumber, cancellationToken).ConfigureAwait(false);
        if (!verified)
        {
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                SimulatedReceiptFilePrinter.TargetId, SimulatedReceiptFilePrinter.DisplayName, reason,
                $"Receipt output verification failed: {verificationError}",
                duplicate: false, outputProduced: true, outputPath: outputPath, outputSha256: ComputeSha256(text));
        }

        return await CompleteAfterVerifiedOutputAsync(
            message, snapshot, "QaSimulatedFile", null, SimulatedReceiptFilePrinter.DisplayName,
            reason, reprintCount, statusBefore, outputPath, ComputeSha256(text), cancellationToken).ConfigureAwait(false);
    }

    private async Task<ReceiptRecoveryResult> RecoverToConfiguredProfileAsync(
        OutboxMessage message,
        ReceiptSnapshot snapshot,
        PrintableReceiptData printable,
        Guid profileId,
        string reason,
        int reprintCount,
        string statusBefore,
        CancellationToken cancellationToken)
    {
        var messageId = message.Id.Value;

        if (_configStore == null || _printerAdapter == null || _jobTracker == null || _queueProvider == null)
        {
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                profileId.ToString("D"), null, reason,
                "Configured printer recovery dependencies are unavailable; recovery failed closed.",
                duplicate: false);
        }

        var config = await _configStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        var profile = config.FindProfile(profileId);
        if (profile == null)
        {
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                profileId.ToString("D"), null, reason,
                $"Selected printer profile {profileId} was not found.", duplicate: false);
        }

        if (!profile.IsEnabled)
        {
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                profileId.ToString("D"), profile.ProfileName, reason,
                $"Selected printer profile '{profile.ProfileName}' is disabled.", duplicate: false);
        }

        if (!_queueProvider.IsPrinterInstalled(profile.SystemPrinterName))
        {
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                profileId.ToString("D"), profile.ProfileName, reason,
                $"Selected Windows print queue '{profile.SystemPrinterName}' is not installed or unavailable.",
                duplicate: false);
        }

        var existingJob = _jobTracker.GetJob(messageId);
        if (existingJob != null && existingJob.Status is PrinterJobStatus.Submitted or PrinterJobStatus.Confirmed or PrinterJobStatus.InFlight or PrinterJobStatus.Ambiguous)
        {
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                profileId.ToString("D"), profile.ProfileName, reason,
                $"Duplicate recovery suppressed: print job {messageId} is already tracked in state {existingJob.Status}.",
                duplicate: true);
        }

        PrinterHealthSnapshot health;
        try
        {
            health = await _printerAdapter.CheckHealthAsync(profile, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                profileId.ToString("D"), profile.ProfileName, reason,
                $"Selected printer health probe failed: {ex.Message}", duplicate: false);
        }

        if (health.HasFault)
        {
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                profileId.ToString("D"), profile.ProfileName, reason,
                $"Selected printer '{profile.SystemPrinterName}' is not ready: {health.Condition} - {health.StatusMessage}",
                duplicate: false);
        }

        var text = BuildRecoveryText(printable, reason, reprintCount, qaSimulated: false, profile.PaperWidth, profile.CharactersPerLine);
        if (!VerifyReprintPayloadText(text, snapshot.OrderNumber, out var textError))
        {
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                profileId.ToString("D"), profile.ProfileName, reason,
                $"Recovery payload verification failed before dispatch: {textError}", duplicate: false);
        }

        var job = PrinterJob.Create(
            "RecoveryReprintReceipt",
            profile.Id,
            profile.SystemPrinterName,
            text,
            organizationId: snapshot.OrganizationId,
            branchId: snapshot.BranchId,
            terminalId: snapshot.TerminalId,
            isReprint: true,
            reprintCount: reprintCount,
            reprintReason: reason,
            documentReference: snapshot.OrderNumber,
            jobId: messageId,
            documentId: snapshot.OrderId);

        _jobTracker.RecordJob(job);
        _jobTracker.MarkQueued(job.JobId);
        _jobTracker.MarkInFlight(job.JobId);

        PrintDispatchResult dispatchResult;
        try
        {
            dispatchResult = await _printerAdapter.DispatchAsync(profile, job, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _jobTracker.MarkFailed(job.JobId, ex.Message);
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                profileId.ToString("D"), profile.ProfileName, reason,
                $"Print dispatch failed: {ex.Message}", duplicate: false);
        }

        if (!dispatchResult.Success || dispatchResult.Status is not (PrinterJobStatus.Submitted or PrinterJobStatus.Confirmed))
        {
            var error = dispatchResult.ErrorMessage ?? $"Print dispatch failed with status {dispatchResult.Status}.";
            _jobTracker.MarkFailed(job.JobId, error);
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                profileId.ToString("D"), profile.ProfileName, reason,
                error, duplicate: false);
        }

        if (!string.IsNullOrWhiteSpace(dispatchResult.TargetQueueName) &&
            !string.Equals(dispatchResult.TargetQueueName, profile.SystemPrinterName, StringComparison.OrdinalIgnoreCase))
        {
            var error = $"Output verification failed: adapter reported queue '{dispatchResult.TargetQueueName}' instead of selected queue '{profile.SystemPrinterName}'.";
            _jobTracker.MarkAmbiguous(job.JobId, error);
            return FailWithAudit(messageId, snapshot.OrderId, snapshot.OrderNumber, statusBefore,
                profileId.ToString("D"), profile.ProfileName, reason,
                error, duplicate: false, outputProduced: true, outputPath: null, outputSha256: ComputeSha256(text));
        }

        if (dispatchResult.Status == PrinterJobStatus.Confirmed)
        {
            _jobTracker.MarkConfirmed(job.JobId);
        }
        else
        {
            _jobTracker.MarkSubmitted(job.JobId);
        }

        return await CompleteAfterVerifiedOutputAsync(
            message, snapshot, "ConfiguredProfile", profile.Id, profile.ProfileName,
            reason, reprintCount, statusBefore, outputPath: null, ComputeSha256(text), cancellationToken).ConfigureAwait(false);
    }

    private async Task<ReceiptRecoveryResult> CompleteAfterVerifiedOutputAsync(
        OutboxMessage message,
        ReceiptSnapshot snapshot,
        string targetKind,
        Guid? targetProfileId,
        string targetName,
        string reason,
        int reprintCount,
        string statusBefore,
        string? outputPath,
        string outputSha256,
        CancellationToken cancellationToken)
    {
        var messageId = message.Id.Value;
        var completedAt = DateTimeOffset.UtcNow;
        var outboxMarked = false;
        string finalMessage;
        string? errorMessage = null;

        try
        {
            await _outboxStore.MarkCompletedAsync(messageId, completedAt, cancellationToken).ConfigureAwait(false);
            outboxMarked = true;
            var location = outputPath != null ? $" at {outputPath}" : " (spooler accepted)";
            finalMessage = $"Recovered receipt reprint for {snapshot.OrderNumber} (job {messageId}) produced on '{targetName}'{location}. Outbox job marked Completed.";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogError(ex, "Receipt recovery output produced for job {JobId} but outbox status update failed", messageId);
            errorMessage = $"Receipt reprint output was produced on '{targetName}'" +
                           (outputPath != null ? $" at {outputPath}" : string.Empty) +
                           $", but durable outbox status update failed: {ex.Message}. Do not retry without investigating to avoid duplicates.";
            finalMessage = errorMessage;
        }

        AppendAudit(new ReceiptRecoveryAuditEntry
        {
            JobId = messageId,
            OrderId = snapshot.OrderId,
            OrderNumber = snapshot.OrderNumber,
            AttemptedAtUtc = DateTimeOffset.UtcNow,
            OperatorUserId = _currentSession?.UserId ?? Guid.Empty,
            OperatorDisplayName = _currentSession?.DisplayName ?? string.Empty,
            TargetKind = targetKind,
            TargetProfileId = targetProfileId,
            TargetPrinterName = targetName,
            Reason = reason,
            ReprintMarker = ReprintMarker,
            OutputProduced = true,
            OutputPath = outputPath,
            OutputSha256 = outputSha256,
            OutboxStatusBefore = statusBefore,
            OutboxStatusAfter = outboxMarked ? nameof(OutboxMessageStatus.Completed) : statusBefore,
            OutboxMarkedCompleted = outboxMarked,
            Succeeded = outboxMarked,
            IsDuplicate = false,
            ErrorMessage = errorMessage
        });

        return new ReceiptRecoveryResult(outboxMarked, false, finalMessage, targetName, outputPath, outboxMarked);
    }

    private ReceiptRecoveryResult FailWithAudit(
        Guid messageId,
        Guid orderId,
        string orderNumber,
        string statusBefore,
        string targetId,
        string? targetName,
        string reason,
        string error,
        bool duplicate,
        bool outputProduced = false,
        string? outputPath = null,
        string? outputSha256 = null)
    {
        _logger?.LogWarning("Receipt recovery refused/failed for job {JobId}: {Error}", messageId, error);

        Guid? profileId = Guid.TryParse(targetId, out var parsed) ? parsed : null;
        var targetKind = string.Equals(targetId, SimulatedReceiptFilePrinter.TargetId, StringComparison.OrdinalIgnoreCase)
            ? "QaSimulatedFile"
            : "ConfiguredProfile";

        AppendAudit(new ReceiptRecoveryAuditEntry
        {
            JobId = messageId,
            OrderId = orderId,
            OrderNumber = orderNumber,
            AttemptedAtUtc = DateTimeOffset.UtcNow,
            OperatorUserId = _currentSession?.UserId ?? Guid.Empty,
            OperatorDisplayName = _currentSession?.DisplayName ?? string.Empty,
            TargetKind = targetKind,
            TargetProfileId = profileId,
            TargetPrinterName = targetName ?? targetId,
            Reason = reason,
            ReprintMarker = ReprintMarker,
            OutputProduced = outputProduced,
            OutputPath = outputPath,
            OutputSha256 = outputSha256,
            OutboxStatusBefore = statusBefore,
            OutboxStatusAfter = statusBefore,
            OutboxMarkedCompleted = false,
            Succeeded = false,
            IsDuplicate = duplicate,
            ErrorMessage = error
        });

        return new ReceiptRecoveryResult(false, duplicate, error, targetName, outputPath, false);
    }

    private void AppendAudit(ReceiptRecoveryAuditEntry entry)
    {
        try
        {
            _auditStore.Add(entry);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to persist receipt recovery audit entry for job {JobId}", entry.JobId);
        }
    }

    private async Task EnsureAuthorizedAsync(string[] featureCandidates, string action, CancellationToken cancellationToken)
    {
        if (_currentSession == null || !_currentSession.IsAuthenticated || _currentSession.UserId is not { } userId)
        {
            throw new UnauthorizedAccessException($"Access Denied: You must be authenticated to {action}.");
        }

        IFeatureAuthorizationPolicy? policy = _featurePolicy;
        IServiceScope? scope = null;
        try
        {
            if (policy == null && _scopeFactory != null)
            {
                scope = _scopeFactory.CreateScope();
                policy = scope.ServiceProvider.GetService<IFeatureAuthorizationPolicy>();
            }

            if (policy == null)
            {
                throw new UnauthorizedAccessException($"Access Denied: Feature authorization policy is unavailable; '{action}' denied.");
            }

            foreach (var feature in featureCandidates)
            {
                bool allowed;
                try
                {
                    allowed = await policy.CanUseFeatureAsync(userId, feature, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    allowed = false;
                }

                if (allowed)
                {
                    return;
                }
            }

            throw new UnauthorizedAccessException(
                $"Access Denied: Missing permission 'feature.{RecoveryFeatureCode}' (or 'feature.printers.manage') required to {action}.");
        }
        finally
        {
            scope?.Dispose();
        }
    }

    private static string BuildRecoveryText(
        PrintableReceiptData data,
        string reason,
        int reprintCount,
        bool qaSimulated,
        PaperWidth paperWidth,
        int charactersPerLine)
    {
        var header = qaSimulated
            ? $"QA SIMULATION - {ReprintMarker} - NOT A FISCAL RECEIPT"
            : $"{ReprintMarker} - IMMUTABLE SNAPSHOT REPRODUCTION";

        var options = new ReceiptRenderOptions(
            PaperWidth: paperWidth,
            CharactersPerLine: charactersPerLine,
            IsReprint: true,
            ReprintCount: reprintCount,
            ReprintReason: reason,
            HeaderText: header);

        return ReceiptSnapshotFormatter.Format(data, options, instant => DateTimeDisplay.Format(instant)).FormattedText;
    }

    private static bool VerifyReprintPayloadText(string text, string orderNumber, out string? error)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            error = "Recovered receipt text is empty.";
            return false;
        }

        if (!text.Contains(ReprintMarker, StringComparison.OrdinalIgnoreCase))
        {
            error = $"Distinct reprint marker '{ReprintMarker}' is missing.";
            return false;
        }

        if (!text.Contains("REPRINT", StringComparison.OrdinalIgnoreCase))
        {
            error = "Reprint identification banner is missing.";
            return false;
        }

        if (!text.Contains(orderNumber, StringComparison.Ordinal))
        {
            error = $"Order number '{orderNumber}' is missing from recovered receipt output.";
            return false;
        }

        error = null;
        return true;
    }

    private static async Task<(bool Verified, string? Error)> VerifyOutputFileAsync(
        string path,
        string expectedText,
        string orderNumber,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return (false, "Output file does not exist.");
        }

        string actual;
        try
        {
            actual = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (false, $"Output file is not readable: {ex.Message}");
        }

        if (string.IsNullOrWhiteSpace(actual))
        {
            return (false, "Output file is empty.");
        }

        if (!string.Equals(actual, expectedText, StringComparison.Ordinal))
        {
            return (false, "Output file content does not match the expected reprint payload.");
        }

        if (!VerifyReprintPayloadText(actual, orderNumber, out var markerError))
        {
            return (false, markerError);
        }

        return (true, null);
    }

    private static string ComputeSha256(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
