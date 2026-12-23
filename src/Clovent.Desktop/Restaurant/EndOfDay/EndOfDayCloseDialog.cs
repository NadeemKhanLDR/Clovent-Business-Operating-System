using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Forms.Base.Appearance;
using Clovent.Desktop.Sessions;
using Clovent.Restaurant.Application.DayClose.Commands;
using Clovent.Restaurant.Application.DayClose.Dtos;
using Clovent.Restaurant.Application.DayClose.Queries;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MediatR;

namespace Clovent.Desktop.Restaurant.EndOfDay;

/// <summary>
/// Professional manager dialog for reviewing and executing Business Day Close.
/// Strictly enforces that all shifts on the business date must be closed prior to Day Close.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public sealed class EndOfDayCloseDialog : XtraForm
{
    private readonly IMediator _mediator;
    private readonly ICurrentSession _currentSession;
    private readonly Guid _branchId;
    private readonly string _branchName;
    private readonly DateOnly _businessDate;

    private BusinessDaySummaryDto? _summary;

    private LabelControl _lblHeader = null!;
    private PanelControl _bannerPanel = null!;
    private LabelControl _lblBanner = null!;

    private LabelControl _lblTotalShifts = null!;
    private LabelControl _lblOpenShifts = null!;
    private LabelControl _lblTotalSales = null!;
    private LabelControl _lblCashSales = null!;
    private LabelControl _lblCollections = null!;
    private LabelControl _lblCardSales = null!;
    private LabelControl _lblVariance = null!;
    private LabelControl _lblCashRefunds = null!;
    private LabelControl _lblCreditRefunds = null!;

    private GridControl _gridShifts = null!;
    private GridView _viewShifts = null!;

    private MemoEdit _txtNotes = null!;
    private SimpleButton _btnCloseDay = null!;
    private SimpleButton _btnCancel = null!;

    /// <summary>Result of the completed day close command, if executed.</summary>
    public BusinessDayCloseDto? ClosedResult { get; private set; }

    /// <summary>Design-time constructor.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [Obsolete("Designer only", true)]
    public EndOfDayCloseDialog()
    {
        _mediator = null!;
        _currentSession = null!;
        _branchId = Guid.Empty;
        _branchName = "Branch";
        _businessDate = BusinessDateTimeService.Instance.Today;
        BuildUi();
    }

    /// <summary>Initializes a new instance of <see cref="EndOfDayCloseDialog"/> for the specified branch and business date.</summary>
    public EndOfDayCloseDialog(
        IMediator mediator,
        ICurrentSession currentSession,
        Guid branchId,
        string branchName,
        DateOnly businessDate)
    {
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _currentSession = currentSession ?? throw new ArgumentNullException(nameof(currentSession));
        _branchId = branchId;
        _branchName = branchName;
        _businessDate = businessDate;

        BuildUi();
        Load += async (s, e) => await LoadSummaryAsync();
    }

    private void BuildUi()
    {
        Text = $"End of Day (Day Close) - {DateTimeDisplay.FormatDate(_businessDate)}";
        AutoScaleMode = AutoScaleMode.None;
        DesktopDialogSizing.Apply(this, 960, 690, 560, 320, resizable: true);

        var dialogLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        dialogLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        dialogLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        dialogLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var scrollHost = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Margin = Padding.Empty };

        var mainPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 1,
            RowCount = 5
        };
        mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute));   // Header
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute));   // Status
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute));   // Summary cards
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Shifts
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute));   // Notes

        // 1. Header
        var pnlHeader = new Panel { Dock = DockStyle.Fill };
        _lblHeader = new LabelControl
        {
            Text = $"Business Day Close Summary: {_branchName} ({DateTimeDisplay.FormatDate(_businessDate)})",
            Appearance = { Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) },
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        _lblHeader.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        var lblSubheader = new LabelControl
        {
            Text = "Review all shift registers and financial totals before finalizing and locking this business date.",
            Appearance = { Font = new Font("Segoe UI", 9F, FontStyle.Regular), ForeColor = Color.FromArgb(100, 116, 139) },
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        lblSubheader.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        pnlHeader.Controls.Add(lblSubheader);
        pnlHeader.Controls.Add(_lblHeader);
        mainPanel.Controls.Add(pnlHeader, 0, 0);

        // 2. Alert Banner
        _bannerPanel = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple
        };
        _lblBanner = new LabelControl
        {
            Dock = DockStyle.Fill,
            Appearance = { Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextOptions = { HAlignment = DevExpress.Utils.HorzAlignment.Center, VAlignment = DevExpress.Utils.VertAlignment.Center } },
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Loading business day data..."
        };
        _lblBanner.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _bannerPanel.Controls.Add(_lblBanner);
        mainPanel.Controls.Add(_bannerPanel, 0, 1);

        // 3. Metrics Summary Cards
        var tlpMetrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3 };
        for (var index = 0; index < 3; index++)
        {
            tlpMetrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            tlpMetrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 3));
        }

        _lblTotalShifts = CreateMetricCard("Total Shifts", "-", Color.FromArgb(30, 41, 59), tlpMetrics, 0, 0);
        _lblOpenShifts = CreateMetricCard("Open Shifts", "-", Color.FromArgb(220, 38, 38), tlpMetrics, 1, 0);
        _lblTotalSales = CreateMetricCard("Sales before refunds", "-", Color.FromArgb(13, 148, 136), tlpMetrics, 2, 0);
        _lblCashSales = CreateMetricCard("Cash Sales", "-", Color.FromArgb(30, 41, 59), tlpMetrics, 0, 1);
        _lblCardSales = CreateMetricCard("Card/Other Sales", "-", Color.FromArgb(30, 41, 59), tlpMetrics, 1, 1);
        _lblVariance = CreateMetricCard("Shift Cash Variance", "-", Color.FromArgb(30, 41, 59), tlpMetrics, 2, 1);
        _lblCashRefunds = CreateMetricCard("Cash Refunds (-)", "-", Color.FromArgb(220, 38, 38), tlpMetrics, 0, 2);
        _lblCreditRefunds = CreateMetricCard("Account Credit Refunds", "-", Color.FromArgb(30, 41, 59), tlpMetrics, 1, 2);
        _lblCollections = CreateMetricCard("Customer Collections", "-", Color.FromArgb(30, 41, 59), tlpMetrics, 2, 2);
        mainPanel.Controls.Add(tlpMetrics, 0, 2);

        // 4. Shifts Grid
        _gridShifts = new GridControl { Dock = DockStyle.Fill };
        _viewShifts = new GridView(_gridShifts);
        _gridShifts.MainView = _viewShifts;
        _viewShifts.OptionsBehavior.Editable = false;
        _viewShifts.OptionsView.ShowGroupPanel = false;
        _viewShifts.OptionsView.ShowIndicator = false;
        _viewShifts.OptionsView.ColumnAutoWidth = false;
        mainPanel.Controls.Add(_gridShifts, 0, 3);

        // 5. Notes
        var pnlNotes = new Panel { Dock = DockStyle.Fill };
        var lblNotes = new LabelControl { Text = "Manager Closing Notes:", Dock = DockStyle.Top };
        _txtNotes = new MemoEdit { Dock = DockStyle.Fill };
        pnlNotes.Controls.Add(_txtNotes);
        pnlNotes.Controls.Add(lblNotes);
        mainPanel.Controls.Add(pnlNotes, 0, 4);

        // 6. Action Buttons
        var pnlButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = Padding.Empty,
            FlowDirection = FlowDirection.RightToLeft
        };

        _btnCloseDay = new SimpleButton
        {
            Text = "Close Business Day",
            AutoSize = true,
            Appearance = { Font = new Font("Segoe UI", 9F, FontStyle.Bold), BackColor = Color.FromArgb(13, 148, 136), ForeColor = Color.White },
            Cursor = Cursors.Hand,
            Enabled = false
        };
        _btnCloseDay.Click += async (s, e) => await CloseDayAsync();

        _btnCancel = new SimpleButton
        {
            Text = "Cancel",
            AutoSize = true,
            DialogResult = DialogResult.Cancel,
            Cursor = Cursors.Hand
        };

        pnlButtons.Controls.Add(_btnCloseDay);
        pnlButtons.Controls.Add(_btnCancel);
        CancelButton = _btnCancel;
        scrollHost.Controls.Add(mainPanel);
        dialogLayout.Controls.Add(scrollHost, 0, 0);
        dialogLayout.Controls.Add(pnlButtons, 0, 1);
        Controls.Add(dialogLayout);

        int minimumContentHeight = 0;
        void ResizeContent()
        {
            mainPanel.Height = Math.Max(scrollHost.ClientSize.Height, minimumContentHeight);
        }

        void ApplyDpiLayout()
        {
            int Scale(int pixels) => DesktopDpi.Scale(pixels, this);
            mainPanel.Padding = new Padding(Scale(12), Scale(12), Scale(12), 0);
            pnlButtons.Padding = new Padding(Scale(12), Scale(6), Scale(12), Scale(10));
            _bannerPanel.Padding = new Padding(Scale(8), Scale(4), Scale(8), Scale(4));
            foreach (PanelControl card in tlpMetrics.Controls)
            {
                card.Margin = new Padding(Scale(3));
                card.Padding = new Padding(Scale(8), Scale(4), Scale(8), Scale(4));
            }

            var heights = new[] { 56, 42, 165, 96, 82 };
            for (var row = 0; row < heights.Length; row++)
            {
                if (row != 3) mainPanel.RowStyles[row].Height = Scale(heights[row]);
            }

            minimumContentHeight = heights.Sum(Scale) + mainPanel.Padding.Vertical;
            _viewShifts.RowHeight = Scale(28);
            _viewShifts.ColumnPanelRowHeight = Scale(32);
            _btnCloseDay.MinimumSize = new Size(Scale(168), Scale(34));
            _btnCancel.MinimumSize = new Size(Scale(96), Scale(34));
            ResizeContent();
        }

        scrollHost.ClientSizeChanged += (s, e) => ResizeContent();
        Load += (s, e) => ApplyDpiLayout();
        DpiChanged += (s, e) =>
        {
            ApplyDpiLayout();
            _viewShifts.BestFitColumns();
        };
        ApplyDpiLayout();
    }

    private LabelControl CreateMetricCard(string label, string initVal, Color valColor, TableLayoutPanel parent, int col, int row)
    {
        var panel = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple,
            Margin = new Padding(2)
        };
        var lblTitle = new LabelControl
        {
            Text = label,
            Appearance = { Font = new Font("Segoe UI", 7.5F, FontStyle.Regular), ForeColor = Color.FromArgb(100, 116, 139) },
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        var lblVal = new LabelControl
        {
            Text = initVal,
            Appearance = { Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = valColor },
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        lblTitle.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        panel.Controls.Add(lblVal);
        panel.Controls.Add(lblTitle);
        parent.Controls.Add(panel, col, row);
        return lblVal;
    }

    private async Task LoadSummaryAsync()
    {
        try
        {
            _summary = await _mediator.Send(new GetBusinessDaySummaryQuery(_branchId, _businessDate));
            if (IsDisposed || Disposing) return;
            if (_summary == null)
            {
                _lblBanner.Text = "Failed to load business day summary.";
                _bannerPanel.Appearance.BackColor = Color.FromArgb(254, 242, 242);
                _lblBanner.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
                return;
            }

            // Populate cards
            _lblTotalShifts.Text = _summary.TotalShifts.ToString();
            _lblOpenShifts.Text = _summary.OpenShifts.Count.ToString();
            _lblTotalSales.Text = CurrencyDisplay.Format(_summary.TotalSales);
            _lblCashSales.Text = CurrencyDisplay.Format(_summary.CashSales);
            _lblCollections.Text = _summary.CustomerCollections is { } collections ? CurrencyDisplay.Format(collections) : "N/A";
            _lblCardSales.Text = CurrencyDisplay.Format(_summary.CardSales + _summary.OtherSales);
            _lblCashRefunds.Text = CurrencyDisplay.Format(_summary.CashRefunds);
            _lblCreditRefunds.Text = CurrencyDisplay.Format(_summary.CustomerAccountCreditRefunds);

            var varText = CurrencyDisplay.Format(_summary.TotalShiftVariance);
            _lblVariance.Text = varText;
            _lblVariance.Appearance.ForeColor = _summary.TotalShiftVariance < 0
                ? Color.FromArgb(220, 38, 38)
                : (_summary.TotalShiftVariance > 0 ? Color.FromArgb(22, 163, 74) : Color.FromArgb(30, 41, 59));

            // Populate grid with all shifts (open + closed)
            var allShifts = _summary.OpenShifts.Concat(_summary.ClosedShifts).OrderBy(s => s.ShiftNumber).ToList();
            _gridShifts.DataSource = allShifts;

            // Configure columns
            if (_viewShifts.Columns.Count > 0)
            {
                if (_viewShifts.Columns["ShiftId"] != null) _viewShifts.Columns["ShiftId"].Visible = false;
                if (_viewShifts.Columns["TerminalId"] != null) _viewShifts.Columns["TerminalId"].Visible = false;
                if (_viewShifts.Columns["StartingCash"] != null) _viewShifts.Columns["StartingCash"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                if (_viewShifts.Columns["StartingCash"] != null) _viewShifts.Columns["StartingCash"].DisplayFormat.FormatString = "n2";
                if (_viewShifts.Columns["ExpectedCash"] != null) _viewShifts.Columns["ExpectedCash"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                if (_viewShifts.Columns["ExpectedCash"] != null) _viewShifts.Columns["ExpectedCash"].DisplayFormat.FormatString = "n2";
                if (_viewShifts.Columns["CountedCash"] != null) _viewShifts.Columns["CountedCash"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                if (_viewShifts.Columns["CountedCash"] != null) _viewShifts.Columns["CountedCash"].DisplayFormat.FormatString = "n2";
                if (_viewShifts.Columns["CashVariance"] != null) _viewShifts.Columns["CashVariance"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                if (_viewShifts.Columns["CashVariance"] != null) _viewShifts.Columns["CashVariance"].DisplayFormat.FormatString = "n2";
                if (_viewShifts.Columns["CashRefunds"] != null) _viewShifts.Columns["CashRefunds"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                if (_viewShifts.Columns["CashRefunds"] != null) _viewShifts.Columns["CashRefunds"].DisplayFormat.FormatString = "n2";
                if (_viewShifts.Columns["CustomerAccountCreditRefunds"] != null) _viewShifts.Columns["CustomerAccountCreditRefunds"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                if (_viewShifts.Columns["CustomerAccountCreditRefunds"] != null) _viewShifts.Columns["CustomerAccountCreditRefunds"].DisplayFormat.FormatString = "n2";
            }

            _viewShifts.BestFitColumns();

            // Set Banner State & Close button readiness
            if (_summary.IsAlreadyClosed)
            {
                _bannerPanel.Appearance.BackColor = Color.FromArgb(240, 253, 244);
                _lblBanner.Appearance.ForeColor = Color.FromArgb(22, 163, 74);
                var closedTime = _summary.ExistingClose != null ? DateTimeDisplay.FormatDateTime(_summary.ExistingClose.ClosedAtUtc) : "-";
                _lblBanner.Text = $"Business day is ALREADY CLOSED (Closed at {closedTime} by {UserDisplayNameHelper.FormatCashierName(_summary.ExistingClose?.ClosedByUserName)}).";
                _btnCloseDay.Enabled = false;
                _btnCloseDay.Text = "Day Already Closed";
            }
            else if (!_summary.CanClose)
            {
                _bannerPanel.Appearance.BackColor = Color.FromArgb(254, 242, 242);
                _lblBanner.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
                _lblBanner.Text = _summary.BlockingReason ?? "Cannot close business day: open shifts exist.";
                _btnCloseDay.Enabled = false;
            }
            else
            {
                _bannerPanel.Appearance.BackColor = Color.FromArgb(240, 249, 255);
                _lblBanner.Appearance.ForeColor = Color.FromArgb(2, 132, 199);
                _lblBanner.Text = "All shifts closed. Ready to perform Day Close.";
                _btnCloseDay.Enabled = true;
            }
        }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing) return;
            _bannerPanel.Appearance.BackColor = Color.FromArgb(254, 242, 242);
            _lblBanner.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
            _lblBanner.Text = $"Error loading business day summary: {ex.Message}";
            _btnCloseDay.Enabled = false;
        }
    }

    private async Task CloseDayAsync()
    {
        if (_summary == null || !_summary.CanClose)
            return;

        var confirm = XtraMessageBox.Show(
            this,
            $"Are you sure you want to close Business Day {DateTimeDisplay.FormatDate(_businessDate)} for {_branchName}?\n\n" +
            $"Total Shifts: {_summary.TotalShifts}\n" +
            $"Sales before refunds: {CurrencyDisplay.Format(_summary.TotalSales)}\n" +
            $"Sales after refunds: {CurrencyDisplay.Format(_summary.TotalSales - _summary.Refunds)}\n" +
            $"Cash Refunds (-): {CurrencyDisplay.Format(_summary.CashRefunds)}\n" +
            $"Account Credit Refunds: {CurrencyDisplay.Format(_summary.CustomerAccountCreditRefunds)}\n" +
            $"Shift Cash Variance: {CurrencyDisplay.Format(_summary.TotalShiftVariance)}\n\n" +
            "This action finalizes and locks the business day.",
            "Confirm Business Day Close",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
            return;

        _btnCloseDay.Enabled = false;
        try
        {
            var command = new CloseBusinessDayCommand(
                _branchId,
                _businessDate,
                _currentSession.UserId ?? Guid.Parse("00000000-0000-0000-0000-000000000001"),
                UserDisplayNameHelper.GetCurrentCashierDisplayName(_currentSession, "Manager"),
                _txtNotes.Text.Trim());

            ClosedResult = await _mediator.Send(command);

            XtraMessageBox.Show(
                this,
                $"Business Day {BusinessDateFormatter.Format(_businessDate)} successfully closed.",
                "Day Close Completed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(
                this,
                $"Failed to close business day: {ex.Message}",
                "Day Close Failed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            _btnCloseDay.Enabled = true;
        }
    }
}
