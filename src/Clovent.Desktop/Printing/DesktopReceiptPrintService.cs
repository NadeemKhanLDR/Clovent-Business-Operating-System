using System.Text.Json;
using Clovent.Platform.Printing;
using Clovent.Restaurant.Application.Outbox.Dtos;
using Clovent.Restaurant.Application.Printing;
using Clovent.Restaurant.Orders;
using Microsoft.Extensions.Logging;

namespace Clovent.Desktop.Printing;

/// <summary>
/// Production desktop implementation of <see cref="IReceiptPrintService"/> that bridges
/// background Transactional Outbox receipt printing to physical or spooler hardware via <see cref="PrinterManagementService"/>.
/// Defines the single owner of automatic receipt dispatch upon order completion.
/// </summary>
public sealed class DesktopReceiptPrintService : IReceiptPrintService
{
    private readonly PrinterManagementService _printerManagementService;
    private readonly ILogger<DesktopReceiptPrintService>? _logger;
    private volatile bool _isSimulatingOutage;
#if DEBUG && CBOS_QA_DEBUG
    private readonly Sessions.ICurrentSession? _session;
    private static readonly DateTime StartedUtc = GetStartedUtc();

    private static DateTime GetStartedUtc()
    {
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        return process.StartTime.ToUniversalTime();
    }
#endif

    /// <summary>Initializes a new instance of <see cref="DesktopReceiptPrintService"/>.</summary>
    public DesktopReceiptPrintService(
        PrinterManagementService printerManagementService,
        ILogger<DesktopReceiptPrintService>? logger = null
#if DEBUG && CBOS_QA_DEBUG
        , Sessions.ICurrentSession? session = null
#endif
        )
    {
        _printerManagementService = printerManagementService ?? throw new ArgumentNullException(nameof(printerManagementService));
        _logger = logger;
#if DEBUG && CBOS_QA_DEBUG
        _session = session;
#endif
    }

    /// <inheritdoc/>
    public void SetSimulatedOutage(bool isOutage) => _isSimulatingOutage = isOutage;

    /// <inheritdoc/>
    public async Task<ReceiptPrintResult> PrintReceiptAsync(ReceiptPrintPayload payload, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(payload);

        if (_isSimulatingOutage)
        {
            throw new InvalidOperationException("POS Receipt Printer is offline or communication timed out (Paper out / Port unreachable).");
        }

        PrintDispatchResult dispatchResult;
        var jobId = payload.OutboxMessageId ?? payload.OrderId;

        // 1. If durable snapshot is available in payload, route and format via dynamic template
        if (!string.IsNullOrWhiteSpace(payload.SnapshotJson))
        {
            ReceiptSnapshot? snapshot;
            try
            {
                snapshot = JsonSerializer.Deserialize<ReceiptSnapshot>(payload.SnapshotJson);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Receipt snapshot for order {OrderNumber} is corrupted. Refusing fallback text print.", payload.OrderNumber);
                return new ReceiptPrintResult(ReceiptPrintStatus.PrintFailed, null, $"Receipt snapshot for order {payload.OrderNumber} is corrupted: {ex.Message}. Fallback printing rejected.");
            }

            if (snapshot == null)
            {
                _logger?.LogError("Receipt snapshot for order {OrderNumber} is empty or null after deserialization. Refusing fallback text print.", payload.OrderNumber);
                return new ReceiptPrintResult(ReceiptPrintStatus.PrintFailed, null, $"Receipt snapshot for order {payload.OrderNumber} is invalid. Fallback printing rejected.");
            }

            if (!snapshot.IsValid(out var validationError))
            {
                _logger?.LogError("Receipt snapshot for order {OrderNumber} is structurally invalid: {Error}. Refusing fallback text print.", payload.OrderNumber, validationError);
                return new ReceiptPrintResult(ReceiptPrintStatus.PrintFailed, null, $"Receipt snapshot for order {payload.OrderNumber} is structurally invalid: {validationError}. Fallback printing rejected.");
            }

            // Sale ownership from immutable snapshot takes precedence over arbitrary caller-supplied scopes
            var effectiveOrgId = snapshot.OrganizationId ?? payload.OrganizationId;
            var effectiveBranchId = snapshot.BranchId ?? payload.BranchId;
            var effectiveTerminalId = snapshot.TerminalId ?? payload.TerminalId;

            var printableData = snapshot.ToPrintable();
#if DEBUG && CBOS_QA_DEBUG
            if (_session is Sessions.CurrentSession { IsQaSession: true } &&
                Guid.TryParse(Environment.GetEnvironmentVariable("CBOS_QA_FILE_PRINTER_TERMINAL"), out var terminal) &&
                terminal != Guid.Empty && effectiveTerminalId == terminal &&
                snapshot.OrderId == payload.OrderId && snapshot.CompletedAtUtc >= StartedUtc)
            {
                var text = ReceiptSnapshotFormatter.Format(printableData,
                    new ReceiptRenderOptions(HeaderText: "QA SIMULATION - NOT A FISCAL RECEIPT"), instant => Clovent.Desktop.Forms.Base.DateTimeDisplay.Format(instant)).FormattedText;
                var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Clovent", "QA-Receipts", terminal.ToString("N"));
                await QaFilePrinter.WriteAsync(folder, jobId, text, cancellationToken).ConfigureAwait(false);
                _logger?.LogInformation("QA file printer saved simulated receipt {JobId}.", jobId);
                return new ReceiptPrintResult(ReceiptPrintStatus.Printed, "QA file printer", null);
            }
#endif
            dispatchResult = await _printerManagementService.DispatchReceiptAsync(
                printableData,
                organizationId: effectiveOrgId,
                branchId: effectiveBranchId,
                terminalId: effectiveTerminalId,
                isReprint: false,
                reprintCount: 1,
                reprintReason: null,
                jobId: jobId,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            return MapResult(dispatchResult);
        }

        // 2. Missing legacy snapshot: only genuine legacy orders without snapshot JSON fall back to pre-formatted text payload
        if (string.IsNullOrWhiteSpace(payload.ReceiptText))
        {
            _logger?.LogError("Legacy receipt payload for order {OrderNumber} has empty pre-formatted text.", payload.OrderNumber);
            return new ReceiptPrintResult(ReceiptPrintStatus.PrintFailed, null, $"Legacy receipt for order {payload.OrderNumber} has empty receipt text. Cannot print.");
        }

        dispatchResult = await _printerManagementService.DispatchTextAsync(
            payload.ReceiptText,
            documentType: "CustomerReceipt",
            documentReference: payload.OrderNumber,
            organizationId: payload.OrganizationId,
            branchId: payload.BranchId,
            terminalId: payload.TerminalId,
            isReprint: false,
            reprintCount: 1,
            reprintReason: null,
            jobId: jobId,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return MapResult(dispatchResult);
    }

    private static ReceiptPrintResult MapResult(PrintDispatchResult result)
    {
        if (result.Success)
        {
            return new ReceiptPrintResult(ReceiptPrintStatus.Printed, result.TargetQueueName ?? "Default POS Printer", null);
        }

        return new ReceiptPrintResult(ReceiptPrintStatus.PrintFailed, result.TargetQueueName, result.ErrorMessage);
    }
}
