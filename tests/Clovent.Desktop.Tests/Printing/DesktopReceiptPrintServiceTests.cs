using System.Text.Json;
using Clovent.Desktop.Printing;
using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Printing;
using Clovent.Restaurant.Application.Outbox.Dtos;
using Clovent.Restaurant.Application.Printing;
using Clovent.Restaurant.Orders;
using Xunit;

namespace Clovent.Desktop.Tests.Printing;

public class DesktopReceiptPrintServiceTests : IDisposable
{
    private readonly string _tempConfigFile;
    private readonly FakeQueueProvider _queueProvider = new();
    private readonly FakePrinterAdapter _adapter = new();
    private readonly FakeCurrentSession _session = new();
    private readonly FakeAuthorizationService _auth = new();
    private readonly WindowsPrinterConfigurationStore _configStore;
    private readonly PrinterRouter _router;
    private readonly InMemoryPrinterJobTracker _tracker = new();
    private readonly PrinterManagementService _managementService;
    private readonly DesktopReceiptPrintService _receiptPrintService;

    private sealed class FakeQueueProvider : IWindowsPrinterQueueProvider
    {
        public List<WindowsPrinterInfo> Installed { get; } = [new("POS-Receipt", true, false, "Ready")];
        public IReadOnlyList<WindowsPrinterInfo> GetInstalledPrinters() => Installed;
        public bool IsPrinterInstalled(string printerName) => Installed.Any(p => p.Name.Equals(printerName, StringComparison.OrdinalIgnoreCase));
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

        public Task<bool> IsAvailableAsync(PrinterProfile profile, CancellationToken cancellationToken = default) =>
            Task.FromResult(!ShouldFail);

        public Task<PrinterHealthSnapshot> CheckHealthAsync(PrinterProfile profile, CancellationToken cancellationToken = default) =>
            Task.FromResult(ShouldFail
                ? PrinterHealthSnapshot.Faulted(profile.SystemPrinterName ?? "TestPrinter", PrinterHardwareCondition.Offline, "Device unavailable", profile.Id)
                : PrinterHealthSnapshot.Healthy(profile.SystemPrinterName ?? "TestPrinter", profile.Id));

        public Task<PrintDispatchResult> DispatchAsync(PrinterProfile profile, PrinterJob job, CancellationToken cancellationToken = default)
        {
            DispatchCount++;
            LastDispatchedJob = job;

            if (ShouldFail)
            {
                return Task.FromResult(PrintDispatchResult.Failed(profile.SystemPrinterName, "Device unavailable"));
            }

            return Task.FromResult(PrintDispatchResult.SpoolerAccepted(profile.SystemPrinterName));
        }
    }

    private sealed class FakeCurrentSession : ICurrentSession
    {
        public bool IsAuthenticated { get; set; } = true;
        public Guid? UserId { get; set; } = Guid.NewGuid();
        public Guid? SessionId { get; set; } = Guid.NewGuid();
        public string? DisplayName { get; set; } = "Cashier Operator";
#pragma warning disable CS0067
        public event EventHandler? Changed;
#pragma warning restore CS0067
        public void SignIn(Guid userId, Guid sessionId, string displayName) { }
        public void SignOut() { }
    }

    private sealed class FakeAuthorizationService : IAuthorizationService
    {
        public HashSet<string> GrantedPermissions { get; } = new(StringComparer.OrdinalIgnoreCase)
        {
            "feature.printers.manage",
            "feature.printers.test",
            "feature.printers.view"
        };

