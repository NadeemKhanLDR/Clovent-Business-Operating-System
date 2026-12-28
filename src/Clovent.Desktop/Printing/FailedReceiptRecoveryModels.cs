using System.Text.Json;
using Clovent.Desktop.Forms.Base;
using Clovent.Platform.Printing;
using Clovent.Restaurant.Application.Outbox.Dtos;
using Clovent.Restaurant.Application.Printing;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Outbox;

namespace Clovent.Desktop.Printing;

/// <summary>Explicit printer target the operator can select for receipt recovery.</summary>
public sealed record ReceiptRecoveryTarget(
    string TargetId,
    string DisplayName,
    string? SystemPrinterName,
    Guid? ProfileId,
    bool IsQaSimulatedFilePrinter)
{
    /// <inheritdoc/>
    public override string ToString() => DisplayName;
}

/// <summary>Explicit recovery request captured from the Back Office confirmation flow.</summary>
public sealed record ReceiptRecoveryRequest(
    Guid MessageId,
    string TargetId,
    string Reason,
    bool Confirmed);

/// <summary>Outcome of an explicit failed-receipt recovery attempt.</summary>
public sealed record ReceiptRecoveryResult(
    bool Succeeded,
    bool IsDuplicate,
    string Message,
    string? TargetName,
    string? OutputPath,
    bool OutboxMarkedCompleted);

/// <summary>Durable audit record of a single receipt recovery attempt (successful or failed).</summary>
public sealed class ReceiptRecoveryAuditEntry
{
    /// <summary>Unique audit entry identifier.</summary>
    public Guid AuditId { get; init; } = Guid.NewGuid();

    /// <summary>Outbox receipt print job identifier.</summary>
    public Guid JobId { get; init; }

    /// <summary>Order identifier from the immutable snapshot.</summary>
    public Guid OrderId { get; init; }

    /// <summary>Human-readable order number.</summary>
    public string OrderNumber { get; init; } = string.Empty;

    /// <summary>UTC timestamp when the recovery attempt executed.</summary>
    public DateTimeOffset AttemptedAtUtc { get; init; }

    /// <summary>Authenticated operator user identifier.</summary>
    public Guid OperatorUserId { get; init; }

    /// <summary>Authenticated operator display name.</summary>
    public string OperatorDisplayName { get; init; } = string.Empty;

    /// <summary>Selected target kind: ConfiguredProfile or QaSimulatedFile.</summary>
    public string TargetKind { get; init; } = string.Empty;

    /// <summary>Selected printer profile identifier when applicable.</summary>
    public Guid? TargetProfileId { get; init; }

    /// <summary>Display name of the selected printer target.</summary>
    public string TargetPrinterName { get; init; } = string.Empty;

    /// <summary>Operator-supplied recovery justification.</summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>Distinct reprint marker applied to the recovered receipt output.</summary>
    public string ReprintMarker { get; init; } = FailedReceiptRecoveryService.ReprintMarker;

    /// <summary>Whether physical spooler output or a simulated file was actually produced.</summary>
    public bool OutputProduced { get; init; }

    /// <summary>Simulated QA output file path when output was written to disk.</summary>
    public string? OutputPath { get; init; }

    /// <summary>SHA-256 of the recovered reprint payload text.</summary>
    public string? OutputSha256 { get; init; }

    /// <summary>Outbox status observed before the recovery attempt.</summary>
    public string OutboxStatusBefore { get; init; } = string.Empty;

    /// <summary>Outbox status observed after the recovery attempt.</summary>
    public string OutboxStatusAfter { get; init; } = string.Empty;

    /// <summary>Whether the outbox job was durably marked Completed after verified output.</summary>
    public bool OutboxMarkedCompleted { get; init; }

    /// <summary>Whether the attempt succeeded end-to-end.</summary>
    public bool Succeeded { get; init; }

    /// <summary>Whether the attempt was rejected as a duplicate.</summary>
    public bool IsDuplicate { get; init; }

    /// <summary>Failure diagnostic, if any.</summary>
    public string? ErrorMessage { get; init; }
}

/// <summary>Parsed inspection of an outbox ReceiptPrint payload with immutable snapshot preview.</summary>
public sealed class ReceiptRecoveryPayloadInspection
{
    /// <summary>Deserialized payload when valid.</summary>
    public ReceiptPrintPayload? Payload { get; init; }

    /// <summary>Original immutable SnapshotJson text exactly as stored on the payload.</summary>
    public string? SnapshotJson { get; init; }

    /// <summary>Deserialized immutable snapshot when structurally valid.</summary>
    public ReceiptSnapshot? Snapshot { get; init; }

