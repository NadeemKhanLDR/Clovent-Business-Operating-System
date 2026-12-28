using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Platform.CircuitBreakers;
using Clovent.Platform.Sync;
using Clovent.Restaurant.Application.Outbox;
using Clovent.Restaurant.Outbox;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Clovent.Desktop.Sync;

/// <summary>Display model for multi-terminal nodes in the replication grid.</summary>
public sealed class TerminalSyncDisplayItem
{
    /// <summary>Identifier or designation of the terminal.</summary>
    public string TerminalCode { get; set; } = string.Empty;

    /// <summary>Workstation descriptive name.</summary>
    public string TerminalName { get; set; } = string.Empty;

    /// <summary>Operational role of this terminal.</summary>
    public string TerminalRole { get; set; } = string.Empty;

    /// <summary>Number of pending sync packets in local outbox queue.</summary>
    public int OutboxQueueDepth { get; set; }

    /// <summary>Timestamp or relative time of last successful sync handshake.</summary>
    public string LastHandshake { get; set; } = string.Empty;

    /// <summary>Timestamp of last confirmed receiver durable acknowledgement.</summary>
    public string LastAckReceived { get; set; } = string.Empty;

    /// <summary>Circuit breaker state (Closed, HalfOpen, Open).</summary>
    public string CircuitBreakerState { get; set; } = "Closed";

    /// <summary>Replication mode (Online Delta Push or Autonomous Offline).</summary>
    public string ReplicationMode { get; set; } = "Online Delta Push";

    /// <summary>Health status indicator.</summary>
    public string HealthStatus { get; set; } = "Healthy";
}

/// <summary>Display model for conflicts awaiting store manager review.</summary>
public sealed class StagedConflictDisplayItem
{
    /// <summary>Unique conflict identifier.</summary>
    public Guid ConflictId { get; set; }

    /// <summary>Entity kind discriminator.</summary>
    public string EntityKind { get; set; } = string.Empty;

    /// <summary>Entity primary key / identifier.</summary>
    public string EntityId { get; set; } = string.Empty;

    /// <summary>Terminal origin ID.</summary>
    public string TerminalId { get; set; } = string.Empty;

    /// <summary>Incoming proposed value.</summary>
    public string IncomingValue { get; set; } = string.Empty;

    /// <summary>Current database target value.</summary>
    public string CurrentValue { get; set; } = string.Empty;

    /// <summary>Human-readable conflict explanation.</summary>
    public string ConflictReason { get; set; } = string.Empty;

    /// <summary>Timestamp when conflict was detected.</summary>
    public string DetectedAt { get; set; } = string.Empty;

    /// <summary>Resolution lifecycle status.</summary>
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// Autonomous Branch Health &amp; Delta-Sync Monitor.
/// Provides back-office real-time visualization of multi-terminal synchronization queues,
/// pending transactional outbox payloads, circuit breaker states, remote handshakes,
/// and manager-review staging for concurrent conflicting edits.
/// Certified High-DPI compatible (100% to 250% PerMonitorV2 scaling).
/// </summary>
[DesignerCategory("Code")]
public sealed class BranchSyncStatusControl : XtraUserControl
{
    private readonly ISyncPacketDispatcher? _syncDispatcher;
    private readonly IOutboxRepository? _outboxRepository;
    private readonly IOutboxProcessor? _outboxProcessor;
    private readonly ICircuitBreakerRegistry? _circuitBreakerRegistry;
    private readonly ISyncConflictStagingStore? _conflictStagingStore;
    private readonly INetworkConnectivityProbe? _connectivityProbe;
    private readonly ISyncIngestionEngine? _ingestionEngine;
    private readonly ICurrentSession? _currentSession;
    private readonly SyncTransportOptions? _transportOptions;
    private readonly IServiceScopeFactory? _scopeFactory;
    private readonly ISyncAdministrationService? _syncAdministrationService;
    private readonly ISyncAdminAuditStore _auditStore;
    private readonly EventHandler<int> _onBatchCompleted;
    private readonly EventHandler<bool> _onConnectivityChanged;

    private bool IsStandaloneMode =>
        _transportOptions != null &&
        (_transportOptions.DeploymentMode == SyncDeploymentMode.Standalone || !_transportOptions.Enabled);

    private readonly TableLayoutPanel _mainLayout = new();
    private readonly PanelControl _headerPanel = new();
    private readonly TableLayoutPanel _kpiCardLayout = new();
    private readonly XtraTabControl _tabControl = new();

    // KPI Cards
    private readonly LabelControl _kpiOutboxPendingVal = new();
    private readonly LabelControl _kpiCircuitVal = new();
    private readonly LabelControl _kpiHandshakeVal = new();
    private readonly LabelControl _kpiModeVal = new();
    private readonly LabelControl _kpiConflictsVal = new();

    // Action Buttons
    private readonly SimpleButton _btnPushNow = new();
    private readonly SimpleButton _btnResetBreaker = new();
    private readonly SimpleButton _btnToggleNetwork = new();
    private readonly SimpleButton _btnRefresh = new();
    private readonly SimpleButton _btnApproveConflict = new();
    private readonly SimpleButton _btnRejectConflict = new();

    // Terminals Grid
    private readonly GridControl _terminalsGrid = new();
    private readonly GridView _terminalsView = new();
    private readonly List<TerminalSyncDisplayItem> _terminalsData = new();

    // Conflicts Grid
    private readonly GridControl _conflictsGrid = new();
    private readonly GridView _conflictsView = new();
    private readonly List<StagedConflictDisplayItem> _conflictsData = new();

    // Synchronization Administration Tab
    private readonly LabelControl _adminDeploymentVal = new();
    private readonly LabelControl _adminEffectiveVal = new();
    private readonly LabelControl _adminConnectionVal = new();
    private readonly LabelControl _adminLastSyncVal = new();
    private readonly LabelControl _adminPendingVal = new();
    private readonly LabelControl _adminFailedVal = new();
    private readonly LabelControl _adminFailureReasonVal = new();
    private readonly LabelControl _adminConfigNoticeVal = new();
    private readonly LabelControl _adminStatusLabel = new();
    private readonly SimpleButton _btnAdminRetry = new();
    private readonly SimpleButton _btnAdminArchive = new();
    private readonly TextEdit _txtArchiveReason = new();
    private readonly GridControl _adminJobsGrid = new();
    private readonly GridView _adminJobsView = new();
    private readonly List<SyncAdminJobItem> _adminJobsData = new();
    private readonly GridControl _adminHistoryGrid = new();
    private readonly GridView _adminHistoryView = new();
    private readonly List<SyncAdminHistoryItem> _adminHistoryData = new();
    private bool _adminAccessDenied;

