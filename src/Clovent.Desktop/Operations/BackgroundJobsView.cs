using System.ComponentModel;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Restaurant;
using Clovent.Desktop.Sessions;
using Clovent.Desktop.Sync;
using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Sync;
using Clovent.Restaurant.Application.Outbox;
using Clovent.Restaurant.Outbox;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Clovent.Desktop.Operations;

/// <summary>
/// Read-only display row for a background outbox / synchronization job in <see cref="BackgroundJobsView"/>.
/// Financial payloads are never editable through this view and undelivered jobs are never labelled Completed.
/// </summary>
public sealed class BackgroundJobRow
{
    /// <summary>Outbox message / job identifier.</summary>
    public Guid JobId { get; init; }

    /// <summary>Outbox message type discriminator.</summary>
    public string MessageType { get; init; } = string.Empty;

    /// <summary>Raw persisted status name.</summary>
    public string RawStatus { get; init; } = string.Empty;

    /// <summary>Honest delivery status description.</summary>
    public string DeliveryStatus { get; init; } = string.Empty;

    /// <summary>Number of processing attempts recorded.</summary>
    public int AttemptCount { get; init; }

    /// <summary>Formatted creation timestamp (UTC).</summary>
    public string CreatedAt { get; init; } = string.Empty;

    /// <summary>Parsed creation timestamp used for date filtering.</summary>
    [Browsable(false)]
    public DateTimeOffset? CreatedAtUtc { get; init; }

    /// <summary>Formatted last attempt timestamp or "None".</summary>
    public string LastAttemptAt { get; init; } = string.Empty;

    /// <summary>Formatted next scheduled retry timestamp or "None".</summary>
    public string NextRetryAt { get; init; } = string.Empty;

    /// <summary>Failure reason / last error text.</summary>
    public string FailureReason { get; init; } = string.Empty;

    /// <summary>Whether an authorized archival audit decision exists for this job.</summary>
    public bool IsArchived { get; init; }

    /// <summary>Mandatory reason recorded when archived.</summary>
    public string ArchivedReason { get; init; } = string.Empty;

    /// <summary>Administrator who archived this job.</summary>
    public string ArchivedBy { get; init; } = string.Empty;

    /// <summary>Timestamp of archival decision (UTC).</summary>
    public string ArchivedAt { get; init; } = string.Empty;

    /// <summary>Optional aggregate / order reference text when available.</summary>
    public string ReferenceId { get; init; } = string.Empty;
}

/// <summary>
/// Back Office Background Jobs Management workspace.
/// Reuses <see cref="ISyncAdministrationService"/>, <see cref="IOutboxRepository"/>, and
/// <see cref="OperationsHealthForm"/> to monitor background jobs, inspect read-only details,
/// filter by status/type/date/order reference, trigger authorized Retry / Archive (with mandatory reason),
/// and export visible rows to Excel (.xlsx).
/// </summary>
[DesignerCategory("Code")]
public sealed class BackgroundJobsView : XtraUserControl
{
    private readonly IServiceScopeFactory? _scopeFactory;
    private readonly ISyncAdministrationService? _syncAdministrationService;
    private readonly IOutboxRepository? _outboxRepository;
    private readonly ICurrentSession? _currentSession;
    private readonly SyncTransportOptions? _transportOptions;
    private readonly ISyncAdminAuditStore _auditStore;
    private readonly ISyncPacketDispatcher? _syncDispatcher;
    private readonly INetworkConnectivityProbe? _connectivityProbe;

    private readonly LabelControl _subtitleLabel = new();
    private readonly LabelControl _accessBannerLabel = new();
    private readonly LabelControl _kpiPendingVal = new();
    private readonly LabelControl _kpiFailedVal = new();
    private readonly LabelControl _kpiArchivedVal = new();
    private readonly LabelControl _kpiModeVal = new();
    private readonly LabelControl _kpiShownVal = new();

    private readonly ComboBoxEdit _statusFilter = new();
    private readonly ComboBoxEdit _typeFilter = new();
    private readonly DateEdit _fromDateFilter = new();
    private readonly DateEdit _toDateFilter = new();
    private readonly TextEdit _searchFilter = new();
    private readonly SimpleButton _clearFiltersButton = new();

