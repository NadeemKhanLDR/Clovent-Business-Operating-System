using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Platform.CircuitBreakers;
using Clovent.Platform.Printing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Microsoft.Extensions.Logging;

namespace Clovent.Desktop.Printing;

/// <summary>
/// Display model for installed thermal/document printers and live Windows spoolers.
/// </summary>
public sealed class PrinterHealthDisplayItem
{
    /// <summary>Printer profile identifier.</summary>
    public Guid ProfileId { get; set; }

    /// <summary>Logical printer profile name.</summary>
    public string ProfileName { get; set; } = string.Empty;

    /// <summary>Bound Windows system printer queue name.</summary>
    public string SystemPrinterName { get; set; } = string.Empty;

    /// <summary>Assigned printer role (Receipt, Kitchen, Invoice).</summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>Detected hardware fault or readiness condition.</summary>
    public string HardwareCondition { get; set; } = "Ready";

    /// <summary>Whether the printer hardware is ready to accept jobs.</summary>
    public bool IsReady { get; set; } = true;

    /// <summary>Current Windows spooler queue depth.</summary>
    public int SpoolerQueueDepth { get; set; }

    /// <summary>Peripheral circuit breaker state.</summary>
    public string CircuitBreakerState { get; set; } = "Closed";

    /// <summary>Consecutive dispatch failure count.</summary>
    public int FailureCount { get; set; }

    /// <summary>Formatted timestamp of the last hardware health probe.</summary>
    public string LastChecked { get; set; } = string.Empty;
}

/// <summary>
/// Display model for quarantined print jobs awaiting hardware recovery.
/// </summary>
public sealed class QuarantinedJobDisplayItem
{
    /// <summary>Quarantined print job identifier.</summary>
    public Guid JobId { get; set; }

    /// <summary>Document type (Receipt, KitchenTicket, etc.).</summary>
    public string DocumentType { get; set; } = string.Empty;

    /// <summary>Target printer profile or system queue name.</summary>
    public string TargetPrinter { get; set; } = string.Empty;

    /// <summary>Formatted UTC/local timestamp when the job was quarantined.</summary>
    public string QuarantinedAt { get; set; } = string.Empty;

    /// <summary>Initial hardware or spooler failure reason.</summary>
    public string FailureReason { get; set; } = string.Empty;

    /// <summary>Number of replay attempts executed.</summary>
    public int RetryCount { get; set; }

    /// <summary>Most recent retry failure message, if any.</summary>
    public string LastRetryError { get; set; } = string.Empty;
}

/// <summary>
/// Back-Office Peripheral Health Monitoring &amp; Automatic Fallback Spooling Control.
/// Visualizes live hardware connectivity, physical faults (offline, paper out, cover open, cutter error),
/// Windows print spooler queue depths, peripheral circuit breaker states, and provides triggers for
/// authorized diagnostic test printing and automated recovery of quarantined receipt jobs.
/// Fully certified for PerMonitorV2 High-DPI scaling and Visual Studio Designer safety.
/// </summary>
[DesignerCategory("Code")]
public sealed class PrinterHardwareHealthControl : XtraUserControl
{
    private readonly PrinterManagementService? _printerService;
    private readonly IPrintJobQuarantineStore? _quarantineStore;
    private readonly ICircuitBreakerRegistry? _circuitBreakerRegistry;
    private readonly ILogger<PrinterHardwareHealthControl>? _logger;
    private readonly FailedReceiptRecoveryService? _recoveryService;

    // Header Summary Cards
    private readonly PanelControl _pnlSummary = new();
    private readonly LabelControl _lblHealthBanner = new();
    private readonly LabelControl _lblPrinterCountCard = new();
    private readonly LabelControl _lblSpoolerQueueCard = new();
    private readonly LabelControl _lblQuarantineCountCard = new();
    private readonly LabelControl _lblCircuitBreakersCard = new();

    // Toolbar Controls
    private readonly PanelControl _pnlToolbar = new();
    private readonly SimpleButton _btnRefresh = new();
    private readonly SimpleButton _btnTestPrint = new();
    private readonly SimpleButton _btnRetryAllQuarantined = new();
    private readonly SimpleButton _btnRetrySelectedJob = new();
    private readonly SimpleButton _btnDeleteQuarantinedJob = new();
    private readonly SimpleButton _btnResetBreakers = new();
    private readonly LabelControl _lblStatusMessage = new();

    // Tabbed Grids
    private readonly XtraTabControl _tabControl = new();
    private readonly XtraTabPage _tabPrinters = new();
    private readonly XtraTabPage _tabQuarantine = new();
    private readonly XtraTabPage _tabRecovery = new();

    private readonly GridControl _gridPrinters = new();
    private readonly GridView _viewPrinters = new();
    private readonly List<PrinterHealthDisplayItem> _printersData = new();

    private readonly GridControl _gridQuarantine = new();
    private readonly GridView _viewQuarantine = new();
    private readonly List<QuarantinedJobDisplayItem> _quarantineData = new();

    // Failed Receipt Recovery (explicit, authorized reprint of failed/dead-letter receipt jobs)
    private readonly GridControl _gridFailedReceipts = new();
    private readonly GridView _viewFailedReceipts = new();
    private readonly List<FailedReceiptJobRecord> _failedReceiptData = new();
    private readonly MemoEdit _txtReceiptPreview = new();
    private readonly ComboBoxEdit _cmbRecoveryPrinter = new();
    private readonly TextEdit _txtRecoveryReason = new();
    private readonly SimpleButton _btnRecoverReceipt = new();
    private readonly LabelControl _lblRecoveryStatus = new();
    private readonly GridControl _gridRecoveryAudit = new();
    private readonly GridView _viewRecoveryAudit = new();
    private readonly List<ReceiptRecoveryAuditEntry> _recoveryAuditData = new();
    private readonly List<ReceiptRecoveryTarget> _recoveryTargets = new();