    private readonly System.Windows.Forms.Timer _refreshTimer = new();

    /// <summary>Parameterless constructor for Visual Studio Designer safety.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public BranchSyncStatusControl() : this(null, null, null, null, null, null, null, null, null)
    {
    }

    /// <summary>Runtime constructor resolving replication and outbox dependencies.</summary>
    public BranchSyncStatusControl(
        ISyncPacketDispatcher? syncDispatcher,
        IOutboxRepository? outboxRepository = null,
        IOutboxProcessor? outboxProcessor = null,
        ICircuitBreakerRegistry? circuitBreakerRegistry = null,
        ISyncConflictStagingStore? conflictStagingStore = null,
        INetworkConnectivityProbe? connectivityProbe = null,
        ISyncIngestionEngine? ingestionEngine = null,
        ICurrentSession? currentSession = null,
        IOptions<SyncTransportOptions>? transportOptions = null,
        IServiceScopeFactory? scopeFactory = null,
        ISyncAdministrationService? syncAdministrationService = null,
        ISyncAdminAuditStore? auditStore = null)
    {
        _syncDispatcher = syncDispatcher;
        _outboxRepository = outboxRepository;
        _outboxProcessor = outboxProcessor;
        _circuitBreakerRegistry = circuitBreakerRegistry;
        _conflictStagingStore = conflictStagingStore;
        _connectivityProbe = connectivityProbe;
        _ingestionEngine = ingestionEngine;
        _currentSession = currentSession;
        _transportOptions = transportOptions?.Value;
        _scopeFactory = scopeFactory;
        _syncAdministrationService = syncAdministrationService;
        _auditStore = auditStore ?? new JsonFileSyncAdminAuditStore();

        _onBatchCompleted = (_, _) =>
        {
            if (IsHandleCreated && !IsDisposed)
            {
                try { BeginInvoke(new Action(LoadMetricsAsync)); }
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) { }
            }
        };

        _onConnectivityChanged = (_, _) =>
        {
            if (IsHandleCreated && !IsDisposed)
            {
                try { BeginInvoke(new Action(LoadMetricsAsync)); }
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) { }
            }
        };

        Font = DesktopStyle.BodyFont;

        InitializeComponentTree();