        public Task<IReadOnlyCollection<string>> GetPermissionCodesAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyCollection<string>)GrantedPermissions.ToList());

        public Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(GrantedPermissions.Contains(permissionCode));

        public Task<bool> HasRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<bool> SatisfiesPolicyAsync(Guid userId, string policyName, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }

    public DesktopReceiptPrintServiceTests()
    {
        _tempConfigFile = Path.Combine(Path.GetTempPath(), $"receipt-test-{Guid.NewGuid():N}.json");
        _configStore = new WindowsPrinterConfigurationStore(_tempConfigFile);

        var profile = new PrinterProfile
        {
            Id = Guid.NewGuid(),
            ProfileName = "Front POS 80mm",
            SystemPrinterName = "POS-Receipt",
            ConnectionType = PrinterConnectionType.WindowsDriver,
            PaperWidth = PaperWidth.Width80mm,
            Role = PrinterRole.Receipt,
            IsEnabled = true
        };

        var config = new PrinterConfiguration
        {
            Profiles = [profile],
            DefaultReceiptProfileId = profile.Id
        };
        _configStore.SaveAsync(config).GetAwaiter().GetResult();

        _router = new PrinterRouter(_configStore);

        _managementService = new PrinterManagementService(
            _queueProvider,
            _configStore,
            _router,
            _tracker,
            _adapter,
            _auth,
            _session);

        _receiptPrintService = new DesktopReceiptPrintService(_managementService);
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(_tempConfigFile)) File.Delete(_tempConfigFile);
        }
        catch { }
    }

    [Fact]
    public async Task PrintReceiptAsync_WithValidSnapshotJson_DispatchesStructuredReceiptSuccessfully()
    {
        // Arrange
        var snapshot = new ReceiptSnapshot(
            OrderId: Guid.NewGuid(),
            OrderNumber: "ORD-2026-001",
            DailySalesNumber: 1,
            OrderType: "DineIn",
            CompletedAtUtc: DateTimeOffset.UtcNow,
            Items:
            [
                new ReceiptSnapshotItem(
                    ProductVariantId: Guid.NewGuid(),
                    Sku: "SKU-001",
                    Name: "Biryani Special",
                    Quantity: 2m,
                    UnitPrice: 500m,
                    LineTotal: 1000m,
                    Notes: null)
            ],
            Subtotal: 1000m,
            TaxTotal: 160m,
            DiscountTotal: 0m,
            ServiceChargeTotal: 0m,
            GrandTotal: 1160m,
            Balance: 0m,
            Payments:
            [
                new ReceiptSnapshotPayment(1160m, "Cash")
            ],
            CashierName: "Cashier 1",
            TerminalName: "TERM-01",
            CustomerNotes: null);

        var snapshotJson = JsonSerializer.Serialize(snapshot);
        var payload = new ReceiptPrintPayload(
            OrderId: Guid.NewGuid(),
            OrderNumber: "ORD-2026-001",
            ReceiptText: "Plain fallback text",
            SnapshotJson: snapshotJson);

        // Act
        var result = await _receiptPrintService.PrintReceiptAsync(payload);

        // Assert
        Assert.Equal(ReceiptPrintStatus.Printed, result.Status);
        Assert.Equal("POS-Receipt", result.PrinterName);
        Assert.Equal(1, _adapter.DispatchCount);
        Assert.NotNull(_adapter.LastDispatchedJob);
        Assert.Contains("ORD-2026-001", _adapter.LastDispatchedJob.PayloadText);
    }

    [Fact]
    public async Task PrintReceiptAsync_WithCorruptSnapshotJson_RejectsFallbackAndReturnsPrintFailed()
    {
        // Arrange
        var payload = new ReceiptPrintPayload(
            OrderId: Guid.NewGuid(),
            OrderNumber: "ORD-CORRUPT-002",
            ReceiptText: "=== FALLBACK TEXT RECEIPT ===",
            SnapshotJson: "{ malformed json content !!! }");

        // Act
        var result = await _receiptPrintService.PrintReceiptAsync(payload);

        // Assert: Corruption must not silently become successful fallback printing
        Assert.Equal(ReceiptPrintStatus.PrintFailed, result.Status);
        Assert.Contains("corrupted", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, _adapter.DispatchCount);
    }

    [Fact]
    public async Task PrintReceiptAsync_WithNullSnapshotJson_DispatchesReceiptTextDirectly()
    {
        // Arrange
        var payload = new ReceiptPrintPayload(
            OrderId: Guid.NewGuid(),
            OrderNumber: "ORD-LEGACY-003",
            ReceiptText: "=== LEGACY PAYLOAD TEXT ===",
            SnapshotJson: null);

        // Act
        var result = await _receiptPrintService.PrintReceiptAsync(payload);

        // Assert
        Assert.Equal(ReceiptPrintStatus.Printed, result.Status);
        Assert.Equal("POS-Receipt", result.PrinterName);
        Assert.Equal(1, _adapter.DispatchCount);
        Assert.NotNull(_adapter.LastDispatchedJob);
        Assert.Equal("=== LEGACY PAYLOAD TEXT ===", _adapter.LastDispatchedJob.PayloadText);
    }

    [Fact]
    public async Task PrintReceiptAsync_WhenSimulatingOutage_ThrowsInvalidOperationException()
    {
        // Arrange
        _receiptPrintService.SetSimulatedOutage(true);
        var payload = new ReceiptPrintPayload(
            OrderId: Guid.NewGuid(),
            OrderNumber: "ORD-OUTAGE-004",
            ReceiptText: "Outage text",
            SnapshotJson: null);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _receiptPrintService.PrintReceiptAsync(payload));
        Assert.Equal(0, _adapter.DispatchCount);
    }

    [Fact]
    public async Task PrintReceiptAsync_WhenPrinterAdapterFails_ReturnsPrintFailedStatus()
    {
        // Arrange
        _adapter.ShouldFail = true;
        var payload = new ReceiptPrintPayload(
            OrderId: Guid.NewGuid(),
            OrderNumber: "ORD-FAIL-005",
            ReceiptText: "Failure test text",
            SnapshotJson: null);

        // Act
        var result = await _receiptPrintService.PrintReceiptAsync(payload);

        // Assert
        Assert.Equal(ReceiptPrintStatus.PrintFailed, result.Status);
        Assert.Equal("POS-Receipt", result.PrinterName);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
    }

    [Fact]
    public async Task PrintReceiptAsync_PassesStableOutboxMessageIdAsJobIdAndCapturedContext()
    {
        // Arrange
        var outboxMessageId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var terminalId = Guid.NewGuid();

        var payload = new ReceiptPrintPayload(
            OrderId: Guid.NewGuid(),
            OrderNumber: "ORD-CONTEXT-006",
            ReceiptText: "=== CONTEXT TEST ===",
            SnapshotJson: null,
            OutboxMessageId: outboxMessageId,
            OrganizationId: orgId,
            BranchId: branchId,
            TerminalId: terminalId);

        // Act
        var result = await _receiptPrintService.PrintReceiptAsync(payload);

        // Assert
        Assert.Equal(ReceiptPrintStatus.Printed, result.Status);
        Assert.Equal(1, _adapter.DispatchCount);
        Assert.NotNull(_adapter.LastDispatchedJob);
        Assert.Equal(outboxMessageId, _adapter.LastDispatchedJob.JobId);
        Assert.Equal(orgId, _adapter.LastDispatchedJob.OrganizationId);
        Assert.Equal(branchId, _adapter.LastDispatchedJob.BranchId);
        Assert.Equal(terminalId, _adapter.LastDispatchedJob.TerminalId);
    }

    [Fact]
    public async Task PrintReceiptAsync_WithStructurallyInvalidSnapshot_RejectsFallbackAndReturnsPrintFailed()
    {
        // Arrange: Valid JSON syntax, but structurally invalid (empty order number and no items)
        var invalidSnapshot = new ReceiptSnapshot(
            OrderId: Guid.NewGuid(),
            OrderNumber: "", // empty!
            DailySalesNumber: null,
            OrderType: "TakeAway",
            CompletedAtUtc: DateTimeOffset.UtcNow,
            Items: [], // no items!
            Subtotal: 0m,
            TaxTotal: 0m,
            DiscountTotal: 0m,
            ServiceChargeTotal: 0m,
            GrandTotal: 0m,
            Balance: 0m,
            Payments: [],
            CashierName: null,
            TerminalName: null,
            CustomerNotes: null);

        var payload = new ReceiptPrintPayload(
            OrderId: Guid.NewGuid(),
            OrderNumber: "ORD-INVALID-007",
            ReceiptText: "=== FALLBACK TEXT THAT MUST BE REJECTED ===",
            SnapshotJson: JsonSerializer.Serialize(invalidSnapshot));

        // Act
        var result = await _receiptPrintService.PrintReceiptAsync(payload);

        // Assert: Structurally invalid snapshot must not fall back to text printing
        Assert.Equal(ReceiptPrintStatus.PrintFailed, result.Status);
        Assert.Contains("structurally invalid", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, _adapter.DispatchCount);
    }

    [Fact]
    public async Task PrintReceiptAsync_WithEmptyLegacyText_ReturnsPrintFailed()
    {
        // Arrange: Legacy payload with null snapshot and whitespace-only receipt text
        var payload = new ReceiptPrintPayload(
            OrderId: Guid.NewGuid(),
            OrderNumber: "ORD-EMPTY-008",
            ReceiptText: "   ",
            SnapshotJson: null);

        // Act
        var result = await _receiptPrintService.PrintReceiptAsync(payload);

        // Assert
        Assert.Equal(ReceiptPrintStatus.PrintFailed, result.Status);
        Assert.Contains("empty", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, _adapter.DispatchCount);
    }

    [Fact]
    public async Task PrintReceiptAsync_SnapshotScopePrecedenceOverCallerPayload_UsesSnapshotOwnership()
    {
        // Arrange: Snapshot has frozen sale-time scope
        var snapshotOrg = Guid.NewGuid();
        var snapshotBranch = Guid.NewGuid();
        var snapshotTerminal = Guid.NewGuid();

        var callerOrg = Guid.NewGuid();
        var callerBranch = Guid.NewGuid();
        var callerTerminal = Guid.NewGuid();

        var snapshot = new ReceiptSnapshot(
            OrderId: Guid.NewGuid(),
            OrderNumber: "ORD-SCOPE-009",
            DailySalesNumber: 5,
            OrderType: "DineIn",
            CompletedAtUtc: DateTimeOffset.UtcNow,
            Items: [new ReceiptSnapshotItem(Guid.NewGuid(), "SKU-1", "Item", 1m, 100m, 100m, null)],
            Subtotal: 100m, TaxTotal: 0m, DiscountTotal: 0m, ServiceChargeTotal: 0m, GrandTotal: 100m, Balance: 0m,
            Payments: [new ReceiptSnapshotPayment(100m, "Cash")],
            CashierName: "Cashier",
            TerminalName: "TERM-1",
            CustomerNotes: null,
            OrganizationId: snapshotOrg,
            BranchId: snapshotBranch,
            TerminalId: snapshotTerminal);

        var payload = new ReceiptPrintPayload(
            OrderId: snapshot.OrderId,
            OrderNumber: snapshot.OrderNumber,
            ReceiptText: "Fallback text",
            SnapshotJson: JsonSerializer.Serialize(snapshot),
            OrganizationId: callerOrg,
            BranchId: callerBranch,
            TerminalId: callerTerminal);

        // Act
        var result = await _receiptPrintService.PrintReceiptAsync(payload);

        // Assert: Immutable snapshot ownership takes precedence over caller-supplied scopes
        Assert.Equal(ReceiptPrintStatus.Printed, result.Status);
        Assert.Equal(1, _adapter.DispatchCount);
        Assert.NotNull(_adapter.LastDispatchedJob);
        Assert.Equal(snapshotOrg, _adapter.LastDispatchedJob.OrganizationId);
        Assert.Equal(snapshotBranch, _adapter.LastDispatchedJob.BranchId);
        Assert.Equal(snapshotTerminal, _adapter.LastDispatchedJob.TerminalId);
    }

    [Fact]
    public async Task PrintReceiptAsync_WithNullTerminalIdAndNoReceiptProfile_RefusesToGuessPrinterAndPreservesSnapshot()
    {
        // Arrange: Mirrors ORD-95 where SnapshotJson.TerminalId is NULL and no 'Receipt' profile exists
        var emptyConfigFile = Path.Combine(Path.GetTempPath(), $"empty-receipt-null-terminal-{Guid.NewGuid():N}.json");
        var emptyStore = new WindowsPrinterConfigurationStore(emptyConfigFile);
        await emptyStore.SaveAsync(new PrinterConfiguration());
        var emptyRouter = new PrinterRouter(emptyStore);
        var management = new PrinterManagementService(_queueProvider, emptyStore, emptyRouter, _tracker, _adapter, _auth, _session);
        var service = new DesktopReceiptPrintService(management);

        var orderId = Guid.NewGuid();
        var outboxMessageId = Guid.NewGuid();
        var snapshot = new ReceiptSnapshot(
            OrderId: orderId,
            OrderNumber: "ORD-95-NULL-TERM",
            DailySalesNumber: 95,
            OrderType: "DineIn",
            CompletedAtUtc: DateTimeOffset.UtcNow.AddDays(-2),
            Items: [new ReceiptSnapshotItem(Guid.NewGuid(), "SKU-95", "Recovery Combo", 1m, 750m, 750m, null)],
            Subtotal: 750m,
            TaxTotal: 120m,
            DiscountTotal: 0m,
            ServiceChargeTotal: 0m,
            GrandTotal: 870m,
            Balance: 0m,
            Payments: [new ReceiptSnapshotPayment(870m, "Cash")],
            CashierName: "Cashier",
            TerminalName: null,
            CustomerNotes: null,
            TerminalId: null);

        var originalSnapshotJson = JsonSerializer.Serialize(snapshot);
        var payload = new ReceiptPrintPayload(
            OrderId: orderId,
            OrderNumber: snapshot.OrderNumber,
            ReceiptText: "Fallback text that must not be printed",
            SnapshotJson: originalSnapshotJson,
            OutboxMessageId: outboxMessageId,
            TerminalId: null);

        try
        {
            // Act: Repeated automatic dispatch attempts
            var first = await service.PrintReceiptAsync(payload);
            var second = await service.PrintReceiptAsync(payload);

            // Assert: Refuses to guess a physical printer and prevents duplicate output
            Assert.Equal(ReceiptPrintStatus.PrintFailed, first.Status);
            Assert.Contains("No printer profiles configured for role 'Receipt'", first.ErrorMessage, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(ReceiptPrintStatus.PrintFailed, second.Status);
            Assert.Contains("No printer profiles configured for role 'Receipt'", second.ErrorMessage, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(0, _adapter.DispatchCount);
            Assert.Null(_adapter.LastDispatchedJob);

            // Assert: Immutable snapshot payload is untouched and still has TerminalId == null
            Assert.Equal(originalSnapshotJson, payload.SnapshotJson);
            var deserialized = JsonSerializer.Deserialize<ReceiptSnapshot>(payload.SnapshotJson!);
            Assert.NotNull(deserialized);
            Assert.Null(deserialized.TerminalId);
            Assert.Equal(870m, deserialized.GrandTotal);
        }
        finally
        {
            if (File.Exists(emptyConfigFile)) File.Delete(emptyConfigFile);
        }
    }

#if DEBUG
    [Fact]
    public async Task PrintReceiptAsync_QaSessionWithNullTerminalId_RefusesToGuessQaTerminalOrPrinter()
    {
        // Arrange: Active QA session with CBOS_QA_FILE_PRINTER_TERMINAL set, but snapshot & payload TerminalId are NULL
        var emptyConfigFile = Path.Combine(Path.GetTempPath(), $"empty-receipt-qa-null-terminal-{Guid.NewGuid():N}.json");
        var emptyStore = new WindowsPrinterConfigurationStore(emptyConfigFile);
        await emptyStore.SaveAsync(new PrinterConfiguration());
        var emptyRouter = new PrinterRouter(emptyStore);
        var management = new PrinterManagementService(_queueProvider, emptyStore, emptyRouter, _tracker, _adapter, _auth, _session);

        var qaSession = new CurrentSession();
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        qaSession.SignIn(userId, sessionId, "QA Cashier");
        qaSession.QaSessionId = sessionId;

        var service = new DesktopReceiptPrintService(management, session: qaSession);

        var configuredQaTerminalId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var outboxMessageId = Guid.NewGuid();

        var snapshot = new ReceiptSnapshot(
            OrderId: orderId,
            OrderNumber: "ORD-95-QA-NULL-TERM",
            DailySalesNumber: 95,
            OrderType: "DineIn",
            CompletedAtUtc: DateTimeOffset.UtcNow.AddDays(-2),
            Items: [new ReceiptSnapshotItem(Guid.NewGuid(), "SKU-95", "Recovery Combo", 1m, 750m, 750m, null)],
            Subtotal: 750m,
            TaxTotal: 120m,
            DiscountTotal: 0m,
            ServiceChargeTotal: 0m,
            GrandTotal: 870m,
            Balance: 0m,
            Payments: [new ReceiptSnapshotPayment(870m, "Cash")],
            CashierName: "QA Cashier",
            TerminalName: null,
            CustomerNotes: null,
            TerminalId: null);

        var originalSnapshotJson = JsonSerializer.Serialize(snapshot);
        var payload = new ReceiptPrintPayload(
            OrderId: orderId,
            OrderNumber: snapshot.OrderNumber,
            ReceiptText: "Fallback text that must not be printed",
            SnapshotJson: originalSnapshotJson,
            OutboxMessageId: outboxMessageId,
            TerminalId: null);

        var qaFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Clovent", "QA-Receipts", configuredQaTerminalId.ToString("N"));
        var previousEnv = Environment.GetEnvironmentVariable("CBOS_QA_FILE_PRINTER_TERMINAL");

        try
        {
            Environment.SetEnvironmentVariable("CBOS_QA_FILE_PRINTER_TERMINAL", configuredQaTerminalId.ToString());

            // Act: Repeated attempts must neither guess the configured QA terminal nor fall back to spooler
            var first = await service.PrintReceiptAsync(payload);
            var second = await service.PrintReceiptAsync(payload);

            // Assert
            Assert.Equal(ReceiptPrintStatus.PrintFailed, first.Status);
            Assert.Contains("No printer profiles configured for role 'Receipt'", first.ErrorMessage, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(ReceiptPrintStatus.PrintFailed, second.Status);
            Assert.Contains("No printer profiles configured for role 'Receipt'", second.ErrorMessage, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(0, _adapter.DispatchCount);
            Assert.False(Directory.Exists(qaFolder));
            Assert.Equal(originalSnapshotJson, payload.SnapshotJson);
        }
        finally
        {
            Environment.SetEnvironmentVariable("CBOS_QA_FILE_PRINTER_TERMINAL", previousEnv);
            if (Directory.Exists(qaFolder)) Directory.Delete(qaFolder, recursive: true);
            if (File.Exists(emptyConfigFile)) File.Delete(emptyConfigFile);
        }
    }

    [Fact]
    public async Task PrintReceiptAsync_QaSessionAcrossRestart_NoReceiptProfile_RoutesToFilePrinterOnceAndPreservesTotals()
    {
        // Arrange: No printer profiles configured for role 'Receipt'
        var emptyConfigFile = Path.Combine(Path.GetTempPath(), $"empty-receipt-test-{Guid.NewGuid():N}.json");
        var emptyStore = new WindowsPrinterConfigurationStore(emptyConfigFile);
        await emptyStore.SaveAsync(new PrinterConfiguration());
        var emptyRouter = new PrinterRouter(emptyStore);
        var management = new PrinterManagementService(_queueProvider, emptyStore, emptyRouter, _tracker, _adapter, _auth, _session);

        var qaSession = new CurrentSession();
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        qaSession.SignIn(userId, sessionId, "QA Cashier");
        qaSession.QaSessionId = sessionId;

        var service = new DesktopReceiptPrintService(management, session: qaSession);

        var qaTerminalId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var outboxMessageId = Guid.NewGuid();
        var priorCompletedAtUtc = DateTimeOffset.UtcNow.AddDays(-2);

        var snapshot = new ReceiptSnapshot(
            OrderId: orderId,
            OrderNumber: "ORD-QA-REPLAY-010",
            DailySalesNumber: 95,
            OrderType: "DineIn",
            CompletedAtUtc: priorCompletedAtUtc,
            Items:
            [
                new ReceiptSnapshotItem(Guid.NewGuid(), "SKU-95", "Naan Combo", 2m, 500m, 1000m, null)
            ],
            Subtotal: 1000m,
            TaxTotal: 160m,
            DiscountTotal: 50m,
            ServiceChargeTotal: 0m,
            GrandTotal: 1110m,
            Balance: 0m,
            Payments: [new ReceiptSnapshotPayment(1110m, "Cash")],
            CashierName: "QA Cashier",
            TerminalName: "QA-DEC15",
            CustomerNotes: null,
            TerminalId: qaTerminalId);

        var payload = new ReceiptPrintPayload(
            OrderId: orderId,
            OrderNumber: snapshot.OrderNumber,
            ReceiptText: "Fallback text",
            SnapshotJson: JsonSerializer.Serialize(snapshot),
            OutboxMessageId: outboxMessageId,
            TerminalId: qaTerminalId);

        var qaFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Clovent", "QA-Receipts", qaTerminalId.ToString("N"));
        var previousEnv = Environment.GetEnvironmentVariable("CBOS_QA_FILE_PRINTER_TERMINAL");

        try
        {
            Environment.SetEnvironmentVariable("CBOS_QA_FILE_PRINTER_TERMINAL", qaTerminalId.ToString());

            // Act: First dispatch + replay of same pre-restart job
            var first = await service.PrintReceiptAsync(payload);
            var replay = await service.PrintReceiptAsync(payload);

            // Assert: Both succeed via QA file printer without falling through to spooler
            Assert.Equal(ReceiptPrintStatus.Printed, first.Status);
            Assert.Equal("QA file printer", first.PrinterName);
            Assert.Equal(ReceiptPrintStatus.Printed, replay.Status);
            Assert.Equal("QA file printer", replay.PrinterName);
            Assert.Equal(0, _adapter.DispatchCount);

            // Assert: Exactly one file keyed by OutboxMessageId and totals preserved
            var files = Directory.GetFiles(qaFolder);
            var file = Assert.Single(files);
            Assert.Equal($"{outboxMessageId:N}.txt", Path.GetFileName(file));

            var text = await File.ReadAllTextAsync(file);
            Assert.Contains("QA SIMULATION - NOT A FISCAL RECEIPT", text);
            Assert.Contains("ORD-QA-REPLAY-010", text);
            Assert.Contains("1,000", text);
            Assert.Contains("160", text);
            Assert.Contains("50", text);
            Assert.Contains("1,110", text);
        }
        finally
        {
            Environment.SetEnvironmentVariable("CBOS_QA_FILE_PRINTER_TERMINAL", previousEnv);
            if (Directory.Exists(qaFolder)) Directory.Delete(qaFolder, recursive: true);
            if (File.Exists(emptyConfigFile)) File.Delete(emptyConfigFile);
        }
    }

    [Fact]
    public async Task PrintReceiptAsync_QaSessionWithMismatchedTerminal_DoesNotRouteToQaFilePrinter()
    {
        // Arrange: No printer profiles configured for role 'Receipt'
        var emptyConfigFile = Path.Combine(Path.GetTempPath(), $"empty-receipt-mismatch-{Guid.NewGuid():N}.json");
        var emptyStore = new WindowsPrinterConfigurationStore(emptyConfigFile);
        await emptyStore.SaveAsync(new PrinterConfiguration());
        var emptyRouter = new PrinterRouter(emptyStore);
        var management = new PrinterManagementService(_queueProvider, emptyStore, emptyRouter, _tracker, _adapter, _auth, _session);

        var qaSession = new CurrentSession();
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        qaSession.SignIn(userId, sessionId, "QA Cashier");
        qaSession.QaSessionId = sessionId;

        var service = new DesktopReceiptPrintService(management, session: qaSession);

        var configuredQaTerminalId = Guid.NewGuid();
        var differentOrderTerminalId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var snapshot = new ReceiptSnapshot(
            OrderId: orderId,
            OrderNumber: "ORD-OTHER-TERM-011",
            DailySalesNumber: 96,
            OrderType: "TakeAway",
            CompletedAtUtc: DateTimeOffset.UtcNow.AddDays(-1),
            Items: [new ReceiptSnapshotItem(Guid.NewGuid(), "SKU-96", "Item", 1m, 100m, 100m, null)],
            Subtotal: 100m, TaxTotal: 0m, DiscountTotal: 0m, ServiceChargeTotal: 0m, GrandTotal: 100m, Balance: 0m,
            Payments: [new ReceiptSnapshotPayment(100m, "Cash")],
            CashierName: "Cashier",
            TerminalName: "OTHER-TERM",
            CustomerNotes: null,
            TerminalId: differentOrderTerminalId);

        var payload = new ReceiptPrintPayload(
            OrderId: orderId,
            OrderNumber: snapshot.OrderNumber,
            ReceiptText: "Fallback text",
            SnapshotJson: JsonSerializer.Serialize(snapshot),
            OutboxMessageId: Guid.NewGuid(),
            TerminalId: differentOrderTerminalId);

        var qaFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Clovent", "QA-Receipts", configuredQaTerminalId.ToString("N"));
        var previousEnv = Environment.GetEnvironmentVariable("CBOS_QA_FILE_PRINTER_TERMINAL");

        try
        {
            Environment.SetEnvironmentVariable("CBOS_QA_FILE_PRINTER_TERMINAL", configuredQaTerminalId.ToString());

            // Act
            var result = await service.PrintReceiptAsync(payload);

            // Assert: Must NOT silently route another terminal's receipt to the QA file printer
            Assert.Equal(ReceiptPrintStatus.PrintFailed, result.Status);
            Assert.Contains("No printer profiles configured for role 'Receipt'", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
            Assert.False(Directory.Exists(qaFolder));
        }
        finally
        {
            Environment.SetEnvironmentVariable("CBOS_QA_FILE_PRINTER_TERMINAL", previousEnv);
            if (Directory.Exists(qaFolder)) Directory.Delete(qaFolder, recursive: true);
            if (File.Exists(emptyConfigFile)) File.Delete(emptyConfigFile);
        }
    }
#endif
}
