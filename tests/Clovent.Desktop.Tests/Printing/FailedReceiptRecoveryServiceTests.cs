using System.Text.Json;
using Clovent.Desktop.Printing;
using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Printing;
using Clovent.Restaurant.Application.Outbox.Dtos;
using Clovent.Restaurant.Application.Printing;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Outbox;
using Xunit;

namespace Clovent.Desktop.Tests.Printing;

public sealed class FailedReceiptRecoveryServiceTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly string _auditDir;
    private readonly string _qaDir;
    private readonly FakeOutboxStore _outboxStore = new();
    private readonly FakeFeaturePolicy _policy = new();
    private readonly FakeCurrentSession _session = new();
    private readonly FakeConfigStore _configStore = new();
    private readonly FakeQueueProvider _queueProvider = new();
    private readonly FakePrinterAdapter _adapter = new();
    private readonly InMemoryPrinterJobTracker _tracker = new();

    private sealed class FakeOutboxStore : IReceiptRecoveryOutboxStore
    {
        public List<OutboxMessage> Messages { get; } = [];
        public int MarkCompletedCalls { get; private set; }
        public bool ThrowOnMarkCompleted { get; set; }

        public Task<IReadOnlyList<OutboxMessage>> GetFailedReceiptPrintMessagesAsync(int maxCount = 200, CancellationToken cancellationToken = default)
        {
            var result = Messages
                .Where(m => m.Status is OutboxMessageStatus.DeadLetter or OutboxMessageStatus.Failed)
                .Where(m => string.Equals(m.MessageType, OutboxMessageType.ReceiptPrint, StringComparison.OrdinalIgnoreCase))
                .Take(maxCount)
                .ToList();
            return Task.FromResult((IReadOnlyList<OutboxMessage>)result);
        }

        public Task<OutboxMessage?> GetMessageAsync(Guid messageId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Messages.FirstOrDefault(m => m.Id.Value == messageId));

        public Task MarkCompletedAsync(Guid messageId, DateTimeOffset completedAtUtc, CancellationToken cancellationToken = default)
        {
            MarkCompletedCalls++;
            if (ThrowOnMarkCompleted)
            {
                throw new InvalidOperationException("Simulated outbox persistence failure.");
            }

            var message = Messages.FirstOrDefault(m => m.Id.Value == messageId)
                ?? throw new InvalidOperationException("Outbox message not found.");
            message.MarkCompleted(completedAtUtc);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeFeaturePolicy : IFeatureAuthorizationPolicy
    {
        public HashSet<string> Allowed { get; } = new(StringComparer.OrdinalIgnoreCase);
        public bool ThrowOnCheck { get; set; }

        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default)
        {
            if (ThrowOnCheck)
            {
                throw new InvalidOperationException("Simulated authorization store outage.");
            }

            return Task.FromResult(Allowed.Contains(featureCode));
        }
    }

    private sealed class FakeCurrentSession : ICurrentSession
    {
        public bool IsAuthenticated { get; set; } = true;
        public Guid? UserId { get; set; } = Guid.NewGuid();
        public Guid? SessionId { get; set; } = Guid.NewGuid();
        public string? DisplayName { get; set; } = "Recovery Operator";
#pragma warning disable CS0067
        public event EventHandler? Changed;
#pragma warning restore CS0067
        public void SignIn(Guid userId, Guid sessionId, string displayName) { }
        public void SignOut() { }
    }

    private sealed class FakeConfigStore : IPrinterConfigurationStore
    {
        public PrinterConfiguration Configuration { get; set; } = new();
        public PrinterConfiguration GetConfiguration() => Configuration;
        public Task<PrinterConfiguration> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Configuration);
        public Task SaveAsync(PrinterConfiguration configuration, CancellationToken cancellationToken = default)
        {
            Configuration = configuration;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeQueueProvider : IWindowsPrinterQueueProvider
    {
        public List<WindowsPrinterInfo> Installed { get; } = [new("POS-Receipt", true, false, "Ready")];
        public IReadOnlyList<WindowsPrinterInfo> GetInstalledPrinters() => Installed;
        public bool IsPrinterInstalled(string printerName) =>
            Installed.Any(p => p.Name.Equals(printerName, StringComparison.OrdinalIgnoreCase));
        public string? GetDefaultPrinterName() => "POS-Receipt";
        public PrinterHardwareStatusInfo GetPrinterStatus(string printerName) =>
            new(printerName, IsPrinterInstalled(printerName), true, PrinterHardwareCondition.Normal, 0, "Ready");
    }

    private sealed class FakePrinterAdapter : IPrinterAdapter
    {
        public PrinterConnectionType SupportedConnection => PrinterConnectionType.WindowsDriver;
        public bool ShouldFail { get; set; }
        public int DispatchCount { get; private set; }
        public PrinterJob? LastDispatchedJob { get; private set; }
        public PrinterProfile? LastProfile { get; private set; }

        public Task<bool> IsAvailableAsync(PrinterProfile profile, CancellationToken cancellationToken = default) =>
            Task.FromResult(!ShouldFail);

        public Task<PrinterHealthSnapshot> CheckHealthAsync(PrinterProfile profile, CancellationToken cancellationToken = default) =>
            Task.FromResult(ShouldFail
                ? PrinterHealthSnapshot.Faulted(profile.SystemPrinterName, PrinterHardwareCondition.Offline, "Device unavailable", profile.Id)
                : PrinterHealthSnapshot.Healthy(profile.SystemPrinterName, profile.Id));

        public Task<PrintDispatchResult> DispatchAsync(PrinterProfile profile, PrinterJob job, CancellationToken cancellationToken = default)
        {
            DispatchCount++;
            LastDispatchedJob = job;
            LastProfile = profile;
            return Task.FromResult(ShouldFail
                ? PrintDispatchResult.Failed(profile.SystemPrinterName, "Device unavailable")
                : PrintDispatchResult.SpoolerAccepted(profile.SystemPrinterName));
        }
    }

    private sealed class FakeAuthorizationService : IAuthorizationService
    {
        public Task<IReadOnlyCollection<string>> GetPermissionCodesAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyCollection<string>)[]);

        public Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<bool> HasRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<bool> SatisfiesPolicyAsync(Guid userId, string policyName, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }

    private sealed class ManualOutboxMessage
    {
        public OutboxMessage Message { get; init; } = null!;
        public string OriginalPayload { get; init; } = string.Empty;
        public string OriginalSnapshotJson { get; init; } = string.Empty;
    }

    public FailedReceiptRecoveryServiceTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"cbos-recovery-test-{Guid.NewGuid():N}");
        _auditDir = Path.Combine(_tempRoot, "audit");
        _qaDir = Path.Combine(_tempRoot, "qa-output");
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempRoot)) Directory.Delete(_tempRoot, recursive: true);
        }
        catch { }
    }

    private static ReceiptSnapshot CreateSnapshot(string orderNumber = "ORD-95", Guid? terminalId = null)
    {
        return new ReceiptSnapshot(
            OrderId: Guid.NewGuid(),
            OrderNumber: orderNumber,
            DailySalesNumber: 95,
            OrderType: "DineIn",
            CompletedAtUtc: new DateTimeOffset(2026, 12, 20, 12, 30, 0, TimeSpan.Zero),
            Items:
            [
                new ReceiptSnapshotItem(
                    ProductVariantId: Guid.NewGuid(),
                    Sku: "SKU-95",
                    Name: "Recovery Test Item",
                    Quantity: 1m,
                    UnitPrice: 100m,
                    LineTotal: 100m,
                    Notes: null)
            ],
            Subtotal: 100m,
            TaxTotal: 0m,
            DiscountTotal: 0m,
            ServiceChargeTotal: 0m,
            GrandTotal: 100m,
            Balance: 0m,
            Payments: [new ReceiptSnapshotPayment(100m, "Cash")],
            CashierName: "Cashier 95",
            TerminalName: "TERM-95",
            CustomerNotes: null,
            OrganizationId: Guid.NewGuid(),
            BranchId: Guid.NewGuid(),
            TerminalId: terminalId);
    }

    private ManualOutboxMessage AddDeadLetterReceiptMessage(
        string orderNumber = "ORD-95",
        Guid? snapshotTerminalId = null,
        Guid? payloadTerminalId = null,
        int attempts = 5,
        string lastError = "No receipt printer profile assigned for terminal/scope; fail-closed routing.",
        ReceiptSnapshot? customSnapshot = null,
        bool corruptSnapshot = false,
        bool omitSnapshot = false)
    {
        var snapshot = customSnapshot ?? CreateSnapshot(orderNumber, snapshotTerminalId);
        var snapshotJson = omitSnapshot ? null : JsonSerializer.Serialize(snapshot);
        if (corruptSnapshot)
        {
            snapshotJson = "{ corrupted snapshot json !!!";
        }

        var payload = new ReceiptPrintPayload(
            OrderId: snapshot.OrderId,
            OrderNumber: orderNumber,
            ReceiptText: "Legacy preformatted fallback text",
            TargetPrinter: null,
            SnapshotJson: snapshotJson,
            OutboxMessageId: null,
            OrganizationId: snapshot.OrganizationId,
            BranchId: snapshot.BranchId,
            TerminalId: payloadTerminalId);

        var payloadJson = JsonSerializer.Serialize(payload);
        var message = OutboxMessage.Create(
            OutboxMessageType.ReceiptPrint,
            "Order",
            snapshot.OrderId.ToString("D"),
            Guid.NewGuid().ToString("D"),
            payloadJson,
            idempotencyKey: $"receipt-{snapshot.OrderId:D}");

        var now = new DateTimeOffset(2026, 12, 20, 12, 31, 0, TimeSpan.Zero);
        for (var i = 0; i < attempts; i++)
        {
            message.MarkProcessing(now.AddMinutes(i));
            if (i < attempts - 1)
            {
                message.ScheduleRetry($"transient failure {i + 1}");
            }
        }

        message.MarkDeadLetter(lastError);
        _outboxStore.Messages.Add(message);

        return new ManualOutboxMessage
        {
            Message = message,
            OriginalPayload = message.Payload,
            OriginalSnapshotJson = snapshotJson ?? string.Empty
        };
    }

    private FailedReceiptRecoveryService CreateService(bool? qaSupportedOverride = null, ReceiptRecoveryAuditStore? auditStore = null)
    {
        return new FailedReceiptRecoveryService(
            _outboxStore,
            featurePolicy: _policy,
            currentSession: _session,
            configStore: _configStore,
            printerAdapter: _adapter,
            jobTracker: _tracker,
            queueProvider: _queueProvider,
            auditStore: auditStore,
            auditDirectory: _auditDir,
            qaOutputDirectory: _qaDir,
            qaSimulatedSupportedOverride: qaSupportedOverride);
    }

    private void GrantManage() => _policy.Allowed.Add("printers.manage");
    private void GrantRecovery() => _policy.Allowed.Add("receiptrecovery.recover");

    [Fact]
    public async Task GetFailedReceiptJobsAsync_MapsPreviewAndHistory_WithoutWritesOrAutoPrint()
    {
        // Arrange
        var seeded = AddDeadLetterReceiptMessage(orderNumber: "ORD-95", snapshotTerminalId: null, payloadTerminalId: null, attempts: 5);
        var jobId = seeded.Message.Id.Value;
        var auditStore = new ReceiptRecoveryAuditStore(_auditDir);
        auditStore.Add(new ReceiptRecoveryAuditEntry
        {
            JobId = jobId,
            OrderId = Guid.Empty,
            OrderNumber = "ORD-95",
            AttemptedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-5),
            OperatorUserId = Guid.NewGuid(),
            OperatorDisplayName = "Prior Operator",
            TargetKind = "QaSimulatedFile",
            TargetPrinterName = SimulatedReceiptFilePrinter.DisplayName,
            Reason = "prior refusal",
            ErrorMessage = "Simulated permission denial."
        });
        GrantManage();
        var service = CreateService(qaSupportedOverride: false);

        // Act
        var jobs = await service.GetFailedReceiptJobsAsync();

        // Assert
        var record = Assert.Single(jobs);
        Assert.Equal(jobId, record.MessageId);
        Assert.Equal("ORD-95", record.OrderNumber);
        Assert.Equal("DeadLetter", record.OutboxStatus);
        Assert.Equal(5, record.AttemptCount);
        Assert.Contains("fail-closed", record.LastError, StringComparison.OrdinalIgnoreCase);
        Assert.Null(record.SnapshotTerminalId);
        Assert.Null(record.PayloadTerminalId);
        Assert.True(record.PreviewAvailable);
        Assert.Contains("ORD-95", record.OriginalReceiptPreview);
        Assert.Contains("Recovery Test Item", record.OriginalReceiptPreview);
        Assert.Contains("ORIGINAL RECEIPT SNAPSHOT PREVIEW", record.OriginalReceiptPreview);
        Assert.Equal(seeded.OriginalSnapshotJson, record.SnapshotJson);
        Assert.Equal(1, record.RecoveryAttemptCount);
        Assert.False(record.AlreadyRecovered);
        Assert.Single(record.RecoveryHistory);

        // No automatic routing / printing / completion / snapshot rewrite.
        Assert.Equal(0, _adapter.DispatchCount);
        Assert.Equal(0, _outboxStore.MarkCompletedCalls);
        Assert.Equal(OutboxMessageStatus.DeadLetter, seeded.Message.Status);
        Assert.Equal(seeded.OriginalPayload, seeded.Message.Payload);
        Assert.False(Directory.Exists(_qaDir));
    }

    [Fact]
    public async Task AutomaticReceiptPrint_WithNullTerminalAndNoReceiptProfile_RemainsFailClosed()
    {
        // No configured printer profiles at all: the automatic outbox path must not route a
        // NULL-terminal snapshot to QA or to any implicit printer.
        _configStore.Configuration = new PrinterConfiguration();
        var management = new PrinterManagementService(
            _queueProvider,
            _configStore,
            new PrinterRouter(_configStore),
            _tracker,
            _adapter,
            new FakeAuthorizationService(),
            new FakeCurrentSession());
        var automatic = new DesktopReceiptPrintService(management);

        var snapshot = CreateSnapshot(orderNumber: "ORD-95", terminalId: null);
        var payload = new ReceiptPrintPayload(
            OrderId: snapshot.OrderId,
            OrderNumber: snapshot.OrderNumber,
            ReceiptText: "fallback",
            SnapshotJson: JsonSerializer.Serialize(snapshot),
            TerminalId: null);

        var result = await automatic.PrintReceiptAsync(payload);

        Assert.Equal(ReceiptPrintStatus.PrintFailed, result.Status);
        Assert.Equal(0, _adapter.DispatchCount);
        Assert.False(Directory.Exists(_qaDir));
    }

    [Fact]
    public async Task Inspector_RefusesLegacyAndCorruptSnapshotsWithClearDiagnostics()
    {
        var legacy = FailedReceiptJobMapper.InspectPayload(JsonSerializer.Serialize(new ReceiptPrintPayload(
            Guid.NewGuid(), "ORD-LEGACY", "fallback text", SnapshotJson: null)));
        Assert.False(legacy.PreviewAvailable);
        Assert.Contains("SnapshotJson", legacy.PreviewError, StringComparison.OrdinalIgnoreCase);

        var corrupt = FailedReceiptJobMapper.InspectPayload(JsonSerializer.Serialize(new ReceiptPrintPayload(
            Guid.NewGuid(), "ORD-CORRUPT", "fallback text", SnapshotJson: "{ invalid json")));
        Assert.False(corrupt.PreviewAvailable);
        Assert.Contains("corrupted", corrupt.PreviewError, StringComparison.OrdinalIgnoreCase);

        var empty = FailedReceiptJobMapper.InspectPayload(null);
        Assert.False(empty.PreviewAvailable);
        Assert.Contains("empty", empty.PreviewError, StringComparison.OrdinalIgnoreCase);

        await Task.CompletedTask;
    }

    [Fact]
    public async Task RecoverAsync_FailsClosed_WhenUnauthenticatedOrDeniedOrPolicyErrors()
    {
        var seeded = AddDeadLetterReceiptMessage();
        var jobId = seeded.Message.Id.Value;
        var service = CreateService(qaSupportedOverride: true);
        var request = new ReceiptRecoveryRequest(jobId, SimulatedReceiptFilePrinter.TargetId, "operator reason", Confirmed: true);

        // Unauthenticated: listing and recovery both denied fail-closed.
        _session.IsAuthenticated = false;
        _session.UserId = null;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetFailedReceiptJobsAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.RecoverAsync(request));

        // Authenticated but policy grants no relevant feature.
        _session.IsAuthenticated = true;
        _session.UserId = Guid.NewGuid();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetFailedReceiptJobsAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.RecoverAsync(request));

        // Policy outage fails closed instead of leaking raw exception or allowing.
        _policy.ThrowOnCheck = true;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetFailedReceiptJobsAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.RecoverAsync(request));

        // Denied attempts produced no output, no completion, and never mutated the job.
        Assert.Equal(0, _adapter.DispatchCount);
        Assert.Equal(0, _outboxStore.MarkCompletedCalls);
        Assert.Equal(OutboxMessageStatus.DeadLetter, seeded.Message.Status);
        Assert.Equal(seeded.OriginalPayload, seeded.Message.Payload);
        Assert.False(Directory.Exists(_qaDir));
        Assert.Empty(new ReceiptRecoveryAuditStore(_auditDir).GetAll());
    }

    [Fact]
    public async Task RecoverAsync_RequiresExplicitConfirmationAndReason()
    {
        var seeded = AddDeadLetterReceiptMessage();
        var jobId = seeded.Message.Id.Value;
        GrantRecovery();
        var service = CreateService(qaSupportedOverride: true);

        var unconfirmed = await service.RecoverAsync(new ReceiptRecoveryRequest(
            jobId, SimulatedReceiptFilePrinter.TargetId, "valid reason", Confirmed: false));
        Assert.False(unconfirmed.Succeeded);
        Assert.False(unconfirmed.OutboxMarkedCompleted);
        Assert.Contains("confirmation", unconfirmed.Message, StringComparison.OrdinalIgnoreCase);

        var noReason = await service.RecoverAsync(new ReceiptRecoveryRequest(
            jobId, SimulatedReceiptFilePrinter.TargetId, "   ", Confirmed: true));
        Assert.False(noReason.Succeeded);
        Assert.Contains("reason", noReason.Message, StringComparison.OrdinalIgnoreCase);

        var noTarget = await service.RecoverAsync(new ReceiptRecoveryRequest(
            jobId, " ", "valid reason", Confirmed: true));
        Assert.False(noTarget.Succeeded);
        Assert.Contains("printer", noTarget.Message, StringComparison.OrdinalIgnoreCase);

        Assert.Equal(0, _outboxStore.MarkCompletedCalls);
        Assert.Equal(OutboxMessageStatus.DeadLetter, seeded.Message.Status);
        Assert.False(Directory.Exists(_qaDir));
    }

    [Fact]
    public async Task GetAvailableTargetsAsync_ListsEnabledProfilesAndGatesQaSimulatedTarget()
    {
        var enabled = new PrinterProfile
        {
            Id = Guid.NewGuid(),
            ProfileName = "Front POS 80mm",
            SystemPrinterName = "POS-Receipt",
            Role = PrinterRole.Receipt,
            ConnectionType = PrinterConnectionType.WindowsDriver,
            PaperWidth = PaperWidth.Width80mm,
            IsEnabled = true
        };
        var disabled = new PrinterProfile
        {
            Id = Guid.NewGuid(),
            ProfileName = "Disabled Printer",
            SystemPrinterName = "POS-Offline",
            Role = PrinterRole.Receipt,
            IsEnabled = false
        };
        _configStore.Configuration = new PrinterConfiguration { Profiles = [enabled, disabled] };
        GrantManage();

        var supported = CreateService(qaSupportedOverride: true);
        var supportedTargets = await supported.GetAvailableTargetsAsync();
        Assert.Contains(supportedTargets, t => !t.IsQaSimulatedFilePrinter && t.ProfileId == enabled.Id && t.TargetId == enabled.Id.ToString("D"));
        Assert.DoesNotContain(supportedTargets, t => t.ProfileId == disabled.Id);
        Assert.Contains(supportedTargets, t => t.IsQaSimulatedFilePrinter && t.TargetId == SimulatedReceiptFilePrinter.TargetId);

        var unsupported = CreateService(qaSupportedOverride: false);
        var unsupportedTargets = await unsupported.GetAvailableTargetsAsync();
        Assert.DoesNotContain(unsupportedTargets, t => t.IsQaSimulatedFilePrinter);
        Assert.Contains(unsupportedTargets, t => t.ProfileId == enabled.Id);
    }

    [Fact]
    public async Task RecoverAsync_ToQaSimulatedFile_Unsupported_FailsClosedWithoutOutputOrStatusChange()
    {
        var seeded = AddDeadLetterReceiptMessage();
        var jobId = seeded.Message.Id.Value;
        GrantManage();
        var service = CreateService(qaSupportedOverride: false);

        var result = await service.RecoverAsync(new ReceiptRecoveryRequest(
            jobId, SimulatedReceiptFilePrinter.TargetId, "QA printer must be gated", Confirmed: true));

        Assert.False(result.Succeeded);
        Assert.False(result.IsDuplicate);
        Assert.Contains("Debug QA", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, _outboxStore.MarkCompletedCalls);
        Assert.Equal(OutboxMessageStatus.DeadLetter, seeded.Message.Status);
        Assert.False(Directory.Exists(_qaDir));

        var audit = Assert.Single(new ReceiptRecoveryAuditStore(_auditDir).GetAll());
        Assert.False(audit.OutputProduced);
        Assert.False(audit.OutboxMarkedCompleted);
        Assert.Equal("DeadLetter", audit.OutboxStatusBefore);
        Assert.Equal("DeadLetter", audit.OutboxStatusAfter);
    }

    [Fact]
    public async Task RecoverAsync_ToConfiguredProfile_IsExplicitAndNeverGloballyRoutesNullTerminal()
    {
        var seeded = AddDeadLetterReceiptMessage(orderNumber: "ORD-95", snapshotTerminalId: null, payloadTerminalId: null);
        var jobId = seeded.Message.Id.Value;
        var profile = new PrinterProfile
        {
            Id = Guid.NewGuid(),
            ProfileName = "Front POS 80mm",
            SystemPrinterName = "POS-Receipt",
            Role = PrinterRole.Receipt,
            ConnectionType = PrinterConnectionType.WindowsDriver,
            PaperWidth = PaperWidth.Width80mm,
            CharactersPerLine = 42,
            IsEnabled = true
        };
        _configStore.Configuration = new PrinterConfiguration { Profiles = [profile] };
        GrantManage();
        var service = CreateService(qaSupportedOverride: false);
        var reason = "ORD-95 explicit recovery after printer profile assignment";

        var result = await service.RecoverAsync(new ReceiptRecoveryRequest(
            jobId, profile.Id.ToString("D"), reason, Confirmed: true));

        Assert.True(result.Succeeded, result.Message);
        Assert.Equal(1, _adapter.DispatchCount);
        Assert.Equal(profile.Id, _adapter.LastProfile?.Id);
        var job = Assert.IsType<PrinterJob>(_adapter.LastDispatchedJob);
        Assert.Equal(jobId, job.JobId);
        Assert.Equal("RecoveryReprintReceipt", job.DocumentType);
        Assert.True(job.IsReprint);
        Assert.Equal(reason, job.ReprintReason);
        Assert.Equal("ORD-95", job.DocumentReference);
        Assert.Contains(FailedReceiptRecoveryService.ReprintMarker, job.PayloadText);
        Assert.Contains("ORD-95", job.PayloadText);
        Assert.Contains(reason, job.PayloadText);
        Assert.Contains("Recovery Test Item", job.PayloadText);
        Assert.Null(job.TerminalId);

        Assert.Equal(OutboxMessageStatus.Completed, seeded.Message.Status);
        Assert.Equal(seeded.OriginalPayload, seeded.Message.Payload);
        Assert.Equal(1, _outboxStore.MarkCompletedCalls);
        var tracked = _tracker.GetJob(jobId);
        Assert.NotNull(tracked);
        Assert.True(tracked!.Status is PrinterJobStatus.Submitted or PrinterJobStatus.Confirmed);
        Assert.True(tracked.IsReprint);

        // Duplicate recovery of the same job id is suppressed.
        var duplicate = await service.RecoverAsync(new ReceiptRecoveryRequest(
            jobId, profile.Id.ToString("D"), reason, Confirmed: true));
        Assert.False(duplicate.Succeeded);
        Assert.True(duplicate.IsDuplicate);
        Assert.Equal(1, _adapter.DispatchCount);
        Assert.Equal(1, _outboxStore.MarkCompletedCalls);

        var auditEntries = new ReceiptRecoveryAuditStore(_auditDir).GetForJob(jobId);
        Assert.Contains(auditEntries, a => a.Succeeded && a.OutputProduced && a.OutboxMarkedCompleted);
        Assert.Contains(auditEntries, a => a.IsDuplicate && !a.Succeeded);
    }

    [Fact]
    public async Task RecoverAsync_ConfiguredProfileDispatchFailure_DoesNotCompleteOutbox()
    {
        var seeded = AddDeadLetterReceiptMessage(orderNumber: "ORD-95", snapshotTerminalId: null);
        var jobId = seeded.Message.Id.Value;
        var profile = new PrinterProfile
        {
            Id = Guid.NewGuid(),
            ProfileName = "Front POS 80mm",
            SystemPrinterName = "POS-Receipt",
            Role = PrinterRole.Receipt,
            IsEnabled = true
        };
        _configStore.Configuration = new PrinterConfiguration { Profiles = [profile] };
        _adapter.ShouldFail = true;
        GrantManage();
        var service = CreateService(qaSupportedOverride: false);

        var result = await service.RecoverAsync(new ReceiptRecoveryRequest(
            jobId, profile.Id.ToString("D"), "dispatch failure test", Confirmed: true));

        Assert.False(result.Succeeded);
        Assert.Equal(0, _adapter.DispatchCount);
        Assert.Equal(0, _outboxStore.MarkCompletedCalls);
        Assert.Equal(OutboxMessageStatus.DeadLetter, seeded.Message.Status);
        var audit = Assert.Single(new ReceiptRecoveryAuditStore(_auditDir).GetForJob(jobId));
        Assert.False(audit.OutputProduced);
        Assert.False(audit.OutboxMarkedCompleted);
    }

    [Fact]
    public async Task RecoverAsync_CorruptSnapshot_RefusesRecoveryAndPreservesJob()
    {
        var seeded = AddDeadLetterReceiptMessage(orderNumber: "ORD-95", corruptSnapshot: true);
        var jobId = seeded.Message.Id.Value;
        GrantManage();
        var service = CreateService(qaSupportedOverride: true);

        var result = await service.RecoverAsync(new ReceiptRecoveryRequest(
            jobId, SimulatedReceiptFilePrinter.TargetId, "corrupt snapshot test", Confirmed: true));

        Assert.False(result.Succeeded);
        Assert.Contains("corrupted", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, _outboxStore.MarkCompletedCalls);
        Assert.Equal(OutboxMessageStatus.DeadLetter, seeded.Message.Status);
        Assert.Equal(seeded.OriginalPayload, seeded.Message.Payload);
        Assert.False(Directory.Exists(_qaDir));
    }

    [Fact]
    public async Task RecoverAsync_WhenOutboxCompletionFails_OutputProducedBlocksCrossInstanceDuplicate()
    {
        var seeded = AddDeadLetterReceiptMessage(orderNumber: "ORD-95", snapshotTerminalId: null);
        var jobId = seeded.Message.Id.Value;
        GrantManage();
        _outboxStore.ThrowOnMarkCompleted = true;
        var service1 = CreateService(qaSupportedOverride: true);

        var first = await service1.RecoverAsync(new ReceiptRecoveryRequest(
            jobId, SimulatedReceiptFilePrinter.TargetId, "completion failure test", Confirmed: true));

        Assert.False(first.Succeeded);
        Assert.False(first.OutboxMarkedCompleted);
        Assert.False(string.IsNullOrWhiteSpace(first.OutputPath));
        Assert.True(File.Exists(first.OutputPath));
        Assert.Equal(OutboxMessageStatus.DeadLetter, seeded.Message.Status);

        var firstAudit = Assert.Single(new ReceiptRecoveryAuditStore(_auditDir).GetForJob(jobId));
        Assert.True(firstAudit.OutputProduced);
        Assert.False(firstAudit.OutboxMarkedCompleted);
        Assert.False(firstAudit.Succeeded);

        // A fresh service instance with the same durable audit trail must not duplicate output.
        _outboxStore.ThrowOnMarkCompleted = false;
        var service2 = CreateService(qaSupportedOverride: true, auditStore: new ReceiptRecoveryAuditStore(_auditDir));
        var second = await service2.RecoverAsync(new ReceiptRecoveryRequest(
            jobId, SimulatedReceiptFilePrinter.TargetId, "cross-instance duplicate test", Confirmed: true));

        Assert.False(second.Succeeded);
        Assert.True(second.IsDuplicate);
        Assert.Equal(OutboxMessageStatus.DeadLetter, seeded.Message.Status);
        Assert.Equal(1, _outboxStore.MarkCompletedCalls);
        var files = Directory.GetFiles(_qaDir);
        Assert.Single(files);
    }