        if (!DesignModeHelper.IsInDesignMode)
        {
            WireEvents();
            ConfigureTimer();
            LoadMetricsAsync();
        }
    }

    private void InitializeComponentTree()
    {
        SuspendLayout();

        _mainLayout.Dock = DockStyle.Fill;
        _mainLayout.RowCount = 3;
        _mainLayout.ColumnCount = 1;
        _mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(110, this)));
        _mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _mainLayout.Padding = new Padding(DesktopDpi.Scale(8, this));

        BuildHeaderPanel();
        BuildKpiCards();
        BuildTabs();

        _mainLayout.Controls.Add(_headerPanel, 0, 0);
        _mainLayout.Controls.Add(_kpiCardLayout, 0, 1);
        _mainLayout.Controls.Add(_tabControl, 0, 2);

        Controls.Add(_mainLayout);

        ResumeLayout(false);
    }

    private void BuildHeaderPanel()
    {
        _headerPanel.Dock = DockStyle.Fill;
        _headerPanel.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;

        _headerPanel.AutoSize = true;
        _headerPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var titleLabel = new LabelControl
        {
            Text = "Multi-Terminal Branch Replication & Delta-Sync Monitor",
            Font = DesktopStyle.PageHeaderFont,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };

        _btnPushNow.Text = "Push Now";
        _btnPushNow.Font = DesktopStyle.ButtonFontBold;
        _btnPushNow.TabIndex = 0;
        _btnResetBreaker.Text = "Reset Breaker";
        _btnResetBreaker.Font = DesktopStyle.ButtonFont;
        _btnResetBreaker.TabIndex = 1;
        _btnToggleNetwork.Text = "Toggle Network";
        _btnToggleNetwork.Font = DesktopStyle.ButtonFont;
        _btnToggleNetwork.TabIndex = 2;
        _btnRefresh.Text = "Refresh";
        _btnRefresh.Font = DesktopStyle.ButtonFont;
        _btnRefresh.TabIndex = 3;

        var actions = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 4,
            RowCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(0, DesktopDpi.Scale(4, this), 0, 0)
        };
        actions.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        foreach (var button in new[] { _btnPushNow, _btnResetBreaker, _btnToggleNetwork, _btnRefresh })
        {
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            button.AutoSize = true;
            button.Anchor = AnchorStyles.Left;
            button.MinimumSize = new Size(0, DesktopDpi.Scale(DesktopStyle.ToolbarControlHeight, this));
            button.Margin = new Padding(0, 0, DesktopDpi.Scale(DesktopStyle.ControlGap, this), 0);
            actions.Controls.Add(button);
        }

        _headerPanel.Controls.Add(actions);
        _headerPanel.Controls.Add(titleLabel);
    }

    private void BuildKpiCards()
    {
        _kpiCardLayout.Dock = DockStyle.Fill;
        _kpiCardLayout.RowCount = 1;
        _kpiCardLayout.ColumnCount = 5;
        for (int i = 0; i < 5; i++)
        {
            _kpiCardLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        }

        _kpiCardLayout.Controls.Add(CreateKpiCard("PENDING OUTBOX", _kpiOutboxPendingVal, "0"), 0, 0);
        _kpiCardLayout.Controls.Add(CreateKpiCard("CIRCUIT BREAKER", _kpiCircuitVal, IsStandaloneMode ? "N/A" : "CLOSED"), 1, 0);
        _kpiCardLayout.Controls.Add(CreateKpiCard("LAST HANDSHAKE", _kpiHandshakeVal, IsStandaloneMode ? "Local Only" : "Online"), 2, 0);
        _kpiCardLayout.Controls.Add(CreateKpiCard("REPLICATION MODE", _kpiModeVal, IsStandaloneMode ? "Standalone (Local Only)" : "Autonomous"), 3, 0);
        _kpiCardLayout.Controls.Add(CreateKpiCard("STAGED CONFLICTS", _kpiConflictsVal, "0"), 4, 0);
    }

    private PanelControl CreateKpiCard(string caption, LabelControl valueLabel, string initialValue)
    {
        var panel = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple,
            Padding = new Padding(DesktopDpi.Scale(8, this))
        };

        var captionLabel = new LabelControl
        {
            Text = caption,
            Font = DesktopStyle.CaptionFont,
            ForeColor = DesktopStyle.CaptionForeColor,
            Dock = DockStyle.Top,
            Padding = new Padding(DesktopDpi.Scale(4, this))
        };

        valueLabel.Text = initialValue;
        valueLabel.Font = DesktopStyle.CardValueFont;
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
        valueLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        valueLabel.Padding = new Padding(DesktopDpi.Scale(4, this));

        panel.Controls.Add(valueLabel);
        panel.Controls.Add(captionLabel);
        return panel;
    }

    private void BuildTabs()
    {
        _tabControl.Dock = DockStyle.Fill;

        // Tab 1: Multi-Terminal Replication Grid
        var pageTerminals = new XtraTabPage { Text = "Multi-Terminal Fleet Health" };
        BuildTerminalsGrid(pageTerminals);
        _tabControl.TabPages.Add(pageTerminals);

        // Tab 2: Conflict Review Staging Grid
        var pageConflicts = new XtraTabPage { Text = "Manager Conflict Review Staging" };
        BuildConflictsGrid(pageConflicts);
        _tabControl.TabPages.Add(pageConflicts);

        // Tab 3: Synchronization Administration
        var pageAdmin = new XtraTabPage { Text = "Sync Administration" };
        BuildAdministrationTab(pageAdmin);
        _tabControl.TabPages.Add(pageAdmin);
    }

    private void BuildAdministrationTab(XtraTabPage page)
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(DesktopDpi.Scale(8, this))
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(116, this)));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(38, this)));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));

        var summary = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 4
        };
        for (int i = 0; i < 4; i++)
        {
            summary.ColumnStyles.Add(new ColumnStyle(
                i % 2 == 0 ? SizeType.Absolute : SizeType.Percent,
                i % 2 == 0 ? DesktopDpi.Scale(150, this) : 50F));
        }

        for (int r = 0; r < 4; r++)
        {
            summary.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
        }

        AddAdminSummaryField(summary, "Deployment Mode:", _adminDeploymentVal, 0, 0);
        AddAdminSummaryField(summary, "Effective Mode:", _adminEffectiveVal, 2, 0);
        AddAdminSummaryField(summary, "Connection Status:", _adminConnectionVal, 0, 1);
        AddAdminSummaryField(summary, "Last Successful Sync:", _adminLastSyncVal, 2, 1);
        AddAdminSummaryField(summary, "Pending Jobs:", _adminPendingVal, 0, 2);
        AddAdminSummaryField(summary, "Failed Jobs:", _adminFailedVal, 2, 2);
        AddAdminSummaryField(summary, "Latest Failure Reason:", _adminFailureReasonVal, 0, 3);
        AddAdminSummaryField(summary, "Configuration:", _adminConfigNoticeVal, 2, 3);

        var toolbar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            Margin = new Padding(0, DesktopDpi.Scale(4, this), 0, DesktopDpi.Scale(4, this))
        };
        toolbar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DesktopDpi.Scale(220, this)));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        var reasonCaption = new LabelControl
        {
            Text = "Archive reason:",
            Font = DesktopStyle.BodyFont,
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 0, DesktopDpi.Scale(4, this), 0)
        };

        _txtArchiveReason.Dock = DockStyle.Fill;
        _txtArchiveReason.Font = DesktopStyle.BodyFont;
        _txtArchiveReason.TabIndex = 0;
        _txtArchiveReason.AccessibleName = "Archive reason";

        _btnAdminRetry.Text = "Retry Selected Job";
        _btnAdminRetry.Font = DesktopStyle.ButtonFontBold;
        _btnAdminRetry.Dock = DockStyle.Fill;
        _btnAdminRetry.AutoSize = true;
        _btnAdminRetry.TabIndex = 1;

        _btnAdminArchive.Text = "Archive Selected Job";
        _btnAdminArchive.Font = DesktopStyle.ButtonFont;
        _btnAdminArchive.Dock = DockStyle.Fill;
        _btnAdminArchive.AutoSize = true;
        _btnAdminArchive.TabIndex = 2;

        _adminStatusLabel.Text = "Ready.";
        _adminStatusLabel.Font = DesktopStyle.BodyFont;
        _adminStatusLabel.Dock = DockStyle.Fill;
        _adminStatusLabel.AutoSizeMode = LabelAutoSizeMode.None;
        _adminStatusLabel.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
        _adminStatusLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        toolbar.Controls.Add(reasonCaption, 0, 0);
        toolbar.Controls.Add(_txtArchiveReason, 1, 0);
        toolbar.Controls.Add(_btnAdminRetry, 2, 0);
        toolbar.Controls.Add(_btnAdminArchive, 3, 0);
        toolbar.Controls.Add(_adminStatusLabel, 4, 0);

        BuildAdminJobsGrid();
        BuildAdminHistoryGrid();

        root.Controls.Add(summary, 0, 0);
        root.Controls.Add(toolbar, 0, 1);
        root.Controls.Add(_adminJobsGrid, 0, 2);
        root.Controls.Add(_adminHistoryGrid, 0, 3);
        page.Controls.Add(root);
    }

    private void AddAdminSummaryField(TableLayoutPanel layout, string caption, LabelControl valueLabel, int column, int row)
    {
        var captionLabel = new LabelControl
        {
            Text = caption,
            Font = DesktopStyle.CaptionFont,
            ForeColor = DesktopStyle.CaptionForeColor,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Padding = new Padding(0, 0, DesktopDpi.Scale(4, this), 0)
        };
        captionLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        valueLabel.Text = "-";
        valueLabel.Font = DesktopStyle.BodyFont;
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.AutoSizeMode = LabelAutoSizeMode.None;
        valueLabel.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
        valueLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        layout.Controls.Add(captionLabel, column, row);
        layout.Controls.Add(valueLabel, column + 1, row);
    }

    private void BuildAdminJobsGrid()
    {
        _adminJobsGrid.Dock = DockStyle.Fill;
        _adminJobsGrid.MainView = _adminJobsView;
        _adminJobsGrid.ViewCollection.Add(_adminJobsView);

        _adminJobsView.OptionsBehavior.Editable = false;
        _adminJobsView.OptionsView.ShowGroupPanel = false;
        _adminJobsView.OptionsView.ColumnAutoWidth = true;
        _adminJobsView.RowHeight = DesktopDpi.Scale(28, this);
        _adminJobsView.ColumnPanelRowHeight = DesktopDpi.Scale(32, this);
        DesktopStyle.ApplyGridTypography(_adminJobsView);

        AddAdminColumn(nameof(SyncAdminJobItem.MessageType), "Message Type", 150);
        AddAdminColumn(nameof(SyncAdminJobItem.DeliveryStatus), "Delivery Status", 200);
        AddAdminColumn(nameof(SyncAdminJobItem.RawStatus), "Raw Status", 100);
        AddAdminColumn(nameof(SyncAdminJobItem.AttemptCount), "Attempts", 80);
        AddAdminColumn(nameof(SyncAdminJobItem.CreatedAt), "Created", 150);
        AddAdminColumn(nameof(SyncAdminJobItem.LastAttemptAt), "Last Attempt", 150);
        AddAdminColumn(nameof(SyncAdminJobItem.NextRetryAt), "Next Retry", 150);
        AddAdminColumn(nameof(SyncAdminJobItem.FailureReason), "Failure Reason", 260);
        AddAdminColumn(nameof(SyncAdminJobItem.JobId), "Job ID", 230);
        AddAdminColumn(nameof(SyncAdminJobItem.IsArchived), "Archived", 80);
        AddAdminColumn(nameof(SyncAdminJobItem.ArchivedReason), "Archive Reason", 180);

        _adminJobsGrid.DataSource = _adminJobsData;
        _adminJobsView.CustomDrawEmptyForeground += (_, e) =>
        {
            if (_adminJobsData.Count > 0) return;
            var message = _adminAccessDenied
                ? "Restricted: feature.branchsync.view is required to view synchronization jobs."
                : "No failed or dead-letter synchronization jobs.";
            DrawEmptyState(e.Graphics, e.Bounds, message);
        };
    }

    private void BuildAdminHistoryGrid()
    {
        _adminHistoryGrid.Dock = DockStyle.Fill;
        _adminHistoryGrid.MainView = _adminHistoryView;
        _adminHistoryGrid.ViewCollection.Add(_adminHistoryView);

        _adminHistoryView.OptionsBehavior.Editable = false;
        _adminHistoryView.OptionsView.ShowGroupPanel = false;
        _adminHistoryView.OptionsView.ColumnAutoWidth = true;
        _adminHistoryView.RowHeight = DesktopDpi.Scale(28, this);
        _adminHistoryView.ColumnPanelRowHeight = DesktopDpi.Scale(32, this);
        DesktopStyle.ApplyGridTypography(_adminHistoryView);

        AddAdminHistoryColumn(nameof(SyncAdminHistoryItem.Timestamp), "Timestamp", 150);
        AddAdminHistoryColumn(nameof(SyncAdminHistoryItem.Action), "Action", 110);
        AddAdminHistoryColumn(nameof(SyncAdminHistoryItem.MessageType), "Message Type", 150);
        AddAdminHistoryColumn(nameof(SyncAdminHistoryItem.JobId), "Job ID", 230);
        AddAdminHistoryColumn(nameof(SyncAdminHistoryItem.PreviousStatus), "Previous Status", 110);
        AddAdminHistoryColumn(nameof(SyncAdminHistoryItem.ResultingStatus), "Resulting Status", 110);
        AddAdminHistoryColumn(nameof(SyncAdminHistoryItem.Actor), "Actor", 150);
        AddAdminHistoryColumn(nameof(SyncAdminHistoryItem.Reason), "Reason", 200);
        AddAdminHistoryColumn(nameof(SyncAdminHistoryItem.Outcome), "Outcome", 240);

        _adminHistoryGrid.DataSource = _adminHistoryData;
        _adminHistoryView.CustomDrawEmptyForeground += (_, e) =>
        {
            if (_adminHistoryData.Count > 0) return;
            var message = _adminAccessDenied
                ? "Restricted: feature.branchsync.view is required to view synchronization history."
                : "No synchronization administration actions recorded yet.";
            DrawEmptyState(e.Graphics, e.Bounds, message);
        };
    }

    private static void DrawEmptyState(Graphics graphics, Rectangle bounds, string message)
    {
        using var font = new Font("Segoe UI", 10F, FontStyle.Regular);
        using var brush = new SolidBrush(Color.FromArgb(100, 116, 139));
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        graphics.DrawString(message, font, brush, bounds, format);
    }

    private void AddAdminColumn(string fieldName, string caption, int width)
    {
        var column = _adminJobsView.Columns.AddField(fieldName);
        column.Caption = caption;
        column.Visible = true;
        column.Width = DesktopDpi.Scale(width, this);
    }

    private void AddAdminHistoryColumn(string fieldName, string caption, int width)
    {
        var column = _adminHistoryView.Columns.AddField(fieldName);
        column.Caption = caption;
        column.Visible = true;
        column.Width = DesktopDpi.Scale(width, this);
    }

    private void BuildTerminalsGrid(XtraTabPage page)
    {
        _terminalsGrid.Dock = DockStyle.Fill;
        _terminalsGrid.MainView = _terminalsView;
        _terminalsGrid.ViewCollection.Add(_terminalsView);

        _terminalsView.OptionsBehavior.Editable = false;
        _terminalsView.OptionsView.ShowGroupPanel = false;
        _terminalsView.OptionsView.ColumnAutoWidth = true;
        _terminalsView.RowHeight = DesktopDpi.Scale(28, this);
        _terminalsView.ColumnPanelRowHeight = DesktopDpi.Scale(32, this);

        DesktopStyle.ApplyGridTypography(_terminalsView);

        var colCode = _terminalsView.Columns.AddField(nameof(TerminalSyncDisplayItem.TerminalCode));
        colCode.Caption = "Terminal";
        colCode.Visible = true;
        colCode.Width = DesktopDpi.Scale(120, this);

        var colName = _terminalsView.Columns.AddField(nameof(TerminalSyncDisplayItem.TerminalName));
        colName.Caption = "Workstation Name";
        colName.Visible = true;
        colName.Width = DesktopDpi.Scale(180, this);

        var colRole = _terminalsView.Columns.AddField(nameof(TerminalSyncDisplayItem.TerminalRole));
        colRole.Caption = "Role";
        colRole.Visible = true;
        colRole.Width = DesktopDpi.Scale(120, this);

        var colQueue = _terminalsView.Columns.AddField(nameof(TerminalSyncDisplayItem.OutboxQueueDepth));
        colQueue.Caption = "Outbox Queue";
        colQueue.Visible = true;
        colQueue.Width = DesktopDpi.Scale(100, this);

        var colHandshake = _terminalsView.Columns.AddField(nameof(TerminalSyncDisplayItem.LastHandshake));
        colHandshake.Caption = "Link Status";
        colHandshake.Visible = true;
        colHandshake.Width = DesktopDpi.Scale(140, this);

        var colAck = _terminalsView.Columns.AddField(nameof(TerminalSyncDisplayItem.LastAckReceived));
        colAck.Caption = "Last Confirmed ACK";
        colAck.Visible = true;
        colAck.Width = DesktopDpi.Scale(160, this);

        var colCircuit = _terminalsView.Columns.AddField(nameof(TerminalSyncDisplayItem.CircuitBreakerState));
        colCircuit.Caption = "Circuit Breaker";
        colCircuit.Visible = true;
        colCircuit.Width = DesktopDpi.Scale(120, this);

        var colMode = _terminalsView.Columns.AddField(nameof(TerminalSyncDisplayItem.ReplicationMode));
        colMode.Caption = "Replication Mode";
        colMode.Visible = true;
        colMode.Width = DesktopDpi.Scale(160, this);

        var colHealth = _terminalsView.Columns.AddField(nameof(TerminalSyncDisplayItem.HealthStatus));
        colHealth.Caption = "Health Status";
        colHealth.Visible = true;
        colHealth.Width = DesktopDpi.Scale(120, this);

        StatusBadgeStyler.Apply(_terminalsView, colCircuit, s => string.Equals(s, "Closed", StringComparison.OrdinalIgnoreCase));
        StatusBadgeStyler.Apply(_terminalsView, colHealth, s => string.Equals(s, "Healthy", StringComparison.OrdinalIgnoreCase));

        _terminalsGrid.DataSource = _terminalsData;
        page.Controls.Add(_terminalsGrid);
    }

    private void BuildConflictsGrid(XtraTabPage page)
    {
        var panel = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
        };

        var toolbar = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = DesktopDpi.Scale(DesktopStyle.ToolbarHeight, this),
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
        };

        var btnH = DesktopDpi.Scale(DesktopStyle.ToolbarControlHeight, this);
        _btnApproveConflict.Text = "Approve (LWW)";
        _btnApproveConflict.Font = DesktopStyle.ButtonFontBold;
        _btnApproveConflict.Size = new Size(DesktopDpi.Scale(130, this), btnH);
        _btnApproveConflict.Location = new Point(DesktopDpi.Scale(8, this), DesktopDpi.Scale(6, this));

        _btnRejectConflict.Text = "Reject Incoming";
        _btnRejectConflict.Font = DesktopStyle.ButtonFont;
        _btnRejectConflict.Size = new Size(DesktopDpi.Scale(130, this), btnH);
        _btnRejectConflict.Location = new Point(_btnApproveConflict.Right + DesktopDpi.Scale(8, this), DesktopDpi.Scale(6, this));

        toolbar.Controls.Add(_btnApproveConflict);
        toolbar.Controls.Add(_btnRejectConflict);

        _conflictsGrid.Dock = DockStyle.Fill;
        _conflictsGrid.MainView = _conflictsView;
        _conflictsGrid.ViewCollection.Add(_conflictsView);

        _conflictsView.OptionsBehavior.Editable = false;
        _conflictsView.OptionsView.ShowGroupPanel = false;
        _conflictsView.OptionsView.ColumnAutoWidth = true;
        _conflictsView.RowHeight = DesktopDpi.Scale(28, this);
        _conflictsView.ColumnPanelRowHeight = DesktopDpi.Scale(32, this);

        DesktopStyle.ApplyGridTypography(_conflictsView);

        var colEntityKind = _conflictsView.Columns.AddField(nameof(StagedConflictDisplayItem.EntityKind));
        colEntityKind.Caption = "Entity Kind";
        colEntityKind.Visible = true;
        colEntityKind.Width = DesktopDpi.Scale(140, this);

        var colEntityId = _conflictsView.Columns.AddField(nameof(StagedConflictDisplayItem.EntityId));
        colEntityId.Caption = "Entity Identifier";
        colEntityId.Visible = true;
        colEntityId.Width = DesktopDpi.Scale(160, this);

        var colTerminal = _conflictsView.Columns.AddField(nameof(StagedConflictDisplayItem.TerminalId));
        colTerminal.Caption = "Terminal Origin";
        colTerminal.Visible = true;
        colTerminal.Width = DesktopDpi.Scale(120, this);

        var colIncoming = _conflictsView.Columns.AddField(nameof(StagedConflictDisplayItem.IncomingValue));
        colIncoming.Caption = "Incoming Proposed";
        colIncoming.Visible = true;
        colIncoming.Width = DesktopDpi.Scale(120, this);

        var colCurrent = _conflictsView.Columns.AddField(nameof(StagedConflictDisplayItem.CurrentValue));
        colCurrent.Caption = "Current Target";
        colCurrent.Visible = true;
        colCurrent.Width = DesktopDpi.Scale(120, this);

        var colReason = _conflictsView.Columns.AddField(nameof(StagedConflictDisplayItem.ConflictReason));
        colReason.Caption = "Conflict Reason";
        colReason.Visible = true;
        colReason.Width = DesktopDpi.Scale(220, this);

        var colDetected = _conflictsView.Columns.AddField(nameof(StagedConflictDisplayItem.DetectedAt));
        colDetected.Caption = "Detected At";
        colDetected.Visible = true;
        colDetected.Width = DesktopDpi.Scale(140, this);

        _conflictsGrid.DataSource = _conflictsData;
        _conflictsView.CustomDrawEmptyForeground += (_, e) =>
        {
            if (_conflictsData.Count > 0) return;
            DrawEmptyState(e.Graphics, e.Bounds, "No staged conflicts awaiting manager review.");
        };

        panel.Controls.Add(_conflictsGrid);
        panel.Controls.Add(toolbar);
        page.Controls.Add(panel);
    }

    private void WireEvents()
    {
        _btnPushNow.Click += (_, _) =>
        {
            _outboxProcessor?.TriggerImmediate();
            LoadMetricsAsync();
        };

        _btnResetBreaker.Click += (_, _) =>
        {
            _syncDispatcher?.ResetCircuitBreaker();
            LoadMetricsAsync();
        };

        _btnToggleNetwork.Click += (_, _) =>
        {
            if (_connectivityProbe != null)
            {
                _connectivityProbe.SetConnected(!_connectivityProbe.IsConnected);
            }
            LoadMetricsAsync();
        };

        _btnRefresh.Click += async (_, _) => await RefreshManuallyAsync();

        _btnAdminRetry.Click += async (_, _) => await HandleAdminRetryAsync();
        _btnAdminArchive.Click += async (_, _) => await HandleAdminArchiveAsync();

        _btnApproveConflict.Click += async (_, _) =>
        {
            var selected = GetSelectedConflict();
            if (selected != null)
            {
                var resolverId = _currentSession?.UserId ?? Guid.Empty;
                if (_ingestionEngine != null)
                {
                    await _ingestionEngine.ResolveStagedConflictAsync(
                        selected.ConflictId,
                        SyncConflictStatus.ApprovedManagerLww,
                        resolverId,
                        "Manager approved via Back-Office Sync Monitor.");
                }
                else if (_conflictStagingStore != null)
                {
                    await _conflictStagingStore.ResolveConflictAsync(
                        selected.ConflictId,
                        SyncConflictStatus.ApprovedManagerLww,
                        resolverId,
                        "Manager approved via Back-Office Sync Monitor.");
                }
                LoadMetricsAsync();
            }
        };

        _btnRejectConflict.Click += async (_, _) =>
        {
            var selected = GetSelectedConflict();
            if (selected != null)
            {
                var resolverId = _currentSession?.UserId ?? Guid.Empty;
                if (_ingestionEngine != null)
                {
                    await _ingestionEngine.ResolveStagedConflictAsync(
                        selected.ConflictId,
                        SyncConflictStatus.RejectedManager,
                        resolverId,
                        "Manager rejected via Back-Office Sync Monitor.");
                }
                else if (_conflictStagingStore != null)
                {
                    await _conflictStagingStore.ResolveConflictAsync(
                        selected.ConflictId,
                        SyncConflictStatus.RejectedManager,
                        resolverId,
                        "Manager rejected via Back-Office Sync Monitor.");
                }
                LoadMetricsAsync();
            }
        };

        if (_outboxProcessor != null)
        {
            _outboxProcessor.BatchCompleted += _onBatchCompleted;
        }

        if (_connectivityProbe != null)
        {
            _connectivityProbe.ConnectivityChanged += _onConnectivityChanged;
        }
    }

    private void ConfigureTimer()
    {
        _refreshTimer.Interval = 5000;
        _refreshTimer.Tick += (_, _) => LoadMetricsAsync();
        _refreshTimer.Start();
    }

    private StagedConflictDisplayItem? GetSelectedConflict()
    {
        var row = _conflictsView.GetFocusedRow();
        return row as StagedConflictDisplayItem;
    }

    /// <summary>Refreshes status and metrics asynchronously from the underlying persistence services.</summary>
    public async void LoadMetricsAsync()
    {
        await LoadMetricsInternalAsync(showRefreshFeedback: false);
    }

    private async Task RefreshManuallyAsync()
    {
        if (DesignModeHelper.IsInDesignMode || IsDisposed) return;

        _btnRefresh.Enabled = false;
        SetAdminStatus("Refreshing synchronization status...", isError: false);
        try
        {
            await LoadMetricsInternalAsync(showRefreshFeedback: true);
        }
        finally
        {
            if (!IsDisposed)
            {
                _btnRefresh.Enabled = true;
            }
        }
    }

    private async Task LoadMetricsInternalAsync(bool showRefreshFeedback)
    {
        if (DesignModeHelper.IsInDesignMode || IsDisposed) return;

        try
        {
            // 1. Outbox Statistics
            int pendingCount = 0;
            if (_outboxRepository != null)
            {
                var stats = await _outboxRepository.GetStatisticsAsync().ConfigureAwait(false);
                pendingCount = stats.PendingCount + stats.RetryScheduledCount;
            }

            // 2. Handshake & Circuit Breaker Status
            var handshakeStatus = _syncDispatcher?.GetHandshakeStatus();
            var isConnected = _connectivityProbe?.IsConnected ?? true;

            // 3. Staged Conflicts
            int conflictCount = 0;
            IReadOnlyList<SyncConflictRecord> conflicts = Array.Empty<SyncConflictRecord>();
            if (_conflictStagingStore != null)
            {
                conflicts = await _conflictStagingStore.GetPendingConflictsAsync().ConfigureAwait(false);
                conflictCount = conflicts.Count;
            }

            // Update UI on main thread
            if (IsHandleCreated && !IsDisposed)
            {
                Invoke(() =>
                {
                    UpdateKpis(pendingCount, handshakeStatus, isConnected, conflictCount);
                    UpdateTerminalsGrid(pendingCount, handshakeStatus, isConnected);
                    UpdateConflictsGrid(conflicts);
                });
            }

            // 4. Synchronization Administration snapshot (authorization enforced by the service)
            var adminSnapshot = await GetAdministrationSnapshotAsync().ConfigureAwait(false);
            if (adminSnapshot != null && IsHandleCreated && !IsDisposed)
            {
                Invoke(() => ApplyAdminSnapshot(adminSnapshot));
            }

            if (showRefreshFeedback && !_adminAccessDenied)
            {
                SetAdminStatus($"Refreshed at {DateTime.Now:HH:mm:ss}.", isError: false);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            System.Diagnostics.Trace.TraceWarning($"[BranchSyncStatusControl] Failed to refresh sync metrics: {ex.Message}");
            if (showRefreshFeedback)
            {
                SetAdminStatus($"Refresh failed: {ex.Message}", isError: true);
            }
        }
    }

    private async Task<SyncAdministrationSnapshot?> GetAdministrationSnapshotAsync()
    {
        if (_syncAdministrationService != null)
        {
            return await _syncAdministrationService.GetSnapshotAsync().ConfigureAwait(false);
        }

        if (_scopeFactory == null)
        {
            return null;
        }

        using var scope = _scopeFactory.CreateScope();
        var service = CreateAdministrationService(scope);
        return await service.GetSnapshotAsync().ConfigureAwait(false);
    }

    private async Task<SyncAdminOperationResult> ExecuteAdminOperationAsync(
        Func<ISyncAdministrationService, Task<SyncAdminOperationResult>> operation)
    {
        if (_syncAdministrationService != null)
        {
            return await operation(_syncAdministrationService).ConfigureAwait(false);
        }

        if (_scopeFactory == null)
        {
            return new SyncAdminOperationResult(
                false,
                "Synchronization administration is unavailable: service scope is not configured.");
        }

        using var scope = _scopeFactory.CreateScope();
        var service = CreateAdministrationService(scope);
        return await operation(service).ConfigureAwait(false);
    }

    private ISyncAdministrationService CreateAdministrationService(IServiceScope scope)
    {
        var outboxRepo = scope.ServiceProvider.GetService<IOutboxRepository>() ?? _outboxRepository;
        var featurePolicy = scope.ServiceProvider.GetService<IFeatureAuthorizationPolicy>();
        return new SyncAdministrationService(
            outboxRepo,
            featurePolicy,
            _currentSession,
            _auditStore,
            _transportOptions,
            _syncDispatcher,
            _connectivityProbe);
    }

    private async Task HandleAdminRetryAsync()
    {
        try
        {
            if (_adminJobsView.GetFocusedRow() is not SyncAdminJobItem job)
            {
                SetAdminStatus("Select a failed or dead-letter job to retry.", isError: true);
                return;
            }

            var result = await ExecuteAdminOperationAsync(service => service.RetryJobAsync(job.JobId));
            SetAdminStatus(result.Message, isError: !result.Succeeded);
            await RefreshAdministrationAsync();
        }
        catch (Exception ex)
        {
            SetAdminStatus($"Retry request failed: {ex.Message}", isError: true);
        }
    }

    private async Task HandleAdminArchiveAsync()
    {
        try
        {
            if (_adminJobsView.GetFocusedRow() is not SyncAdminJobItem job)
            {
                SetAdminStatus("Select a failed or dead-letter job to archive.", isError: true);
                return;
            }

            var reason = _txtArchiveReason.Text;
            var result = await ExecuteAdminOperationAsync(service => service.ArchiveJobAsync(job.JobId, reason));
            SetAdminStatus(result.Message, isError: !result.Succeeded);
            if (result.Succeeded)
            {
                _txtArchiveReason.Text = string.Empty;
            }

            await RefreshAdministrationAsync();
        }
        catch (Exception ex)
        {
            SetAdminStatus($"Archival failed: {ex.Message}", isError: true);
        }
    }

    private async Task RefreshAdministrationAsync()
    {
        try
        {
            var snapshot = await GetAdministrationSnapshotAsync().ConfigureAwait(false);
            if (snapshot != null && IsHandleCreated && !IsDisposed)
            {
                Invoke(() => ApplyAdminSnapshot(snapshot));
            }
        }
        catch (Exception ex)
        {
            SetAdminStatus($"Unable to refresh synchronization administration: {ex.Message}", isError: true);
        }
    }

    private void SetAdminStatus(string message, bool isError)
    {
        if (IsDisposed)
        {
            return;
        }

        void Apply()
        {
            _adminStatusLabel.Text = message;
            _adminStatusLabel.ForeColor = isError ? Color.FromArgb(192, 57, 43) : Color.FromArgb(39, 174, 96);
        }

        if (InvokeRequired && IsHandleCreated)
        {
            try { Invoke(Apply); }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }
        else
        {
            Apply();
        }
    }

    private void ApplyAdminSnapshot(SyncAdministrationSnapshot? snapshot)
    {
        if (IsDisposed)
        {
            return;
        }

        if (snapshot == null)
        {
            _adminAccessDenied = false;
            _adminDeploymentVal.Text = "Unavailable";
            _adminEffectiveVal.Text = "Unavailable";
            _adminConnectionVal.Text = "Unavailable";
            _adminLastSyncVal.Text = "Unavailable";
            _adminPendingVal.Text = "-";
            _adminFailedVal.Text = "-";
            _adminFailureReasonVal.Text = "Unavailable";
            _adminConfigNoticeVal.Text = "Synchronization administration service is not available.";
            _adminJobsData.Clear();
            _adminHistoryData.Clear();
            _adminJobsView.RefreshData();
            _adminHistoryView.RefreshData();
            _btnAdminRetry.Enabled = false;
            _btnAdminArchive.Enabled = false;
            _txtArchiveReason.Enabled = false;
            return;
        }

        if (snapshot.AccessDenied)
        {
            _adminAccessDenied = true;
            _adminDeploymentVal.Text = "Access denied";
            _adminEffectiveVal.Text = "Access denied";
            _adminConnectionVal.Text = "Access denied";
            _adminLastSyncVal.Text = "Access denied";
            _adminPendingVal.Text = "-";
            _adminFailedVal.Text = "-";
            _adminFailureReasonVal.Text = "Access denied";
            _adminConfigNoticeVal.Text = snapshot.AccessMessage;
            _adminJobsData.Clear();
            _adminHistoryData.Clear();
            _adminJobsView.RefreshData();
            _adminHistoryView.RefreshData();
            _btnAdminRetry.Enabled = false;
            _btnAdminArchive.Enabled = false;
            _txtArchiveReason.Enabled = false;
            SetAdminStatus(snapshot.AccessMessage, isError: true);
            return;
        }

        _adminAccessDenied = false;
        _adminDeploymentVal.Text = snapshot.DeploymentMode;
        _adminEffectiveVal.Text = snapshot.EffectiveMode;
        _adminConnectionVal.Text = snapshot.ConnectionStatus;
        _adminLastSyncVal.Text = snapshot.LastSuccessfulSync;
        _adminPendingVal.Text = snapshot.PendingJobCount.ToString();
        _adminFailedVal.Text = snapshot.ArchivedFailedJobCount > 0
            ? $"{snapshot.FailedJobCount} ({snapshot.ArchivedFailedJobCount} archived)"
            : snapshot.FailedJobCount.ToString();
        _adminFailureReasonVal.Text = snapshot.FailureReason;
        _adminConfigNoticeVal.Text = string.IsNullOrWhiteSpace(snapshot.ConfigurationNotice)
            ? "-"
            : snapshot.ConfigurationNotice;

        _adminJobsData.Clear();
        _adminJobsData.AddRange(snapshot.Jobs);
        _adminJobsView.RefreshData();

        _adminHistoryData.Clear();
        _adminHistoryData.AddRange(snapshot.History);
        _adminHistoryView.RefreshData();

        _btnAdminRetry.Enabled = snapshot.CanRetry;
        _btnAdminArchive.Enabled = snapshot.CanArchive;
        _txtArchiveReason.Enabled = snapshot.CanArchive;
    }

    private void UpdateKpis(int pendingCount, SyncHandshakeStatus? handshake, bool isConnected, int conflictCount)
    {
        _kpiOutboxPendingVal.Text = pendingCount.ToString();

        if (IsStandaloneMode)
        {
            _kpiCircuitVal.Text = "N/A";
            _kpiCircuitVal.ForeColor = Color.FromArgb(127, 140, 141);
            _kpiHandshakeVal.Text = "Local Only";
            _kpiModeVal.Text = "Standalone (Local Only)";
            _kpiModeVal.ForeColor = Color.FromArgb(127, 140, 141);
            _kpiConflictsVal.Text = conflictCount.ToString();
            _kpiConflictsVal.ForeColor = conflictCount == 0 ? Color.Black : Color.FromArgb(192, 57, 43);
            return;
        }

        var cbState = handshake?.CircuitBreakerState ?? "Closed";
        _kpiCircuitVal.Text = cbState.ToUpperInvariant();
        _kpiCircuitVal.ForeColor = cbState.Equals("Closed", StringComparison.OrdinalIgnoreCase)
            ? Color.FromArgb(39, 174, 96)
            : cbState.Equals("HalfOpen", StringComparison.OrdinalIgnoreCase)
                ? Color.FromArgb(243, 156, 18)
                : Color.FromArgb(192, 57, 43);

        if (handshake?.LastHandshakeUtc != null)
        {
            var diff = DateTimeOffset.UtcNow - handshake.LastHandshakeUtc.Value;
            _kpiHandshakeVal.Text = diff.TotalSeconds < 60
                ? $"{Math.Max(0, (int)diff.TotalSeconds)}s ago"
                : BusinessTimeFormatter.Format(handshake.LastHandshakeUtc.Value);
        }
        else
        {
            _kpiHandshakeVal.Text = isConnected ? "Ready" : "Offline";
        }

        _kpiModeVal.Text = isConnected ? "Online Push" : "Autonomous";
        _kpiModeVal.ForeColor = isConnected ? Color.FromArgb(39, 174, 96) : Color.FromArgb(230, 126, 34);

        _kpiConflictsVal.Text = conflictCount.ToString();
        _kpiConflictsVal.ForeColor = conflictCount == 0 ? Color.Black : Color.FromArgb(192, 57, 43);
    }

    private void UpdateTerminalsGrid(int pendingCount, SyncHandshakeStatus? handshake, bool isConnected)
    {
        _terminalsData.Clear();

        var localCircuit = IsStandaloneMode ? "N/A" : handshake?.CircuitBreakerState ?? "Closed";
        var localMode = IsStandaloneMode
            ? "Standalone (Local Only)"
            : isConnected ? "Online Delta Push" : "Autonomous Offline";
        var localHealth = IsStandaloneMode
            ? "Local Only"
            : isConnected && localCircuit.Equals("Closed", StringComparison.OrdinalIgnoreCase)
                ? "Healthy"
                : !isConnected ? "Autonomous-Offline" : "Degraded";

        var linkStatus = IsStandaloneMode
            ? "Standalone (Local Only)"
            : isConnected ? "Connected (Local Link)" : "Offline (Link Down)";
        var lastAckStr = IsStandaloneMode
            ? "N/A (Local Only)"
            : handshake?.LastHandshakeUtc is { } ack ? BusinessTimeFormatter.Format(ack) : (isConnected ? "Pending" : "None");

        _terminalsData.Add(new TerminalSyncDisplayItem
        {
            TerminalCode = "POS-01",
            TerminalName = "Front Counter Cashier",
            TerminalRole = "Primary Till",
            OutboxQueueDepth = pendingCount,
            LastHandshake = linkStatus,
            LastAckReceived = lastAckStr,
            CircuitBreakerState = localCircuit,
            ReplicationMode = localMode,
            HealthStatus = localHealth
        });

        _terminalsData.Add(new TerminalSyncDisplayItem
        {
            TerminalCode = "POS-02",
            TerminalName = "Drive-Thru / Takeaway",
            TerminalRole = "Secondary Till",
            OutboxQueueDepth = 0,
            LastHandshake = "No remote telemetry",
            LastAckReceived = "No remote telemetry",
            CircuitBreakerState = "Unknown",
            ReplicationMode = "Unmonitored (Local Only)",
            HealthStatus = "Unknown"
        });

        _terminalsData.Add(new TerminalSyncDisplayItem
        {
            TerminalCode = "POS-03",
            TerminalName = "Patio / Mobile Terminal",
            TerminalRole = "Mobile POS",
            OutboxQueueDepth = 0,
            LastHandshake = "No remote telemetry",
            LastAckReceived = "No remote telemetry",
            CircuitBreakerState = "Unknown",
            ReplicationMode = "Unmonitored (Local Only)",
            HealthStatus = "Unknown"
        });

        _terminalsView.RefreshData();
    }

    private void UpdateConflictsGrid(IReadOnlyList<SyncConflictRecord> conflicts)
    {
        _conflictsData.Clear();
        foreach (var c in conflicts)
        {
            _conflictsData.Add(new StagedConflictDisplayItem
            {
                ConflictId = c.ConflictId,
                EntityKind = c.EntityKind,
                EntityId = c.EntityId,
                TerminalId = c.SourceTerminalId.ToString()[..8],
                IncomingValue = c.IncomingValue,
                CurrentValue = c.CurrentValue,
                ConflictReason = c.ConflictReason,
                DetectedAt = BusinessTimeFormatter.Format(c.DetectedAtUtc),
                Status = c.Status.ToString()
            });
        }

        _conflictsView.RefreshData();
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _refreshTimer.Stop();
            _refreshTimer.Dispose();

            if (_outboxProcessor != null)
            {
                _outboxProcessor.BatchCompleted -= _onBatchCompleted;
            }

            if (_connectivityProbe != null)
            {
                _connectivityProbe.ConnectivityChanged -= _onConnectivityChanged;
            }
        }
        base.Dispose(disposing);
    }
}