    /// <summary>Designer parameterless constructor.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public PrinterHardwareHealthControl() : this(null, null, null, null, null)
    {
    }

    /// <summary>Constructs the peripheral health control with injected coordinator services.</summary>
    public PrinterHardwareHealthControl(
        PrinterManagementService? printerService,
        IPrintJobQuarantineStore? quarantineStore = null,
        ICircuitBreakerRegistry? circuitBreakerRegistry = null,
        ILogger<PrinterHardwareHealthControl>? logger = null,
        FailedReceiptRecoveryService? recoveryService = null)
    {
        _printerService = printerService;
        _quarantineStore = quarantineStore;
        _circuitBreakerRegistry = circuitBreakerRegistry;
        _logger = logger;
        _recoveryService = recoveryService;

        InitializeLayout();

        if (DesignModeHelper.IsInDesignMode)
        {
            return;
        }

        Load += async (s, e) => await RefreshAllDataAsync();
        WireEvents();
    }

    private void InitializeLayout()
    {
        SuspendLayout();
        Dock = DockStyle.Fill;

        var pad = DesktopDpi.Scale(8, this);
        var cardHeight = DesktopDpi.Scale(68, this);
        var tbHeight = DesktopDpi.Scale(42, this);

        // 1. Top Summary Panel
        _pnlSummary.Dock = DockStyle.Top;
        _pnlSummary.Height = cardHeight;
        _pnlSummary.Padding = new Padding(pad);
        _pnlSummary.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;

        var summaryTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1
        };
        summaryTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
        summaryTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F));
        summaryTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F));
        summaryTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F));
        summaryTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F));

        ConfigureCardLabel(_lblHealthBanner, "PERIPHERAL HEALTH: CHECKING", Color.DarkSlateGray);
        ConfigureCardLabel(_lblPrinterCountCard, "PRINTERS\n0 Configured", Color.FromArgb(40, 80, 130));
        ConfigureCardLabel(_lblSpoolerQueueCard, "SPOOLER QUEUE\n0 Pending Jobs", Color.FromArgb(40, 120, 80));
        ConfigureCardLabel(_lblQuarantineCountCard, "QUARANTINED\n0 Jobs", Color.FromArgb(160, 80, 40));
        ConfigureCardLabel(_lblCircuitBreakersCard, "CIRCUIT BREAKERS\nAll Closed", Color.FromArgb(70, 70, 90));

        summaryTable.Controls.Add(_lblHealthBanner, 0, 0);
        summaryTable.Controls.Add(_lblPrinterCountCard, 1, 0);
        summaryTable.Controls.Add(_lblSpoolerQueueCard, 2, 0);
        summaryTable.Controls.Add(_lblQuarantineCountCard, 3, 0);
        summaryTable.Controls.Add(_lblCircuitBreakersCard, 4, 0);
        _pnlSummary.Controls.Add(summaryTable);

        // 2. Toolbar Panel
        _pnlToolbar.Dock = DockStyle.Top;
        _pnlToolbar.Height = tbHeight;
        _pnlToolbar.Padding = new Padding(pad, 4, pad, 4);

        var tbFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false
        };

        _btnRefresh.Text = "Refresh Hardware";
        _btnRefresh.Width = DesktopDpi.Scale(130, this);
        _btnRefresh.Height = DesktopDpi.Scale(30, this);

        _btnTestPrint.Text = "Test Print Selected";
        _btnTestPrint.Width = DesktopDpi.Scale(140, this);
        _btnTestPrint.Height = DesktopDpi.Scale(30, this);

        _btnRetryAllQuarantined.Text = "Re-spool All Quarantined";
        _btnRetryAllQuarantined.Width = DesktopDpi.Scale(160, this);
        _btnRetryAllQuarantined.Height = DesktopDpi.Scale(30, this);

        _btnRetrySelectedJob.Text = "Re-spool Selected";
        _btnRetrySelectedJob.Width = DesktopDpi.Scale(130, this);
        _btnRetrySelectedJob.Height = DesktopDpi.Scale(30, this);

        _btnDeleteQuarantinedJob.Text = "Delete Quarantined";
        _btnDeleteQuarantinedJob.Width = DesktopDpi.Scale(130, this);
        _btnDeleteQuarantinedJob.Height = DesktopDpi.Scale(30, this);

        _btnResetBreakers.Text = "Reset Circuit Breakers";
        _btnResetBreakers.Width = DesktopDpi.Scale(150, this);
        _btnResetBreakers.Height = DesktopDpi.Scale(30, this);

        tbFlow.Controls.Add(_btnRefresh);
        tbFlow.Controls.Add(_btnTestPrint);
        tbFlow.Controls.Add(_btnRetryAllQuarantined);
        tbFlow.Controls.Add(_btnRetrySelectedJob);
        tbFlow.Controls.Add(_btnDeleteQuarantinedJob);
        tbFlow.Controls.Add(_btnResetBreakers);

        _lblStatusMessage.Dock = DockStyle.Right;
        _lblStatusMessage.AutoSizeMode = LabelAutoSizeMode.None;
        _lblStatusMessage.Width = DesktopDpi.Scale(260, this);
        _lblStatusMessage.Text = "Ready";
        _lblStatusMessage.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
        _lblStatusMessage.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        _pnlToolbar.Controls.Add(_lblStatusMessage);
        _pnlToolbar.Controls.Add(tbFlow);

        // 3. Tab Control & Grids
        _tabControl.Dock = DockStyle.Fill;
        _tabPrinters.Text = "Hardware & Windows Spoolers";
        _tabQuarantine.Text = "Quarantined Print Jobs Buffer";
        _tabRecovery.Text = "Failed Receipt Recovery";

        ConfigurePrintersGrid();
        ConfigureQuarantineGrid();
        ConfigureFailedReceiptsGrid();
        ConfigureRecoveryAuditGrid();
        ConfigureRecoveryLayout();

        _tabPrinters.Controls.Add(_gridPrinters);
        _tabQuarantine.Controls.Add(_gridQuarantine);
        _tabControl.TabPages.Add(_tabPrinters);
        _tabControl.TabPages.Add(_tabQuarantine);
        _tabControl.TabPages.Add(_tabRecovery);

        Controls.Add(_tabControl);
        Controls.Add(_pnlToolbar);
        Controls.Add(_pnlSummary);

        ResumeLayout(false);
    }

    private static void ConfigureCardLabel(LabelControl lbl, string text, Color backColor)
    {
        lbl.Dock = DockStyle.Fill;
        lbl.Text = text;
        lbl.Appearance.BackColor = backColor;
        lbl.Appearance.ForeColor = Color.White;
        lbl.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        lbl.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        lbl.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        lbl.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        lbl.AutoSizeMode = LabelAutoSizeMode.None;
        lbl.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
    }

    private void ConfigurePrintersGrid()
    {
        _gridPrinters.Dock = DockStyle.Fill;
        _gridPrinters.MainView = _viewPrinters;
        _gridPrinters.ViewCollection.Add(_viewPrinters);
        _gridPrinters.DataSource = _printersData;

        _viewPrinters.OptionsBehavior.Editable = false;
        _viewPrinters.OptionsBehavior.ReadOnly = true;
        _viewPrinters.OptionsSelection.EnableAppearanceFocusedCell = false;
        _viewPrinters.OptionsView.ShowGroupPanel = false;
        _viewPrinters.OptionsView.ColumnAutoWidth = true;
        _viewPrinters.RowHeight = DesktopDpi.Scale(28, this);
        _viewPrinters.ColumnPanelRowHeight = DesktopDpi.Scale(32, this);

        AddColumn(_viewPrinters, nameof(PrinterHealthDisplayItem.ProfileName), "Logical Profile", 140);
        AddColumn(_viewPrinters, nameof(PrinterHealthDisplayItem.SystemPrinterName), "Windows Queue Name", 160);
        AddColumn(_viewPrinters, nameof(PrinterHealthDisplayItem.Role), "Role", 80);
        AddColumn(_viewPrinters, nameof(PrinterHealthDisplayItem.HardwareCondition), "Hardware Status", 150);
        AddColumn(_viewPrinters, nameof(PrinterHealthDisplayItem.SpoolerQueueDepth), "Spooler Depth", 90);
        AddColumn(_viewPrinters, nameof(PrinterHealthDisplayItem.CircuitBreakerState), "Circuit Breaker", 100);
        AddColumn(_viewPrinters, nameof(PrinterHealthDisplayItem.FailureCount), "Trip Count", 80);
        AddColumn(_viewPrinters, nameof(PrinterHealthDisplayItem.LastChecked), "Last Polled", 120);

        _viewPrinters.RowStyle += (s, e) =>
        {
            if (e.RowHandle >= 0 && _viewPrinters.GetRow(e.RowHandle) is PrinterHealthDisplayItem item)
            {
                if (!item.IsReady || string.Equals(item.CircuitBreakerState, "Open", StringComparison.OrdinalIgnoreCase))
                {
                    e.Appearance.BackColor = Color.FromArgb(255, 235, 235);
                    e.Appearance.ForeColor = Color.DarkRed;
                }
                else if (string.Equals(item.CircuitBreakerState, "HalfOpen", StringComparison.OrdinalIgnoreCase) || item.SpoolerQueueDepth > 5)
                {
                    e.Appearance.BackColor = Color.FromArgb(255, 250, 230);
                    e.Appearance.ForeColor = Color.DarkOrange;
                }
            }
        };
    }

    private void ConfigureQuarantineGrid()
    {
        _gridQuarantine.Dock = DockStyle.Fill;
        _gridQuarantine.MainView = _viewQuarantine;
        _gridQuarantine.ViewCollection.Add(_viewQuarantine);
        _gridQuarantine.DataSource = _quarantineData;

        _viewQuarantine.OptionsBehavior.Editable = false;
        _viewQuarantine.OptionsBehavior.ReadOnly = true;
        _viewQuarantine.OptionsSelection.EnableAppearanceFocusedCell = false;
        _viewQuarantine.OptionsView.ShowGroupPanel = false;
        _viewQuarantine.OptionsView.ColumnAutoWidth = true;
        _viewQuarantine.RowHeight = DesktopDpi.Scale(28, this);
        _viewQuarantine.ColumnPanelRowHeight = DesktopDpi.Scale(32, this);

        AddColumn(_viewQuarantine, nameof(QuarantinedJobDisplayItem.JobId), "Job ID", 110);
        AddColumn(_viewQuarantine, nameof(QuarantinedJobDisplayItem.DocumentType), "Type", 110);
        AddColumn(_viewQuarantine, nameof(QuarantinedJobDisplayItem.TargetPrinter), "Target Printer", 140);
        AddColumn(_viewQuarantine, nameof(QuarantinedJobDisplayItem.QuarantinedAt), "Quarantined At", 130);
        AddColumn(_viewQuarantine, nameof(QuarantinedJobDisplayItem.FailureReason), "Quarantine Reason", 220);
        AddColumn(_viewQuarantine, nameof(QuarantinedJobDisplayItem.RetryCount), "Retries", 60);
        AddColumn(_viewQuarantine, nameof(QuarantinedJobDisplayItem.LastRetryError), "Last Retry Error", 180);
    }

    private void ConfigureFailedReceiptsGrid()
    {
        _gridFailedReceipts.Dock = DockStyle.Fill;
        _gridFailedReceipts.MainView = _viewFailedReceipts;
        _gridFailedReceipts.ViewCollection.Add(_viewFailedReceipts);
        _gridFailedReceipts.DataSource = _failedReceiptData;

        _viewFailedReceipts.OptionsBehavior.Editable = false;
        _viewFailedReceipts.OptionsBehavior.ReadOnly = true;
        _viewFailedReceipts.OptionsSelection.EnableAppearanceFocusedCell = false;
        _viewFailedReceipts.OptionsView.ShowGroupPanel = false;
        _viewFailedReceipts.OptionsView.ColumnAutoWidth = true;
        _viewFailedReceipts.RowHeight = DesktopDpi.Scale(28, this);
        _viewFailedReceipts.ColumnPanelRowHeight = DesktopDpi.Scale(32, this);

        AddColumn(_viewFailedReceipts, nameof(FailedReceiptJobRecord.OrderNumber), "Order", 85);
        AddColumn(_viewFailedReceipts, nameof(FailedReceiptJobRecord.OutboxStatus), "Outbox Status", 90);
        AddColumn(_viewFailedReceipts, nameof(FailedReceiptJobRecord.AttemptCount), "Attempts", 65);
        AddColumn(_viewFailedReceipts, nameof(FailedReceiptJobRecord.QuarantineRetryCount), "Quarantine Retries", 85);
        AddColumn(_viewFailedReceipts, nameof(FailedReceiptJobRecord.LastError), "Last Error", 260);
        AddColumn(_viewFailedReceipts, nameof(FailedReceiptJobRecord.SnapshotTerminalId), "Snapshot Terminal", 110);
        AddColumn(_viewFailedReceipts, nameof(FailedReceiptJobRecord.PayloadTerminalId), "Payload Terminal", 110);
        AddColumn(_viewFailedReceipts, nameof(FailedReceiptJobRecord.PreviewAvailable), "Preview OK", 70);
        AddColumn(_viewFailedReceipts, nameof(FailedReceiptJobRecord.RecoveryAttemptCount), "Recovery Attempts", 85);
        AddColumn(_viewFailedReceipts, nameof(FailedReceiptJobRecord.AlreadyRecovered), "Already Recovered", 90);
        AddColumn(_viewFailedReceipts, nameof(FailedReceiptJobRecord.MessageId), "Outbox Job ID", 210);

        _viewFailedReceipts.RowStyle += (s, e) =>
        {
            if (e.RowHandle >= 0 && _viewFailedReceipts.GetRow(e.RowHandle) is FailedReceiptJobRecord item)
            {
                if (item.AlreadyRecovered)
                {
                    e.Appearance.BackColor = Color.FromArgb(235, 245, 235);
                    e.Appearance.ForeColor = Color.DarkGreen;
                }
                else if (!item.PreviewAvailable)
                {
                    e.Appearance.BackColor = Color.FromArgb(255, 235, 235);
                    e.Appearance.ForeColor = Color.DarkRed;
                }
            }
        };
    }

    private void ConfigureRecoveryAuditGrid()
    {
        _gridRecoveryAudit.Dock = DockStyle.Fill;
        _gridRecoveryAudit.MainView = _viewRecoveryAudit;
        _gridRecoveryAudit.ViewCollection.Add(_viewRecoveryAudit);
        _gridRecoveryAudit.DataSource = _recoveryAuditData;

        _viewRecoveryAudit.OptionsBehavior.Editable = false;
        _viewRecoveryAudit.OptionsBehavior.ReadOnly = true;
        _viewRecoveryAudit.OptionsSelection.EnableAppearanceFocusedCell = false;
        _viewRecoveryAudit.OptionsView.ShowGroupPanel = false;
        _viewRecoveryAudit.OptionsView.ColumnAutoWidth = true;
        _viewRecoveryAudit.RowHeight = DesktopDpi.Scale(24, this);
        _viewRecoveryAudit.ColumnPanelRowHeight = DesktopDpi.Scale(28, this);

        AddColumn(_viewRecoveryAudit, nameof(ReceiptRecoveryAuditEntry.AttemptedAtUtc), "Attempted At (UTC)", 150);
        AddColumn(_viewRecoveryAudit, nameof(ReceiptRecoveryAuditEntry.OrderNumber), "Order", 80);
        AddColumn(_viewRecoveryAudit, nameof(ReceiptRecoveryAuditEntry.Succeeded), "Succeeded", 70);
        AddColumn(_viewRecoveryAudit, nameof(ReceiptRecoveryAuditEntry.IsDuplicate), "Duplicate", 70);
        AddColumn(_viewRecoveryAudit, nameof(ReceiptRecoveryAuditEntry.TargetPrinterName), "Printer Target", 180);
        AddColumn(_viewRecoveryAudit, nameof(ReceiptRecoveryAuditEntry.Reason), "Reason", 180);
        AddColumn(_viewRecoveryAudit, nameof(ReceiptRecoveryAuditEntry.OutputProduced), "Output Produced", 90);
        AddColumn(_viewRecoveryAudit, nameof(ReceiptRecoveryAuditEntry.OutputPath), "Output Path", 220);
        AddColumn(_viewRecoveryAudit, nameof(ReceiptRecoveryAuditEntry.OutboxStatusBefore), "Status Before", 90);
        AddColumn(_viewRecoveryAudit, nameof(ReceiptRecoveryAuditEntry.OutboxStatusAfter), "Status After", 90);
        AddColumn(_viewRecoveryAudit, nameof(ReceiptRecoveryAuditEntry.OperatorDisplayName), "Operator", 110);
        AddColumn(_viewRecoveryAudit, nameof(ReceiptRecoveryAuditEntry.ErrorMessage), "Error", 240);
    }

    private void ConfigureRecoveryLayout()
    {
        var pad = DesktopDpi.Scale(6, this);
        _tabRecovery.Padding = new Padding(DesktopDpi.Scale(4, this));

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(96, this)));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 32F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(130, this)));

        var controls = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 2,
            Padding = new Padding(pad)
        };
        controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DesktopDpi.Scale(100, this)));
        controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
        controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DesktopDpi.Scale(70, this)));
        controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
        controls.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        controls.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        var lblTarget = new LabelControl { Text = "Printer Target:", Dock = DockStyle.Fill };
        lblTarget.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        _cmbRecoveryPrinter.Dock = DockStyle.Fill;
        _cmbRecoveryPrinter.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbRecoveryPrinter.Margin = new Padding(4, 4, 8, 4);
        _cmbRecoveryPrinter.ToolTip = "Explicit printer selection. QA simulated file printer is non-interactive (no Save As dialog).";

        var lblReason = new LabelControl { Text = "Reason:", Dock = DockStyle.Fill };
        lblReason.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        _txtRecoveryReason.Dock = DockStyle.Fill;
        _txtRecoveryReason.Margin = new Padding(4, 4, 8, 4);
        _txtRecoveryReason.ToolTip = "Required recovery justification recorded in the durable audit trail.";

        _btnRecoverReceipt.Text = "Recover Failed Receipt (Reprint)";
        _btnRecoverReceipt.Dock = DockStyle.Fill;
        _btnRecoverReceipt.Margin = new Padding(4);
        _btnRecoverReceipt.ToolTip = "Prints a distinct RECOVERED REPRINT to the explicitly selected printer after confirmation.";

        _lblRecoveryStatus.Text = "Receipt recovery not loaded.";
        _lblRecoveryStatus.Dock = DockStyle.Fill;
        _lblRecoveryStatus.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _lblRecoveryStatus.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
        _lblRecoveryStatus.AutoSizeMode = LabelAutoSizeMode.None;

        controls.Controls.Add(lblTarget, 0, 0);
        controls.Controls.Add(_cmbRecoveryPrinter, 1, 0);
        controls.Controls.Add(lblReason, 2, 0);
        controls.Controls.Add(_txtRecoveryReason, 3, 0);
        controls.Controls.Add(_btnRecoverReceipt, 0, 1);
        controls.SetColumnSpan(_btnRecoverReceipt, 2);
        controls.Controls.Add(_lblRecoveryStatus, 2, 1);
        controls.SetColumnSpan(_lblRecoveryStatus, 2);

        _txtReceiptPreview.Dock = DockStyle.Fill;
        _txtReceiptPreview.Properties.ReadOnly = true;
        _txtReceiptPreview.Font = new Font("Consolas", 9F);
        _txtReceiptPreview.Text = "Select a failed receipt job to preview the immutable receipt snapshot (never rewritten).";

        layout.Controls.Add(_gridFailedReceipts, 0, 0);
        layout.Controls.Add(controls, 0, 1);
        layout.Controls.Add(_txtReceiptPreview, 0, 2);
        layout.Controls.Add(_gridRecoveryAudit, 0, 3);
        _tabRecovery.Controls.Add(layout);
    }

    private static void AddColumn(GridView view, string fieldName, string caption, int width)
    {
        var col = new GridColumn
        {
            FieldName = fieldName,
            Caption = caption,
            Visible = true,
            Width = width
        };
        col.AppearanceHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        view.Columns.Add(col);
    }

    private void WireEvents()
    {
        _btnRefresh.Click += async (s, e) => await RefreshAllDataAsync();
        _btnTestPrint.Click += async (s, e) => await ExecuteSelectedTestPrintAsync();
        _btnRetryAllQuarantined.Click += async (s, e) => await ReplayAllQuarantinedAsync();
        _btnRetrySelectedJob.Click += async (s, e) => await ReplaySelectedQuarantinedAsync();
        _btnDeleteQuarantinedJob.Click += async (s, e) => await DeleteSelectedQuarantinedAsync();
        _btnResetBreakers.Click += async (s, e) => await ResetSelectedCircuitBreakerAsync();
        _btnRecoverReceipt.Click += async (s, e) => await RecoverSelectedFailedReceiptAsync();
        _viewFailedReceipts.FocusedRowChanged += (s, e) => UpdateReceiptPreview();
    }

    /// <summary>Refreshes live hardware health, spooler queue depths, and quarantined jobs.</summary>
    public async Task RefreshAllDataAsync()
    {
        if (_printerService == null)
        {
            _lblStatusMessage.Text = "Printer service not configured.";
            await RefreshRecoveryDataAsync();
            return;
        }

        try
        {
            _lblStatusMessage.Text = "Polling peripheral health...";
            var config = await _printerService.GetConfigurationAsync();
            var snapshots = await _printerService.GetAllPrintersHealthAsync();

            _printersData.Clear();
            int totalSpoolerJobs = 0;
            int faultCount = 0;
            int openBreakersCount = 0;

            foreach (var profile in config.Profiles)
            {
                var snap = snapshots.FirstOrDefault(s => s.ProfileId == profile.Id || s.PrinterName.Equals(profile.SystemPrinterName, StringComparison.OrdinalIgnoreCase))
                           ?? PrinterHealthSnapshot.Faulted(profile.SystemPrinterName, PrinterHardwareCondition.Offline, "Unreachable", profile.Id);

                var breaker = _printerService.GetCircuitBreaker(profile.SystemPrinterName);
                var breakerState = breaker.State.ToString();
                if (breaker.State == CircuitBreakerState.Open)
                {
                    openBreakersCount++;
                }

                if (!snap.IsReady)
                {
                    faultCount++;
                }

                totalSpoolerJobs += snap.SpoolerQueueDepth;

                _printersData.Add(new PrinterHealthDisplayItem
                {
                    ProfileId = profile.Id,
                    ProfileName = profile.ProfileName,
                    SystemPrinterName = profile.SystemPrinterName,
                    Role = profile.Role.ToString(),
                    HardwareCondition = snap.IsReady ? "Ready" : $"{snap.Condition}: {snap.StatusMessage}",
                    IsReady = snap.IsReady,
                    SpoolerQueueDepth = snap.SpoolerQueueDepth,
                    CircuitBreakerState = breakerState,
                    FailureCount = breaker.FailureCount,
                    LastChecked = BusinessDateTimeFormatter.Format(snap.CheckedAtUtc)
                });
            }

            _viewPrinters.RefreshData();

            // Load Quarantined Jobs
            var quarantined = await _printerService.GetQuarantinedJobsAsync();
            _quarantineData.Clear();
            foreach (var q in quarantined)
            {
                _quarantineData.Add(new QuarantinedJobDisplayItem
                {
                    JobId = q.JobId,
                    DocumentType = q.DocumentType,
                    TargetPrinter = q.TargetSystemPrinterName,
                    QuarantinedAt = BusinessDateTimeFormatter.Format(q.QuarantinedAtUtc),
                    FailureReason = q.FailureReason,
                    RetryCount = q.RetryCount,
                    LastRetryError = q.LastRetryError ?? string.Empty
                });
            }
            _viewQuarantine.RefreshData();

            // Update Summary KPI Cards
            _lblPrinterCountCard.Text = $"PRINTERS\n{config.Profiles.Count} Configured";
            _lblSpoolerQueueCard.Text = $"SPOOLER QUEUE\n{totalSpoolerJobs} Pending Jobs";
            _lblQuarantineCountCard.Text = $"QUARANTINED\n{quarantined.Count} Buffered Jobs";
            _lblCircuitBreakersCard.Text = openBreakersCount == 0 ? "CIRCUIT BREAKERS\nAll Closed" : $"CIRCUIT BREAKERS\n{openBreakersCount} Tripped (Open)";

            if (faultCount == 0 && openBreakersCount == 0 && quarantined.Count == 0)
            {
                _lblHealthBanner.Text = "PERIPHERAL HEALTH\nALL PRINTERS READY";
                _lblHealthBanner.Appearance.BackColor = Color.FromArgb(40, 140, 60);
            }
            else
            {
                _lblHealthBanner.Text = $"PERIPHERAL HEALTH\nATTENTION: {faultCount} Fault(s), {quarantined.Count} Quarantined";
                _lblHealthBanner.Appearance.BackColor = Color.FromArgb(180, 50, 40);
            }

            _tabQuarantine.Text = $"Quarantined Print Jobs Buffer ({quarantined.Count})";
            _lblStatusMessage.Text = $"Updated at {BusinessTimeFormatter.Format(DateTimeOffset.UtcNow)}";
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed refreshing printer health monitor data");
            _lblStatusMessage.Text = $"Error: {ex.Message}";
        }

        await RefreshRecoveryDataAsync();
    }

    private async Task ExecuteSelectedTestPrintAsync()
    {
        if (_printerService == null) return;

        var focused = _viewPrinters.GetFocusedRow() as PrinterHealthDisplayItem;
        if (focused == null)
        {
            XtraMessageBox.Show("Please select a printer profile from the grid first.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // Strict authorization rule: Explicit operator confirmation before actuating hardware
        var prompt = XtraMessageBox.Show(
            $"Authorize physical test print to queue '{focused.SystemPrinterName}' for profile '{focused.ProfileName}'?",
            "Authorize Peripheral Test Print",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (prompt != DialogResult.Yes)
        {
            _lblStatusMessage.Text = "Test print cancelled.";
            return;
        }

        _lblStatusMessage.Text = $"Executing test print to {focused.SystemPrinterName}...";
        var result = await _printerService.ExecuteTestPrintAsync(focused.ProfileId, operatorName: null, authorizedExplicitly: true);

        if (result.Success)
        {
            XtraMessageBox.Show(
                $"Test print accepted by print spooler for '{focused.SystemPrinterName}'. Please verify paper output on the physical device.",
                "Print Dispatched",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        else
        {
            XtraMessageBox.Show(
                $"Failed to dispatch test print to '{focused.SystemPrinterName}':\n\n{result.ErrorMessage}",
                "Test Print Failed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        await RefreshAllDataAsync();
    }

    private async Task ReplayAllQuarantinedAsync()
    {
        if (_printerService == null) return;

        if (_quarantineData.Count == 0)
        {
            XtraMessageBox.Show("No quarantined print jobs to recover.", "Queue Empty", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _lblStatusMessage.Text = "Re-spooling all quarantined jobs...";
        QuarantineReplaySummary summary;
        try
        {
            summary = await _printerService.ReplayAllQuarantinedJobsAsync();
        }
        catch (UnauthorizedAccessException ex)
        {
            _lblStatusMessage.Text = "Access denied.";
            XtraMessageBox.Show(ex.Message, "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        XtraMessageBox.Show(
            $"Re-spooling Complete:\n\n• Successfully recovered: {summary.SuccessfullyRecovered}\n• Still failing / offline: {summary.StillFailing}\n• Total processed: {summary.TotalAttempted}",
            "Recovery Summary",
            MessageBoxButtons.OK,
            summary.StillFailing > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

        await RefreshAllDataAsync();
    }

    private async Task ReplaySelectedQuarantinedAsync()
    {
        if (_printerService == null) return;

        var focused = _viewQuarantine.GetFocusedRow() as QuarantinedJobDisplayItem;
        if (focused == null)
        {
            XtraMessageBox.Show("Please select a quarantined job to retry.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _lblStatusMessage.Text = $"Retrying job {focused.JobId}...";
        PrintDispatchResult result;
        try
        {
            result = await _printerService.ReplayQuarantinedJobAsync(focused.JobId);
        }
        catch (UnauthorizedAccessException ex)
        {
            _lblStatusMessage.Text = "Access denied.";
            XtraMessageBox.Show(ex.Message, "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (result.Success)
        {
            XtraMessageBox.Show($"Successfully re-spooled quarantined job {focused.JobId} to '{focused.TargetPrinter}'.",
                "Recovery Successful", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            XtraMessageBox.Show($"Retry failed for job {focused.JobId}:\n\n{result.ErrorMessage}",
                "Retry Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        await RefreshAllDataAsync();
    }

    private async Task DeleteSelectedQuarantinedAsync()
    {
        if (_printerService == null) return;

        var focused = _viewQuarantine.GetFocusedRow() as QuarantinedJobDisplayItem;
        if (focused == null)
        {
            XtraMessageBox.Show("Please select a quarantined job to delete.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = XtraMessageBox.Show(
            $"Are you sure you want to permanently delete quarantined job {focused.JobId} ({focused.DocumentType}) without printing?",
            "Confirm Delete",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm == DialogResult.Yes)
        {
            try
            {
                await _printerService.DeleteQuarantinedJobAsync(focused.JobId);
                await RefreshAllDataAsync();
            }
            catch (UnauthorizedAccessException ex)
            {
                _lblStatusMessage.Text = "Access denied.";
                XtraMessageBox.Show(ex.Message, "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private async Task ResetSelectedCircuitBreakerAsync()
    {
        if (_printerService == null) return;

        var focused = _viewPrinters.GetFocusedRow() as PrinterHealthDisplayItem;
        if (focused == null)
        {
            XtraMessageBox.Show("Please select a printer profile from the grid to reset its circuit breaker.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _printerService.ResetCircuitBreaker(focused.SystemPrinterName);
        _lblStatusMessage.Text = $"Reset circuit breaker for {focused.SystemPrinterName}.";
        await RefreshAllDataAsync();
    }

    private async Task RefreshRecoveryDataAsync()
    {
        if (_recoveryService == null)
        {
            _tabRecovery.Text = "Failed Receipt Recovery (unavailable)";
            _lblRecoveryStatus.Text = "Receipt recovery service not configured.";
            return;
        }

        try
        {
            var previousTargetId = (_cmbRecoveryPrinter.SelectedIndex >= 0 &&
                                    _cmbRecoveryPrinter.SelectedIndex < _recoveryTargets.Count)
                ? _recoveryTargets[_cmbRecoveryPrinter.SelectedIndex].TargetId
                : null;

            var targets = await _recoveryService.GetAvailableTargetsAsync();
            _recoveryTargets.Clear();
            _recoveryTargets.AddRange(targets);

            _cmbRecoveryPrinter.Properties.Items.BeginUpdate();
            try
            {
                _cmbRecoveryPrinter.Properties.Items.Clear();
                foreach (var target in _recoveryTargets)
                {
                    _cmbRecoveryPrinter.Properties.Items.Add(target);
                }
            }
            finally
            {
                _cmbRecoveryPrinter.Properties.Items.EndUpdate();
            }

            var restoredIndex = previousTargetId == null
                ? -1
                : _recoveryTargets.FindIndex(t => string.Equals(t.TargetId, previousTargetId, StringComparison.OrdinalIgnoreCase));
            _cmbRecoveryPrinter.SelectedIndex = restoredIndex;

            var jobs = await _recoveryService.GetFailedReceiptJobsAsync();
            _failedReceiptData.Clear();
            _failedReceiptData.AddRange(jobs);
            _viewFailedReceipts.RefreshData();
            _viewFailedReceipts.FocusedRowHandle = _failedReceiptData.Count > 0 ? 0 : -1;

            var audit = await _recoveryService.GetAuditHistoryAsync();
            _recoveryAuditData.Clear();
            _recoveryAuditData.AddRange(audit.Take(200));
            _viewRecoveryAudit.RefreshData();

            _tabRecovery.Text = $"Failed Receipt Recovery ({_failedReceiptData.Count})";
            UpdateReceiptPreview();
            _lblRecoveryStatus.Text = $"{_failedReceiptData.Count} failed receipt job(s), {_recoveryTargets.Count} recovery target(s). Select a job and printer explicitly.";
        }
        catch (UnauthorizedAccessException ex)
        {
            _failedReceiptData.Clear();
            _viewFailedReceipts.RefreshData();
            _recoveryAuditData.Clear();
            _viewRecoveryAudit.RefreshData();
            _recoveryTargets.Clear();
            _cmbRecoveryPrinter.Properties.Items.Clear();
            _cmbRecoveryPrinter.SelectedIndex = -1;
            _txtReceiptPreview.Text = "Access Denied: receipt recovery requires authorization.";
            _lblRecoveryStatus.Text = "Access Denied.";
            _tabRecovery.Text = "Failed Receipt Recovery";
            _logger?.LogWarning(ex, "Receipt recovery access denied");
        }
        catch (Exception ex)
        {
            _lblRecoveryStatus.Text = $"Recovery refresh error: {ex.Message}";
            _logger?.LogError(ex, "Failed refreshing failed receipt recovery data");
        }
    }

    private void UpdateReceiptPreview()
    {
        if (_viewFailedReceipts.GetFocusedRow() is not FailedReceiptJobRecord record)
        {
            _txtReceiptPreview.Text = "Select a failed receipt job to preview the immutable receipt snapshot (never rewritten).";
            return;
        }

        _txtReceiptPreview.Text = record.PreviewAvailable
            ? record.OriginalReceiptPreview
            : $"ORIGINAL RECEIPT PREVIEW UNAVAILABLE\r\n\r\n{record.PreviewError}";
    }

    private async Task RecoverSelectedFailedReceiptAsync()
    {
        if (_recoveryService == null)
        {
            XtraMessageBox.Show("Receipt recovery service is not configured.", "Recovery Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_viewFailedReceipts.GetFocusedRow() is not FailedReceiptJobRecord selected)
        {
            XtraMessageBox.Show("Please select a failed receipt print job first.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_cmbRecoveryPrinter.SelectedIndex < 0 || _cmbRecoveryPrinter.SelectedIndex >= _recoveryTargets.Count)
        {
            XtraMessageBox.Show("Please explicitly select a recovery printer target.", "Printer Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var target = _recoveryTargets[_cmbRecoveryPrinter.SelectedIndex];
        var reason = _txtRecoveryReason.Text?.Trim() ?? string.Empty;
        if (reason.Length == 0)
        {
            XtraMessageBox.Show("A recovery reason is required before reprinting a failed receipt.", "Reason Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _txtRecoveryReason.Focus();
            return;
        }

        if (selected.AlreadyRecovered)
        {
            XtraMessageBox.Show(
                $"Job {selected.MessageId} for order {selected.OrderNumber} already produced recovery output. Duplicate reprints are blocked.",
                "Already Recovered",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        var confirm = XtraMessageBox.Show(
            $"Authorize explicit RECOVERED REPRINT of receipt for order '{selected.OrderNumber}' (job {selected.MessageId})?\n\n" +
            $"Printer target: {target.DisplayName}\n" +
            $"Recovery reason: {reason}\n\n" +
            $"Output will be marked '{FailedReceiptRecoveryService.ReprintMarker}'. The original immutable SnapshotJson is never modified. " +
            "The outbox job will only be marked Completed after verified output.",
            "Authorize Failed Receipt Recovery",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            _lblRecoveryStatus.Text = "Recovery cancelled.";
            return;
        }

        _btnRecoverReceipt.Enabled = false;
        _lblRecoveryStatus.Text = "Recovering failed receipt...";
        try
        {
            var result = await _recoveryService.RecoverAsync(
                new ReceiptRecoveryRequest(selected.MessageId, target.TargetId, reason, Confirmed: true));

            var title = result.Succeeded
                ? "Receipt Recovery Complete"
                : result.IsDuplicate ? "Duplicate Recovery Suppressed" : "Receipt Recovery Failed";
            XtraMessageBox.Show(
                result.Message,
                title,
                MessageBoxButtons.OK,
                result.Succeeded ? MessageBoxIcon.Information : MessageBoxIcon.Warning);

            _lblRecoveryStatus.Text = result.Succeeded
                ? $"Recovered receipt for {selected.OrderNumber}."
                : result.IsDuplicate ? "Duplicate recovery suppressed." : "Receipt recovery failed.";

            if (result.Succeeded)
            {
                _txtRecoveryReason.Text = string.Empty;
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            _lblRecoveryStatus.Text = "Access denied.";
            XtraMessageBox.Show(ex.Message, "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed recovering receipt job {JobId}", selected.MessageId);
            _lblRecoveryStatus.Text = $"Recovery error: {ex.Message}";
            XtraMessageBox.Show($"Receipt recovery failed:\n\n{ex.Message}", "Receipt Recovery Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _btnRecoverReceipt.Enabled = true;
        }

        await RefreshRecoveryDataAsync();
    }
}