    private readonly GridControl _gridControl = new();
    private readonly GridView _gridView = new();
    private readonly MemoEdit _detailsMemo = new();
    private readonly LabelControl _detailsHeaderLabel = new();

    private readonly SimpleButton _refreshButton = new();
    private readonly SimpleButton _retryButton = new();
    private readonly SimpleButton _archiveButton = new();
    private readonly SimpleButton _exportExcelButton = new();
    private readonly SimpleButton _openHealthButton = new();

    private List<BackgroundJobRow> _allRows = [];
    private List<BackgroundJobRow> _filteredRows = [];
    private SyncAdministrationSnapshot? _lastSnapshot;
    private bool _suppressFilterEvents;
    private bool _isLoading;

    /// <summary>Underlying DevExpress grid control exposed for verification/testing.</summary>
    public GridControl JobsGrid => _gridControl;

    /// <summary>Designer parameterless constructor.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public BackgroundJobsView() : this(null, null, null, null, null, null, null, null)
    {
    }

    /// <summary>Runtime DI constructor.</summary>
    public BackgroundJobsView(
        IServiceScopeFactory? scopeFactory = null,
        ISyncAdministrationService? syncAdministrationService = null,
        IOutboxRepository? outboxRepository = null,
        ICurrentSession? currentSession = null,
        IOptions<SyncTransportOptions>? transportOptions = null,
        ISyncAdminAuditStore? auditStore = null,
        ISyncPacketDispatcher? syncDispatcher = null,
        INetworkConnectivityProbe? connectivityProbe = null)
    {
        _scopeFactory = scopeFactory;
        _syncAdministrationService = syncAdministrationService;
        _outboxRepository = outboxRepository;
        _currentSession = currentSession;
        _transportOptions = transportOptions?.Value;
        _auditStore = auditStore ?? new JsonFileSyncAdminAuditStore();
        _syncDispatcher = syncDispatcher;
        _connectivityProbe = connectivityProbe;

        Font = new Font("Segoe UI", 9.5F);
        BuildLayout();
        ApplyActionState();

        Load += async (_, _) => await RefreshAsync();
    }