    /// <summary>Original receipt preview text derived from the immutable snapshot.</summary>
    public string OriginalReceiptPreview { get; init; } = string.Empty;

    /// <summary>Whether the original receipt preview is available for display and reprint.</summary>
    public bool PreviewAvailable { get; init; }

    /// <summary>Diagnostic explaining why the preview/recovery is unavailable.</summary>
    public string PreviewError { get; init; } = string.Empty;
}

/// <summary>Display model for a failed or dead-letter receipt print outbox job.</summary>
public sealed class FailedReceiptJobRecord
{
    /// <summary>Outbox message identifier (also the print job idempotency key).</summary>
    public Guid MessageId { get; init; }

    /// <summary>Order identifier extracted from the immutable snapshot/payload.</summary>
    public Guid OrderId { get; init; }

    /// <summary>Order number extracted from the immutable snapshot/payload.</summary>
    public string OrderNumber { get; init; } = string.Empty;

    /// <summary>Outbox lifecycle status.</summary>
    public string OutboxStatus { get; init; } = string.Empty;

    /// <summary>Number of automatic processing attempts recorded by the outbox.</summary>
    public int AttemptCount { get; init; }

    /// <summary>UTC timestamp when the outbox message was created.</summary>
    public DateTimeOffset CreatedAtUtc { get; init; }

    /// <summary>UTC timestamp of the most recent automatic/retry attempt.</summary>
    public DateTimeOffset? LastAttemptAtUtc { get; init; }

    /// <summary>Last error recorded by the outbox worker.</summary>
    public string? LastError { get; init; }

    /// <summary>Original immutable SnapshotJson preserved verbatim (never rewritten).</summary>
    public string? SnapshotJson { get; init; }

    /// <summary>Terminal id recorded inside the immutable snapshot (null for ORD-95).</summary>
    public Guid? SnapshotTerminalId { get; init; }

    /// <summary>Terminal id supplied on the payload envelope.</summary>
    public Guid? PayloadTerminalId { get; init; }

    /// <summary>Target printer hint supplied on the payload envelope, if any.</summary>
    public string? PayloadTargetPrinter { get; init; }

    /// <summary>Original receipt preview generated from the immutable snapshot.</summary>
    public string OriginalReceiptPreview { get; init; } = string.Empty;

    /// <summary>Whether the original receipt preview is available.</summary>
    public bool PreviewAvailable { get; init; }

    /// <summary>Reason the preview/recovery is unavailable, if any.</summary>
    public string PreviewError { get; init; } = string.Empty;

    /// <summary>Quarantine retry count when a matching quarantined job exists.</summary>
    public int QuarantineRetryCount { get; init; }

    /// <summary>Quarantine last retry error when a matching quarantined job exists.</summary>
    public string? QuarantineLastRetryError { get; init; }

    /// <summary>UTC timestamp when a matching quarantined job was buffered.</summary>
    public DateTimeOffset? QuarantinedAtUtc { get; init; }

    /// <summary>Count of explicit recovery attempts recorded in the durable audit trail.</summary>
    public int RecoveryAttemptCount { get; init; }

    /// <summary>Whether output was already produced for this job id.</summary>
    public bool AlreadyRecovered { get; init; }

    /// <summary>Durable audit history entries for this job.</summary>
    public IReadOnlyList<ReceiptRecoveryAuditEntry> RecoveryHistory { get; init; } = [];
}