#if DEBUG
    [Fact]
    public async Task RecoverAsync_ToQaSimulatedFile_WritesVerifiedNonInteractiveReprintAndCompletesOutbox()
    {
        Assert.True(SimulatedReceiptFilePrinter.IsSupported, "Debug build must support the non-interactive QA file printer.");
        var seeded = AddDeadLetterReceiptMessage(orderNumber: "ORD-95", snapshotTerminalId: null, payloadTerminalId: null);
        var jobId = seeded.Message.Id.Value;
        GrantRecovery();
        var service = CreateService();
        const string reason = "ORD-95 failed receipt recovery via QA simulated file printer";

        var result = await service.RecoverAsync(new ReceiptRecoveryRequest(
            jobId, SimulatedReceiptFilePrinter.TargetId, reason, Confirmed: true));

        Assert.True(result.Succeeded, result.Message);
        Assert.False(result.IsDuplicate);
        Assert.True(result.OutboxMarkedCompleted);
        Assert.Equal(SimulatedReceiptFilePrinter.DisplayName, result.TargetName);
        Assert.False(string.IsNullOrWhiteSpace(result.OutputPath));
        Assert.True(File.Exists(result.OutputPath));
        Assert.StartsWith(_qaDir, result.OutputPath, StringComparison.OrdinalIgnoreCase);

        var output = await File.ReadAllTextAsync(result.OutputPath!);
        Assert.False(string.IsNullOrWhiteSpace(output));
        Assert.Contains(FailedReceiptRecoveryService.ReprintMarker, output);
        Assert.Contains("QA SIMULATION", output);
        Assert.Contains("NOT A FISCAL RECEIPT", output);
        Assert.Contains("ORD-95", output);
        Assert.Contains("Recovery Test Item", output);
        Assert.Contains(reason, output);

        // Durable status update only after verified output; original Payload/SnapshotJson untouched.
        Assert.Equal(OutboxMessageStatus.Completed, seeded.Message.Status);
        Assert.Equal(seeded.OriginalPayload, seeded.Message.Payload);
        Assert.Equal(1, _outboxStore.MarkCompletedCalls);
        Assert.Equal(seeded.OriginalSnapshotJson, JsonSerializer.Deserialize<ReceiptPrintPayload>(seeded.Message.Payload)!.SnapshotJson);

        var audit = Assert.Single(new ReceiptRecoveryAuditStore(_auditDir).GetForJob(jobId));
        Assert.True(audit.Succeeded);
        Assert.True(audit.OutputProduced);
        Assert.True(audit.OutboxMarkedCompleted);
        Assert.Equal(result.OutputPath, audit.OutputPath);
        Assert.Equal(FailedReceiptRecoveryService.ReprintMarker, audit.ReprintMarker);
        Assert.Equal(reason, audit.Reason);
        Assert.Equal("DeadLetter", audit.OutboxStatusBefore);
        Assert.Equal("Completed", audit.OutboxStatusAfter);
        Assert.Equal(_session.UserId, audit.OperatorUserId);
        Assert.False(string.IsNullOrWhiteSpace(audit.OutputSha256));

        // Second attempt is a duplicate and produces no additional file.
        var duplicate = await service.RecoverAsync(new ReceiptRecoveryRequest(
            jobId, SimulatedReceiptFilePrinter.TargetId, reason, Confirmed: true));
        Assert.False(duplicate.Succeeded);
        Assert.True(duplicate.IsDuplicate);
        Assert.Single(Directory.GetFiles(_qaDir));
        Assert.Equal(1, _outboxStore.MarkCompletedCalls);
    }

    [Fact]
    public async Task ControlRefresh_WithRecoveryService_DoesNotAutoPrintNullTerminalDeadLetterJob()
    {
        var seeded = AddDeadLetterReceiptMessage(orderNumber: "ORD-95", snapshotTerminalId: null);
        GrantManage();
        var service = CreateService(qaSupportedOverride: true);

        using var control = new PrinterHardwareHealthControl(null, recoveryService: service);
        await control.RefreshAllDataAsync();

        Assert.Equal(0, _adapter.DispatchCount);
        Assert.Equal(0, _outboxStore.MarkCompletedCalls);
        Assert.Equal(OutboxMessageStatus.DeadLetter, seeded.Message.Status);
        Assert.Equal(seeded.OriginalPayload, seeded.Message.Payload);
        Assert.False(Directory.Exists(_qaDir));
    }
#endif
}