    private void BuildLayout()
    {
        var pad = DesktopDpi.Scale(12, this);
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(pad),
            Margin = new Padding(0)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // 0: Header
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // 1: Access / Policy Banner
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(76, this))); // 2: KPIs
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // 3: Filters
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // 4: Grid + Details split
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // 5: Action buttons

        // 0. Header
        var header = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, DesktopDpi.Scale(6, this))
        };
        var title = new LabelControl
        {
            Text = "BACKGROUND JOBS MANAGEMENT",
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42)
        };
        _subtitleLabel.Text = "Transactional outbox and synchronization job monitoring. Financial payloads are strictly read-only; undelivered jobs are never marked Completed manually.";
        _subtitleLabel.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        _subtitleLabel.ForeColor = Color.FromArgb(100, 116, 139);
        header.Controls.Add(title);
        header.Controls.Add(_subtitleLabel);

        // 1. Access / Notice Banner
        _accessBannerLabel.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _accessBannerLabel.Dock = DockStyle.Fill;
        _accessBannerLabel.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _accessBannerLabel.Appearance.ForeColor = Color.FromArgb(153, 27, 27);
        _accessBannerLabel.Appearance.BackColor = Color.FromArgb(254, 242, 242);
        _accessBannerLabel.Appearance.Options.UseFont = true;
        _accessBannerLabel.Appearance.Options.UseForeColor = true;
        _accessBannerLabel.Appearance.Options.UseBackColor = true;
        _accessBannerLabel.Padding = new Padding(DesktopDpi.Scale(8, this));
        _accessBannerLabel.Margin = new Padding(0, 0, 0, DesktopDpi.Scale(6, this));
        _accessBannerLabel.Visible = false;

        // 2. KPI Cards
        var kpiLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, DesktopDpi.Scale(6, this))
        };
        for (var i = 0; i < 5; i++)
        {
            kpiLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        }
        kpiLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        kpiLayout.Controls.Add(CreateKpiCard("Pending / Retry", _kpiPendingVal, Color.FromArgb(30, 64, 175)), 0, 0);
        kpiLayout.Controls.Add(CreateKpiCard("Failed / Dead Letter", _kpiFailedVal, Color.FromArgb(185, 28, 28)), 1, 0);
        kpiLayout.Controls.Add(CreateKpiCard("Archived (Audit)", _kpiArchivedVal, Color.FromArgb(100, 116, 139)), 2, 0);
        kpiLayout.Controls.Add(CreateKpiCard("Effective Mode", _kpiModeVal, Color.FromArgb(15, 23, 42)), 3, 0);
        kpiLayout.Controls.Add(CreateKpiCard("Rows Shown", _kpiShownVal, Color.FromArgb(22, 101, 52)), 4, 0);

        // 3. Filters Panel
        var filterPanel = new PanelControl
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(DesktopDpi.Scale(8, this)),
            Margin = new Padding(0, 0, 0, DesktopDpi.Scale(6, this)),
            AutoSize = true
        };
        var filterFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoSize = true,
            Margin = new Padding(0)
        };

        _statusFilter.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _statusFilter.Properties.Items.AddRange(["All", "Failed", "DeadLetter", "Archived", "Pending", "Processing", "RetryScheduled"]);
        _statusFilter.SelectedIndex = 0;
        _statusFilter.Width = DesktopDpi.Scale(130, this);
        _statusFilter.SelectedIndexChanged += (_, _) => ApplyFilters();

        _typeFilter.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _typeFilter.Properties.Items.Add("All");
        _typeFilter.SelectedIndex = 0;
        _typeFilter.Width = DesktopDpi.Scale(170, this);
        _typeFilter.SelectedIndexChanged += (_, _) => ApplyFilters();

        _fromDateFilter.Properties.NullText = "From date";
        _fromDateFilter.Properties.ShowClear = true;
        _fromDateFilter.Width = DesktopDpi.Scale(125, this);
        _fromDateFilter.EditValueChanged += (_, _) => ApplyFilters();

        _toDateFilter.Properties.NullText = "To date";
        _toDateFilter.Properties.ShowClear = true;
        _toDateFilter.Width = DesktopDpi.Scale(125, this);
        _toDateFilter.EditValueChanged += (_, _) => ApplyFilters();

        _searchFilter.Properties.NullValuePrompt = "Order / Reference / Job ID / Error";
        _searchFilter.Properties.ShowNullValuePromptWhenFocused = true;
        _searchFilter.Width = DesktopDpi.Scale(230, this);
        _searchFilter.EditValueChanged += (_, _) => ApplyFilters();

        _clearFiltersButton.Text = "Clear Filters";
        _clearFiltersButton.Width = DesktopDpi.Scale(95, this);
        _clearFiltersButton.Click += (_, _) => ClearFilters();

        filterFlow.Controls.Add(CreateFilterItem("Status:", _statusFilter));
        filterFlow.Controls.Add(CreateFilterItem("Job Type:", _typeFilter));
        filterFlow.Controls.Add(CreateFilterItem("From:", _fromDateFilter));
        filterFlow.Controls.Add(CreateFilterItem("To:", _toDateFilter));
        filterFlow.Controls.Add(CreateFilterItem("Order / Search:", _searchFilter));
        filterFlow.Controls.Add(_clearFiltersButton);
        filterPanel.Controls.Add(filterFlow);

        // 4. Split: Grid (top) + Read-only Details (bottom)
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = DesktopDpi.Scale(320, this),
            Panel1MinSize = DesktopDpi.Scale(150, this),
            Panel2MinSize = DesktopDpi.Scale(120, this),
            Margin = new Padding(0, 0, 0, DesktopDpi.Scale(6, this))
        };

        ConfigureGrid();
        split.Panel1.Controls.Add(_gridControl);

        var detailsPanel = new PanelControl
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(DesktopDpi.Scale(6, this))
        };
        var detailsLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        detailsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        detailsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detailsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _detailsHeaderLabel.Text = "JOB DETAILS (READ-ONLY — Financial payloads cannot be edited)";
        _detailsHeaderLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _detailsHeaderLabel.ForeColor = Color.FromArgb(71, 85, 105);
        _detailsHeaderLabel.Margin = new Padding(0, 0, 0, DesktopDpi.Scale(4, this));

        _detailsMemo.Dock = DockStyle.Fill;
        _detailsMemo.Properties.ReadOnly = true;
        _detailsMemo.Properties.ScrollBars = ScrollBars.Vertical;
        _detailsMemo.Properties.Appearance.Font = new Font("Consolas", 9F);
        _detailsMemo.Properties.Appearance.Options.UseFont = true;
        _detailsMemo.Text = "Select a job row to inspect its delivery state, failure reason, archival audit metadata, and read-only payload.";

        detailsLayout.Controls.Add(_detailsHeaderLabel, 0, 0);
        detailsLayout.Controls.Add(_detailsMemo, 0, 1);
        detailsPanel.Controls.Add(detailsLayout);
        split.Panel2.Controls.Add(detailsPanel);

        // 5. Action Bar
        var actionBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoSize = true,
            Margin = new Padding(0)
        };

        ConfigureButton(_refreshButton, "Refresh", 100, async (_, _) => await RefreshAsync());
        ConfigureButton(_retryButton, "Retry Selected", 125, async (_, _) => await RetrySelectedAsync());
        ConfigureButton(_archiveButton, "Archive Selected...", 145, async (_, _) => await ArchiveSelectedAsync());
        ConfigureButton(_exportExcelButton, "Export Excel (.xlsx)", 150, (_, _) => ExportToExcel());
        ConfigureButton(_openHealthButton, "Operations Health...", 150, (_, _) => OpenOperationsHealth());

        actionBar.Controls.Add(_refreshButton);
        actionBar.Controls.Add(_retryButton);
        actionBar.Controls.Add(_archiveButton);
        actionBar.Controls.Add(_exportExcelButton);
        actionBar.Controls.Add(_openHealthButton);

        root.Controls.Add(header, 0, 0);
        root.Controls.Add(_accessBannerLabel, 0, 1);
        root.Controls.Add(kpiLayout, 0, 2);
        root.Controls.Add(filterPanel, 0, 3);
        root.Controls.Add(split, 0, 4);
        root.Controls.Add(actionBar, 0, 5);

        Controls.Add(root);
    }

    private Control CreateKpiCard(string caption, LabelControl valueLabel, Color accent)
    {
        var panel = new PanelControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, DesktopDpi.Scale(6, this), 0),
            Padding = new Padding(DesktopDpi.Scale(10, this), DesktopDpi.Scale(6, this), DesktopDpi.Scale(10, this), DesktopDpi.Scale(6, this))
        };
        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        var cap = new LabelControl
        {
            Text = caption.ToUpperInvariant(),
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            ForeColor = Color.FromArgb(100, 116, 139)
        };
        valueLabel.Text = "—";
        valueLabel.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        valueLabel.ForeColor = accent;
        layout.Controls.Add(cap);
        layout.Controls.Add(valueLabel);
        panel.Controls.Add(layout);
        return panel;
    }

    private Control CreateFilterItem(string labelText, Control input)
    {
        var panel = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0, 0, DesktopDpi.Scale(10, this), DesktopDpi.Scale(2, this))
        };
        var lbl = new LabelControl
        {
            Text = labelText,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            Margin = new Padding(0, DesktopDpi.Scale(4, this), DesktopDpi.Scale(4, this), 0)
        };
        panel.Controls.Add(lbl);
        panel.Controls.Add(input);
        return panel;
    }

    private void ConfigureGrid()
    {
        _gridControl.Dock = DockStyle.Fill;
        _gridControl.MainView = _gridView;
        _gridControl.ViewCollection.Add(_gridView);

        _gridView.GridControl = _gridControl;
        _gridView.OptionsBehavior.Editable = false;
        _gridView.OptionsBehavior.ReadOnly = true;
        _gridView.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gridView.OptionsView.ShowGroupPanel = false;
        _gridView.OptionsView.ShowIndicator = false;
        _gridView.OptionsView.ColumnAutoWidth = false;
        _gridView.OptionsView.EnableAppearanceEvenRow = true;

        _gridView.RowHeight = DesktopDpi.Scale(26, this);
        _gridView.ColumnPanelRowHeight = DesktopDpi.Scale(30, this);
        _gridView.Appearance.HeaderPanel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _gridView.Appearance.HeaderPanel.Options.UseFont = true;
        _gridView.Appearance.Row.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        _gridView.Appearance.Row.Options.UseFont = true;

        _gridView.FocusedRowChanged += async (_, _) =>
        {
            ApplyActionState();
            await LoadSelectedDetailsAsync();
        };

        _gridControl.DataSource = _filteredRows;
    }

    private void ConfigureButton(SimpleButton button, string text, int widthPx, EventHandler onClick)
    {
        button.Text = text;
        button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        button.Height = DesktopDpi.Scale(32, this);
        button.Width = DesktopDpi.Scale(widthPx, this);
        button.Margin = new Padding(0, 0, DesktopDpi.Scale(8, this), DesktopDpi.Scale(4, this));
        button.Click += onClick;
    }

    /// <summary>Refreshes job rows and authorization state from <see cref="ISyncAdministrationService"/>.</summary>
    public async Task RefreshAsync()
    {
        if (_isLoading || IsDisposed || Disposing)
        {
            return;
        }

        _isLoading = true;
        _refreshButton.Enabled = false;
        try
        {
            var snapshot = await GetSnapshotAsync();
            if (IsDisposed || Disposing) return;

            _lastSnapshot = snapshot;

            if (snapshot == null || snapshot.AccessDenied)
            {
                _allRows = [];
                _filteredRows = [];
                _gridControl.DataSource = _filteredRows;
                _gridControl.RefreshDataSource();

                _kpiPendingVal.Text = "—";
                _kpiFailedVal.Text = "—";
                _kpiArchivedVal.Text = "—";
                _kpiModeVal.Text = "Unavailable";
                _kpiShownVal.Text = "0";

                _accessBannerLabel.Text = snapshot?.AccessMessage
                    ?? "Access denied: feature.branchsync.view is required to view background jobs.";
                _accessBannerLabel.Visible = true;
                _detailsMemo.Text = _accessBannerLabel.Text;
                ApplyActionState();
                return;
            }

            _accessBannerLabel.Visible = !string.IsNullOrWhiteSpace(snapshot.ConfigurationNotice);
            if (_accessBannerLabel.Visible)
            {
                _accessBannerLabel.Appearance.ForeColor = Color.FromArgb(146, 64, 14);
                _accessBannerLabel.Appearance.BackColor = Color.FromArgb(255, 251, 235);
                _accessBannerLabel.Text = snapshot.ConfigurationNotice;
            }

            _kpiPendingVal.Text = snapshot.PendingJobCount.ToString();
            _kpiFailedVal.Text = snapshot.FailedJobCount.ToString();
            _kpiArchivedVal.Text = snapshot.ArchivedFailedJobCount.ToString();
            _kpiModeVal.Text = snapshot.EffectiveMode;

            _allRows = snapshot.Jobs.Select(j => new BackgroundJobRow
            {
                JobId = j.JobId,
                MessageType = j.MessageType,
                RawStatus = j.RawStatus,
                DeliveryStatus = j.DeliveryStatus,
                AttemptCount = j.AttemptCount,
                CreatedAt = j.CreatedAt,
                CreatedAtUtc = TryParseUtc(j.CreatedAt),
                LastAttemptAt = j.LastAttemptAt,
                NextRetryAt = j.NextRetryAt,
                FailureReason = j.FailureReason,
                IsArchived = j.IsArchived,
                ArchivedReason = j.ArchivedReason,
                ArchivedBy = j.ArchivedBy,
                ArchivedAt = j.ArchivedAt,
                ReferenceId = j.JobId.ToString("D")[..8]
            }).ToList();

            PopulateTypeFilter(_allRows);
            ApplyFilters();
            await LoadSelectedDetailsAsync();
        }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing) return;
            _allRows = [];
            _filteredRows = [];
            _gridControl.DataSource = _filteredRows;
            _gridControl.RefreshDataSource();
            _accessBannerLabel.Appearance.ForeColor = Color.FromArgb(153, 27, 27);
            _accessBannerLabel.Appearance.BackColor = Color.FromArgb(254, 242, 242);
            _accessBannerLabel.Text = $"Unable to load background jobs: {ex.Message}";
            _accessBannerLabel.Visible = true;
            _detailsMemo.Text = _accessBannerLabel.Text;
        }
        finally
        {
            _isLoading = false;
            if (!IsDisposed)
            {
                _refreshButton.Enabled = true;
                ApplyActionState();
            }
        }
    }

    private void PopulateTypeFilter(List<BackgroundJobRow> rows)
    {
        var previous = _typeFilter.EditValue as string ?? "All";
        _suppressFilterEvents = true;
        try
        {
            _typeFilter.Properties.Items.Clear();
            _typeFilter.Properties.Items.Add("All");
            foreach (var type in rows.Select(r => r.MessageType).Where(t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(t => t))
            {
                _typeFilter.Properties.Items.Add(type);
            }

            _typeFilter.EditValue = _typeFilter.Properties.Items.Contains(previous) ? previous : "All";
        }
        finally
        {
            _suppressFilterEvents = false;
        }
    }

    private void ApplyFilters()
    {
        if (_suppressFilterEvents) return;

        var status = _statusFilter.EditValue as string ?? "All";
        var type = _typeFilter.EditValue as string ?? "All";
        var fromDate = _fromDateFilter.EditValue as DateTime?;
        var toDate = _toDateFilter.EditValue as DateTime?;
        var search = (_searchFilter.Text ?? string.Empty).Trim();

        IEnumerable<BackgroundJobRow> query = _allRows;

        if (string.Equals(status, "Archived", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(r => r.IsArchived);
        }
        else if (!string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(r => string.Equals(r.RawStatus, status, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.Equals(type, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(r => string.Equals(r.MessageType, type, StringComparison.OrdinalIgnoreCase));
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(r => !r.CreatedAtUtc.HasValue || r.CreatedAtUtc.Value.Date >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date;
            query = query.Where(r => !r.CreatedAtUtc.HasValue || r.CreatedAtUtc.Value.Date <= end);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(r =>
                r.JobId.ToString("D").Contains(search, StringComparison.OrdinalIgnoreCase) ||
                r.ReferenceId.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                r.MessageType.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                r.FailureReason.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                r.ArchivedReason.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        _filteredRows = query.ToList();
        _gridControl.DataSource = _filteredRows;
        _gridControl.RefreshDataSource();
        _gridView.BestFitColumns();
        _kpiShownVal.Text = _filteredRows.Count.ToString();
        ApplyActionState();
    }

    private void ClearFilters()
    {
        _suppressFilterEvents = true;
        try
        {
            _statusFilter.SelectedIndex = 0;
            _typeFilter.SelectedIndex = 0;
            _fromDateFilter.EditValue = null;
            _toDateFilter.EditValue = null;
            _searchFilter.Text = string.Empty;
        }
        finally
        {
            _suppressFilterEvents = false;
        }

        ApplyFilters();
    }

    private void ApplyActionState()
    {
        var authorizedView = _lastSnapshot != null && !_lastSnapshot.AccessDenied;
        var selected = _gridView.GetFocusedRow() as BackgroundJobRow;
        var isEligibleStatus = selected != null &&
            (string.Equals(selected.RawStatus, nameof(OutboxMessageStatus.Failed), StringComparison.OrdinalIgnoreCase) ||
             string.Equals(selected.RawStatus, nameof(OutboxMessageStatus.DeadLetter), StringComparison.OrdinalIgnoreCase));

        _retryButton.Enabled = authorizedView && _lastSnapshot!.CanRetry && isEligibleStatus;
        _archiveButton.Enabled = authorizedView && _lastSnapshot!.CanArchive && isEligibleStatus && selected is { IsArchived: false };
        _exportExcelButton.Enabled = authorizedView && _filteredRows.Count > 0;
        _openHealthButton.Enabled = authorizedView && _scopeFactory != null;
    }

    private async Task LoadSelectedDetailsAsync()
    {
        var selected = _gridView.GetFocusedRow() as BackgroundJobRow;
        if (selected == null)
        {
            _detailsMemo.Text = _lastSnapshot?.AccessDenied == true
                ? _lastSnapshot.AccessMessage
                : "No job selected.";
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Job ID:          {selected.JobId}");
        sb.AppendLine($"Message Type:    {selected.MessageType}");
        sb.AppendLine($"Raw Status:      {selected.RawStatus}");
        sb.AppendLine($"Delivery State:  {selected.DeliveryStatus}");
        sb.AppendLine($"Attempts:        {selected.AttemptCount}");
        sb.AppendLine($"Created At:      {selected.CreatedAt}");
        sb.AppendLine($"Last Attempt:    {selected.LastAttemptAt}");
        sb.AppendLine($"Next Retry:      {selected.NextRetryAt}");
        sb.AppendLine($"Failure Reason:  {selected.FailureReason}");

        if (selected.IsArchived)
        {
            sb.AppendLine($"Archived:        YES (row preserved in {selected.RawStatus}; NOT marked Completed)");
            sb.AppendLine($"Archived By:     {selected.ArchivedBy}");
            sb.AppendLine($"Archived At:     {selected.ArchivedAt}");
            sb.AppendLine($"Archive Reason:  {selected.ArchivedReason}");
        }

        var payloadText = await TryReadReadOnlyPayloadAsync(selected.JobId);
        if (!string.IsNullOrWhiteSpace(payloadText))
        {
            sb.AppendLine();
            sb.AppendLine("--- PAYLOAD (READ-ONLY — editing disabled) ---");
            sb.AppendLine(payloadText);
        }

        if (!IsDisposed)
        {
            _detailsMemo.Text = sb.ToString();
        }
    }

    private async Task<string?> TryReadReadOnlyPayloadAsync(Guid jobId)
    {
        if (_lastSnapshot == null || _lastSnapshot.AccessDenied)
        {
            return null;
        }

        try
        {
            if (_outboxRepository != null)
            {
                var msg = await _outboxRepository.GetByIdAsync(new OutboxMessageId(jobId));
                return msg?.Payload;
            }

            if (_scopeFactory != null)
            {
                using var scope = _scopeFactory.CreateScope();
                var repo = scope.ServiceProvider.GetService<IOutboxRepository>();
                if (repo != null)
                {
                    var msg = await repo.GetByIdAsync(new OutboxMessageId(jobId));
                    return msg?.Payload;
                }
            }
        }
        catch
        {
            // Details view stays usable even if payload lookup fails.
        }

        return null;
    }

    private async Task RetrySelectedAsync()
    {
        var selected = _gridView.GetFocusedRow() as BackgroundJobRow;
        if (selected == null) return;

        var confirm = XtraMessageBox.Show(
            this,
            $"Request retry for job {selected.JobId} ({selected.MessageType})?\n\nThis will NOT mark the job Completed. Delivery only completes when acknowledged by the target handler.",
            "Confirm Retry Request",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;

        var result = await ExecuteAdminOperationAsync(svc => svc.RetryJobAsync(selected.JobId));
        XtraMessageBox.Show(
            this,
            result.Message,
            result.Succeeded ? "Retry Requested" : "Retry Denied",
            MessageBoxButtons.OK,
            result.Succeeded ? MessageBoxIcon.Information : MessageBoxIcon.Warning);

        if (result.Succeeded)
        {
            await RefreshAsync();
        }
    }

    private async Task ArchiveSelectedAsync()
    {
        var selected = _gridView.GetFocusedRow() as BackgroundJobRow;
        if (selected == null) return;

        var reason = PromptForArchiveReason(selected.JobId, selected.MessageType);
        if (reason == null) return;

        var result = await ExecuteAdminOperationAsync(svc => svc.ArchiveJobAsync(selected.JobId, reason));
        XtraMessageBox.Show(
            this,
            result.Message,
            result.Succeeded ? "Job Archived" : "Archive Denied",
            MessageBoxButtons.OK,
            result.Succeeded ? MessageBoxIcon.Information : MessageBoxIcon.Warning);

        if (result.Succeeded)
        {
            await RefreshAsync();
        }
    }

    private string? PromptForArchiveReason(Guid jobId, string messageType)
    {
        using var dialog = new XtraForm
        {
            Text = "Archive Background Job (Reason Required)",
            Size = new Size(DesktopDpi.Scale(480, this), DesktopDpi.Scale(260, this)),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent
        };

        var lbl = new LabelControl
        {
            Text = $"Provide a mandatory reason to archive {messageType} ({jobId:D}).\nThe outbox row stays preserved and will NOT be marked Completed.",
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Location = new Point(DesktopDpi.Scale(14, this), DesktopDpi.Scale(12, this)),
            Width = DesktopDpi.Scale(435, this)
        };

        var reasonEdit = new MemoEdit
        {
            Location = new Point(DesktopDpi.Scale(14, this), DesktopDpi.Scale(62, this)),
            Size = new Size(DesktopDpi.Scale(435, this), DesktopDpi.Scale(100, this))
        };
        reasonEdit.Properties.MaxLength = 500;

        var okBtn = new SimpleButton
        {
            Text = "Archive Job",
            DialogResult = DialogResult.OK,
            Location = new Point(DesktopDpi.Scale(258, this), DesktopDpi.Scale(176, this)),
            Size = new Size(DesktopDpi.Scale(95, this), DesktopDpi.Scale(30, this))
        };
        var cancelBtn = new SimpleButton
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(DesktopDpi.Scale(360, this), DesktopDpi.Scale(176, this)),
            Size = new Size(DesktopDpi.Scale(89, this), DesktopDpi.Scale(30, this))
        };

        okBtn.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(reasonEdit.Text))
            {
                XtraMessageBox.Show(dialog, "An archival reason is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dialog.DialogResult = DialogResult.None;
            }
        };

        dialog.Controls.AddRange([lbl, reasonEdit, okBtn, cancelBtn]);
        dialog.AcceptButton = okBtn;
        dialog.CancelButton = cancelBtn;

        return dialog.ShowDialog(this) == DialogResult.OK
            ? reasonEdit.Text.Trim()
            : null;
    }

    private void ExportToExcel()
    {
        if (_lastSnapshot == null || _lastSnapshot.AccessDenied)
        {
            return;
        }

        using var saveDialog = new SaveFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = $"BackgroundJobs_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx",
            Title = "Export Background Jobs to Excel"
        };

        if (saveDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _gridControl.ExportToXlsx(saveDialog.FileName);
            XtraMessageBox.Show(
                this,
                $"Exported {_filteredRows.Count} background job row(s) to:\n{saveDialog.FileName}",
                "Export Complete",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(this, $"Excel export failed: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OpenOperationsHealth()
    {
        if (_scopeFactory == null) return;

        using var scope = _scopeFactory.CreateScope();
        var form = scope.ServiceProvider.GetService<OperationsHealthForm>()
            ?? new OperationsHealthForm(
                continuityCoordinator: scope.ServiceProvider.GetService<Clovent.Desktop.Restaurant.Services.IContinuityCoordinator>(),
                outboxRepository: scope.ServiceProvider.GetService<IOutboxRepository>(),
                outboxProcessor: scope.ServiceProvider.GetService<IOutboxProcessor>(),
                circuitBreakerRegistry: scope.ServiceProvider.GetService<Clovent.Platform.CircuitBreakers.ICircuitBreakerRegistry>());
        using (form)
        {
            form.ShowDialog(this);
        }
    }

    private async Task<SyncAdministrationSnapshot?> GetSnapshotAsync()
    {
        if (_syncAdministrationService != null)
        {
            return await _syncAdministrationService.GetSnapshotAsync().ConfigureAwait(true);
        }

        if (_scopeFactory == null)
        {
            return null;
        }

        using var scope = _scopeFactory.CreateScope();
        var service = CreateAdministrationService(scope);
        return await service.GetSnapshotAsync().ConfigureAwait(true);
    }

    private async Task<SyncAdminOperationResult> ExecuteAdminOperationAsync(
        Func<ISyncAdministrationService, Task<SyncAdminOperationResult>> operation)
    {
        if (_syncAdministrationService != null)
        {
            return await operation(_syncAdministrationService).ConfigureAwait(true);
        }

        if (_scopeFactory == null)
        {
            return new SyncAdminOperationResult(
                false,
                "Service scope factory is unavailable; operation was not performed.");
        }

        using var scope = _scopeFactory.CreateScope();
        var service = CreateAdministrationService(scope);
        return await operation(service).ConfigureAwait(true);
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

    private static DateTimeOffset? TryParseUtc(string formatted)
    {
        if (string.IsNullOrWhiteSpace(formatted)) return null;
        var cleaned = formatted.Replace(" UTC", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        if (DateTimeOffset.TryParse(cleaned, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
                out var dto))
        {
            return dto;
        }

        return null;
    }
}