/// <summary>
/// Pure inspection helpers mapping persisted outbox payloads and immutable snapshots
/// into recovery preview and display models. Performs zero persistence writes.
/// </summary>
public static class FailedReceiptJobMapper
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Inspects raw ReceiptPrint outbox payload JSON, preserving SnapshotJson verbatim
    /// and rendering a read-only preview from the immutable snapshot when valid.
    /// </summary>
    public static ReceiptRecoveryPayloadInspection InspectPayload(string? payloadJson)
    {
        if (string.IsNullOrWhiteSpace(payloadJson))
        {
            return new ReceiptRecoveryPayloadInspection
            {
                PreviewError = "Outbox payload is empty; immutable receipt snapshot cannot be inspected."
            };
        }

        ReceiptPrintPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<ReceiptPrintPayload>(payloadJson, JsonOptions);
        }
        catch (Exception ex)
        {
            return new ReceiptRecoveryPayloadInspection
            {
                PreviewError = $"Outbox payload JSON is invalid: {ex.Message}"
            };
        }

        if (payload == null)
        {
            return new ReceiptRecoveryPayloadInspection
            {
                PreviewError = "Outbox payload deserialized to null."
            };
        }

        if (string.IsNullOrWhiteSpace(payload.SnapshotJson))
        {
            return new ReceiptRecoveryPayloadInspection
            {
                Payload = payload,
                PreviewError = "Legacy receipt payload has no immutable SnapshotJson; explicit recovery refused."
            };
        }

        ReceiptSnapshot? snapshot;
        try
        {
            snapshot = JsonSerializer.Deserialize<ReceiptSnapshot>(payload.SnapshotJson, JsonOptions);
        }
        catch (Exception ex)
        {
            return new ReceiptRecoveryPayloadInspection
            {
                Payload = payload,
                SnapshotJson = payload.SnapshotJson,
                PreviewError = $"Immutable receipt snapshot JSON is corrupted: {ex.Message}"
            };
        }

        if (snapshot == null)
        {
            return new ReceiptRecoveryPayloadInspection
            {
                Payload = payload,
                SnapshotJson = payload.SnapshotJson,
                PreviewError = "Immutable receipt snapshot deserialized to null."
            };
        }

        if (!snapshot.IsValid(out var validationError))
        {
            return new ReceiptRecoveryPayloadInspection
            {
                Payload = payload,
                SnapshotJson = payload.SnapshotJson,
                Snapshot = snapshot,
                PreviewError = $"Immutable receipt snapshot is structurally invalid: {validationError}"
            };
        }

        string preview;
        try
        {
            preview = FormatPreview(snapshot);
        }
        catch (Exception ex)
        {
            return new ReceiptRecoveryPayloadInspection
            {
                Payload = payload,
                SnapshotJson = payload.SnapshotJson,
                Snapshot = snapshot,
                PreviewError = $"Immutable receipt snapshot preview failed: {ex.Message}"
            };
        }

        return new ReceiptRecoveryPayloadInspection
        {
            Payload = payload,
            SnapshotJson = payload.SnapshotJson,
            Snapshot = snapshot,
            OriginalReceiptPreview = preview,
            PreviewAvailable = true
        };
    }

    /// <summary>Maps an outbox message plus optional quarantine and audit history into a recovery display record.</summary>
    public static FailedReceiptJobRecord Map(
        OutboxMessage message,
        QuarantinedPrintJob? quarantined = null,
        IReadOnlyList<ReceiptRecoveryAuditEntry>? recoveryHistory = null)
    {
        ArgumentNullException.ThrowIfNull(message);

        var inspection = InspectPayload(message.Payload);
        var history = (recoveryHistory ?? [])
            .OrderByDescending(e => e.AttemptedAtUtc)
            .ToList();
        var orderId = inspection.Snapshot?.OrderId ?? inspection.Payload?.OrderId ?? Guid.Empty;
        var orderNumber = inspection.Snapshot?.OrderNumber ?? inspection.Payload?.OrderNumber ?? string.Empty;

        return new FailedReceiptJobRecord
        {
            MessageId = message.Id.Value,
            OrderId = orderId,
            OrderNumber = orderNumber,
            OutboxStatus = message.Status.ToString(),
            AttemptCount = message.AttemptCount,
            CreatedAtUtc = message.CreatedAtUtc,
            LastAttemptAtUtc = message.LastAttemptAtUtc,
            LastError = message.LastError,
            SnapshotJson = inspection.SnapshotJson ?? inspection.Payload?.SnapshotJson,
            SnapshotTerminalId = inspection.Snapshot?.TerminalId,
            PayloadTerminalId = inspection.Payload?.TerminalId,
            PayloadTargetPrinter = inspection.Payload?.TargetPrinter,
            OriginalReceiptPreview = inspection.OriginalReceiptPreview,
            PreviewAvailable = inspection.PreviewAvailable,
            PreviewError = inspection.PreviewError,
            QuarantineRetryCount = quarantined?.RetryCount ?? 0,
            QuarantineLastRetryError = quarantined?.LastRetryError,
            QuarantinedAtUtc = quarantined?.QuarantinedAtUtc,
            RecoveryAttemptCount = history.Count,
            AlreadyRecovered = history.Any(e => e.OutputProduced),
            RecoveryHistory = history
        };
    }

    private static string FormatPreview(ReceiptSnapshot snapshot)
    {
        var printable = snapshot.ToPrintable();
        var options = new ReceiptRenderOptions(
            PaperWidth: PaperWidth.Width80mm,
            CharactersPerLine: 42,
            IsReprint: false,
            HeaderText: "ORIGINAL RECEIPT SNAPSHOT PREVIEW (NOT PRINTED)");
        return ReceiptSnapshotFormatter.Format(printable, options, instant => DateTimeDisplay.Format(instant)).FormattedText;
    }
}
