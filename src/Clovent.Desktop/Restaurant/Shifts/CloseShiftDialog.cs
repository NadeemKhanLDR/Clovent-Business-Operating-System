using System;
using System.Drawing;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Forms.Base.Appearance;
using Clovent.Restaurant.Application.Shifts.Commands;
using Clovent.Restaurant.Application.Shifts.Dtos;
using Clovent.Restaurant.Application.Shifts.Queries;
using DevExpress.XtraEditors;
using MediatR;

namespace Clovent.Desktop.Restaurant.Shifts;

/// <summary>
/// WinForms / DevExpress dialog for Cash Register Balancing and Shift Closure, featuring cash reconciliation.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public sealed class CloseShiftDialog : XtraForm
{
    private readonly IMediator _mediator;
    private readonly Guid _shiftId;

    private bool _reviewed;
    private bool _choosingReason;
    private readonly SpinEdit _handover = new();
    private readonly LabelControl _collections = new();
    private readonly LabelControl _owner = new();
    private readonly GroupControl _summaryBox = new();
    private ShiftSummaryDto? _summary;

    private LabelControl _lblShiftHeader = null!;
    private LabelControl _lblStartingCashVal = null!;
    private LabelControl _lblCashSalesVal = null!;
    private LabelControl _lblCardSalesVal = null!;
    private LabelControl _lblOtherSalesVal = null!;
    private LabelControl _lblTotalSalesVal = null!;
    private LabelControl _lblCashInVal = null!;
    private LabelControl _lblCashOutVal = null!;
    private LabelControl _lblCashRefundsVal = null!;
    private LabelControl _lblCreditRefundsVal = null!;
    private LabelControl _lblExpectedCashVal = null!;

    private LabelControl _lblCountedCashLabel = null!;
    private SpinEdit _spnCountedCash = null!;
    private LabelControl _lblVarianceHeader = null!;
    private LabelControl _lblVarianceVal = null!;
    private ComboBoxEdit _cboVarianceReason = null!;
    private MemoEdit _txtNotes = null!;

    private SimpleButton _btnCloseShift = null!;
    private SimpleButton _btnCancel = null!;

    /// <summary>Summary of the closed shift after successful closure.</summary>
    public ShiftSummaryDto? ClosedShiftSummary { get; private set; }

    /// <summary>Design-time constructor.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [Obsolete("Designer only", true)]
    public CloseShiftDialog()
    {
        _mediator = null!;
        _shiftId = Guid.Empty;
        BuildUi();
    }

    /// <summary>Constructs Close Shift Dialog for active shift.</summary>
    public CloseShiftDialog(IMediator mediator, Guid shiftId)
    {
        _mediator = mediator;
        _shiftId = shiftId;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Close Cash Register Shift & Register Balancing";
        AutoScaleMode = AutoScaleMode.None;
        DesktopDialogSizing.Apply(this, 800, 680, 660, 620, null, true);

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(DesktopDpi.Scale(16, this)),
            RowCount = 4,
            ColumnCount = 1
        };

        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(66, this))); // Header
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(220, this))); // Summary Group
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // Reconciliation Group
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(50, this))); // Buttons

        _lblShiftHeader = new LabelControl
        {
            Text = "Shift Session # ---",
            AutoSizeMode = LabelAutoSizeMode.None,
            Appearance = { Font = new Font(Font.FontFamily, 11.5f, FontStyle.Bold), ForeColor = Color.FromArgb(13, 148, 136) },
            Dock = DockStyle.Fill
        };

        // Summary Group Box
        var grpSummary = _summaryBox;
        grpSummary.Text = "Shift summary";
        grpSummary.Dock = DockStyle.Fill;
        grpSummary.Visible = false;
        var summaryGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
            RowCount = 6,
            ColumnCount = 4
        };

        summaryGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DesktopDpi.Scale(135, this)));
        summaryGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        summaryGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DesktopDpi.Scale(145, this)));
        summaryGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        for (int r = 0; r < 6; r++)
        {
            summaryGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 16.66f));
        }

        summaryGrid.Controls.Add(new LabelControl { Text = "Starting Cash:", Anchor = AnchorStyles.Left }, 0, 0);
        _lblStartingCashVal = new LabelControl { Text = "0.00", Anchor = AnchorStyles.Left, Appearance = { Font = new Font(Font.FontFamily, 9.5f, FontStyle.Bold) } };
        summaryGrid.Controls.Add(_lblStartingCashVal, 1, 0);

        summaryGrid.Controls.Add(new LabelControl { Text = "Total Sales:", Anchor = AnchorStyles.Left }, 2, 0);
        _lblTotalSalesVal = new LabelControl { Text = "0.00", Anchor = AnchorStyles.Left, Appearance = { Font = new Font(Font.FontFamily, 9.5f, FontStyle.Bold) } };
        summaryGrid.Controls.Add(_lblTotalSalesVal, 3, 0);

        summaryGrid.Controls.Add(new LabelControl { Text = "Cash Sales:", Anchor = AnchorStyles.Left }, 0, 1);
        _lblCashSalesVal = new LabelControl { Text = "0.00", Anchor = AnchorStyles.Left };
        summaryGrid.Controls.Add(_lblCashSalesVal, 1, 1);

        summaryGrid.Controls.Add(new LabelControl { Text = "Card Sales:", Anchor = AnchorStyles.Left }, 2, 1);
        _lblCardSalesVal = new LabelControl { Text = "0.00", Anchor = AnchorStyles.Left };
        summaryGrid.Controls.Add(_lblCardSalesVal, 3, 1);

        summaryGrid.Controls.Add(new LabelControl { Text = "Cash In (+):", Anchor = AnchorStyles.Left }, 0, 2);
        _lblCashInVal = new LabelControl { Text = "0.00", Anchor = AnchorStyles.Left };
        summaryGrid.Controls.Add(_lblCashInVal, 1, 2);

        summaryGrid.Controls.Add(new LabelControl { Text = "Other Sales:", Anchor = AnchorStyles.Left }, 2, 2);
        _lblOtherSalesVal = new LabelControl { Text = "0.00", Anchor = AnchorStyles.Left };
        summaryGrid.Controls.Add(_lblOtherSalesVal, 3, 2);

        summaryGrid.Controls.Add(new LabelControl { Text = "Cash Out (-):", Anchor = AnchorStyles.Left }, 0, 3);
        _lblCashOutVal = new LabelControl { Text = "0.00", Anchor = AnchorStyles.Left };
        summaryGrid.Controls.Add(_lblCashOutVal, 1, 3);

        summaryGrid.Controls.Add(new LabelControl { Text = "Cash Refunds (-):", Anchor = AnchorStyles.Left }, 0, 4);
        _lblCashRefundsVal = new LabelControl { Text = "0.00", Anchor = AnchorStyles.Left, Appearance = { ForeColor = Color.FromArgb(220, 38, 38) } };
        summaryGrid.Controls.Add(_lblCashRefundsVal, 1, 4);

        summaryGrid.Controls.Add(new LabelControl { Text = "Account Credit Refunds:", Anchor = AnchorStyles.Left }, 2, 4);
        _lblCreditRefundsVal = new LabelControl { Text = "0.00", Anchor = AnchorStyles.Left };
        summaryGrid.Controls.Add(_lblCreditRefundsVal, 3, 4);

        summaryGrid.Controls.Add(new LabelControl { Text = "Expected Cash:", Anchor = AnchorStyles.Left }, 0, 5);
        _lblExpectedCashVal = new LabelControl { Text = "0.00", Anchor = AnchorStyles.Left, Appearance = { Font = new Font(Font.FontFamily, 10f, FontStyle.Bold), ForeColor = Color.FromArgb(13, 148, 136) } };
        summaryGrid.Controls.Add(_lblExpectedCashVal, 1, 5);

        void AddAmount(string title, LabelControl value, int row)
        {
            value.Anchor = AnchorStyles.Left;
            summaryGrid.Controls.Add(new LabelControl { Text = title, Anchor = AnchorStyles.Left }, 2, row);
            summaryGrid.Controls.Add(value, 3, row);
        }
        AddAmount("Cash collections:", _collections, 3);
        AddAmount("Owner withdrawals:", _owner, 5);
        grpSummary.Controls.Add(summaryGrid);
        var blind = new Panel
        {
            
            Dock = DockStyle.Fill
        };

        // Cash Reconciliation Box
        var grpCount = new GroupControl { Text = "Cash Reconciliation", Dock = DockStyle.Fill };
        var countGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
            RowCount = 5,
            ColumnCount = 2
        };

        countGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DesktopDpi.Scale(150, this)));
        countGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        countGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(36, this)));
        countGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(32, this)));
        countGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(36, this)));
        countGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(36, this)));
        countGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _lblCountedCashLabel = new LabelControl
        {
            Text = $"Counted Cash ({CurrencyDisplay.SymbolOrCode}):",
            Anchor = AnchorStyles.Left,
            Appearance = { Font = new Font(Font.FontFamily, 9.5f, FontStyle.Bold) }
        };

        _spnCountedCash = new SpinEdit
        {
            Anchor = AnchorStyles.Left,
            Width = DesktopDpi.Scale(170, this),
            Font = new Font(Font.FontFamily, 10.5f, FontStyle.Bold),
            Value = 0m
        };
        _spnCountedCash.Properties.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _spnCountedCash.Properties.Mask.MaskType = DevExpress.XtraEditors.Mask.MaskType.Numeric;
        _spnCountedCash.Properties.Mask.EditMask = "n2";
        _spnCountedCash.Properties.Mask.UseMaskAsDisplayFormat = true;
        _spnCountedCash.Properties.MinValue = 0;
        _spnCountedCash.Properties.MaxValue = 9999999999999999.99m;
        _spnCountedCash.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        _spnCountedCash.EditValue = null;

        _lblVarianceHeader = new LabelControl
        {
            Text = $"Variance ({CurrencyDisplay.SymbolOrCode}):",
            Anchor = AnchorStyles.Left
        };
        _lblVarianceVal = new LabelControl
        {
            Text = "0.00",
            Anchor = AnchorStyles.Left,
            Appearance = { Font = new Font(Font.FontFamily, 10.5f, FontStyle.Bold) }
        };

        var lblReason = new LabelControl { Text = "Variance Reason:", Anchor = AnchorStyles.Left };
        _cboVarianceReason = new ComboBoxEdit
        {
            Anchor = AnchorStyles.Left,
            Width = DesktopDpi.Scale(280, this),
            Properties =
            {
                TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.Standard,
                Items =
                {
                    "Cash Shortage",
                    "Cash Overage",
                    "Incorrect Change Provided",
                    "Paid Out Note Omitted",
                    "Other / Unexplained"
                }
            }
        };

        _cboVarianceReason.QueryPopUp += (_, e) =>
        {
            e.Cancel = true;
            if (_choosingReason || !_reviewed || !_cboVarianceReason.Enabled) return;
            _choosingReason = true;
            // Finish the editor's focus transition before showing the owned choices.
            BeginInvoke(new Action(() =>
            {
                try { ChooseVarianceReason(); }
                finally { _choosingReason = false; }
            }));
        };
        var lblNotes = new LabelControl { Text = "Notes:", Anchor = AnchorStyles.Top | AnchorStyles.Left };
        _txtNotes = new MemoEdit { Dock = DockStyle.Fill };

        countGrid.Controls.Add(_lblCountedCashLabel, 0, 0);
        var countRow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        countRow.Controls.Add(_spnCountedCash);
        var calculator = new SimpleButton { Text = "Denominations…", AutoSize = true };
        calculator.Click += (_, _) =>
        {
            using var counter = new CashCounterDialog();
            if (counter.ShowDialog(this) == DialogResult.OK) _spnCountedCash.Value = counter.Total;
        };
        countRow.Controls.Add(calculator);
        countGrid.Controls.Add(countRow, 1, 0);
        _handover.Properties.MinValue = 0;
        _handover.Properties.MaxValue = _spnCountedCash.Properties.MaxValue;
        _handover.Properties.Mask.MaskType = DevExpress.XtraEditors.Mask.MaskType.Numeric;
        _handover.Properties.Mask.EditMask = "n2";
        _handover.Dock = DockStyle.Fill;
        _handover.Enabled = false;
        countGrid.Controls.Add(new LabelControl { Text = "Handed to owner:", Anchor = AnchorStyles.Left }, 0, 3);
        countGrid.Controls.Add(_handover, 1, 3);

        countGrid.Controls.Add(_lblVarianceHeader, 0, 1);
        countGrid.Controls.Add(_lblVarianceVal, 1, 1);

        countGrid.Controls.Add(lblReason, 0, 2);
        countGrid.Controls.Add(_cboVarianceReason, 1, 2);

        countGrid.Controls.Add(lblNotes, 0, 4);
        countGrid.Controls.Add(_txtNotes, 1, 4);

        grpCount.Controls.Add(countGrid);

        // Action Buttons
        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Margin = Padding.Empty,
            WrapContents = false,
            Padding = new Padding(0, DesktopDpi.Scale(3, this), 0, 0)
        };

        _btnCancel = new SimpleButton { Text = "Cancel", DialogResult = DialogResult.Cancel, Size = new Size(DesktopDpi.Scale(100, this), DesktopDpi.Scale(38, this)) };
        _btnCloseShift = new SimpleButton
        {
            Text = "Submit Count",
            Size = new Size(DesktopDpi.Scale(140, this), DesktopDpi.Scale(38, this)),
            Appearance = { Font = new Font(Font.FontFamily, 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(220, 38, 38) }
        };
        _btnCloseShift.Click += BtnCloseShift_Click;

        btnPanel.Controls.Add(_btnCancel);
        btnPanel.Controls.Add(_btnCloseShift);

        mainLayout.Controls.Add(_lblShiftHeader, 0, 0);
        mainLayout.Controls.Add(blind, 0, 1);
        blind.Controls.Add(grpSummary);
        blind.Controls.Add(new Label { Text = "Count the physical cash in the drawer, then submit your count below.",
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });
        mainLayout.Controls.Add(grpCount, 0, 2);
        mainLayout.Controls.Add(btnPanel, 0, 3);

        _lblVarianceVal.Text = "Hidden until submitted";
        _cboVarianceReason.Enabled = false;
        _btnCloseShift.Enabled = false;
        Controls.Add(mainLayout);
        AcceptButton = _btnCloseShift;
        CancelButton = _btnCancel;

        FormClosing += (_, e) => e.Cancel = !_btnCancel.Enabled && ClosedShiftSummary == null;
        Load += CloseShiftDialog_Load;

        AppearanceManager.Apply(this, "Restaurant", nameof(CloseShiftDialog));
    }

    private async void CloseShiftDialog_Load(object? sender, EventArgs e)
    {
        if (DesignModeHelper.IsInDesignMode) return;

        try
        {
            _summary = await _mediator.Send(new GetShiftSummaryQuery(_shiftId));
            if (!IsDisposed && _summary != null)
            {
                var openedAtFormatted = DateTimeDisplay.FormatDateTime(_summary.Shift.OpenedAtUtc);
                var cashier = UserDisplayNameHelper.FormatCashierName(_summary.Shift.CashierName);
                var shift = _summary.Shift;
                var branch = await _mediator.Send(new Clovent.Identity.Application.Branches.Queries.GetBranchByIdQuery(shift.BranchId));
                var register = await _mediator.Send(new Clovent.MasterData.Application.Terminals.Queries.GetTerminalByIdQuery(shift.TerminalId));
                var punch = await _mediator.Send(new Clovent.Restaurant.Application.Attendance.Queries.GetActiveAttendanceSessionQuery(shift.CashierId));
                if (IsDisposed || Disposing) return;
                var duration = (shift.ClosedAtUtc ?? DateTimeOffset.UtcNow) - shift.OpenedAtUtc;
                var attendance = punch == null ? "" : $"    Punch in {DateTimeDisplay.FormatDateTime(punch.PunchInAtUtc)}";
                _lblShiftHeader.Text = $"Shift #{shift.ShiftNumber}    {cashier}    {branch?.Name}    {register?.Name}" +
                    Environment.NewLine + $"Opened {openedAtFormatted}    {(int)duration.TotalHours}:{duration.Minutes:00}{attendance}";
                _lblShiftHeader.ToolTip = _lblShiftHeader.Text;

                _btnCloseShift.Enabled = _summary.Shift.Status == "Open";
            }
        }
        catch (Exception ex)
        {
            if (!IsDisposed) XtraMessageBox.Show(this, ex.Message, "Cannot load drawer");
        }
    }

    private void ReviewCount(decimal variance)
    {
        _lblStartingCashVal.Text = CurrencyDisplay.Format(_summary!.StartingCash);
        _lblCashSalesVal.Text = CurrencyDisplay.Format(_summary.CashSales);
        _lblCardSalesVal.Text = CurrencyDisplay.Format(_summary.CardSales);
        _lblOtherSalesVal.Text = CurrencyDisplay.Format(_summary.OtherSales);
        _lblTotalSalesVal.Text = CurrencyDisplay.Format(_summary.TotalSales);
        _lblCashInVal.Text = CurrencyDisplay.Format(_summary.CashIn);
        _lblCashOutVal.Text = CurrencyDisplay.Format(_summary.CashOut);
        _lblCashRefundsVal.Text = CurrencyDisplay.Format(_summary.CashRefunds);
        _lblCreditRefundsVal.Text = CurrencyDisplay.Format(_summary.CustomerAccountCreditRefunds);
        _lblExpectedCashVal.Text = CurrencyDisplay.Format(_summary.ExpectedCash);

        _collections.Text = CurrencyDisplay.Format(_summary.CashCollections);
        _owner.Text = CurrencyDisplay.Format(_summary.OwnerWithdrawals);
        _summaryBox.Text = $"Cash out includes expenses {CurrencyDisplay.Format(_summary.Expenses)} and owner withdrawals";
        foreach (Control sibling in _summaryBox.Parent!.Controls)
            sibling.Visible = sibling == _summaryBox;
        _summaryBox.BringToFront();
        _summaryBox.Parent.PerformLayout();
        _spnCountedCash.Parent!.Enabled = false;
        _cboVarianceReason.Enabled = variance != 0;
        _handover.Enabled = true;
        _lblVarianceVal.Text = $"{ShiftSummaryDto.Describe(variance)}   {CurrencyDisplay.Format(variance)}";
        _lblVarianceVal.Appearance.ForeColor = variance == 0 ? Color.Green : variance < 0 ? Color.Firebrick : Color.DarkOrange;
        _btnCloseShift.Text = "Close Shift";
        _reviewed = true;
    }

    private void ChooseVarianceReason()
    {
        if (IsDisposed || Disposing || !Visible || !_cboVarianceReason.Enabled) return;
        using var dialog = new XtraForm
        {
            Text = "Select variance reason", StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, ShowInTaskbar = false,
            MinimizeBox = false, MaximizeBox = false, AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        var choices = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false,
            Padding = new Padding(DesktopDpi.Scale(10, this)), AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        dialog.Controls.Add(choices);
        var size = new Size(DesktopDpi.Scale(300, this), DesktopDpi.Scale(36, this));
        string? selected = null;
        foreach (string reason in _cboVarianceReason.Properties.Items)
        {
            var choice = new SimpleButton { Text = reason, Size = size };
            choice.Click += (_, _) => { selected = reason; dialog.DialogResult = DialogResult.OK; };
            choices.Controls.Add(choice);
        }
        var cancel = new SimpleButton { Text = "Cancel", Size = size, DialogResult = DialogResult.Cancel };
        choices.Controls.Add(cancel);
        dialog.CancelButton = cancel;
        if (dialog.ShowDialog(this) == DialogResult.OK && selected != null)
            _cboVarianceReason.EditValue = selected;
    }

    private async void BtnCloseShift_Click(object? sender, EventArgs e)
    {
        if (_summary == null || !_btnCloseShift.Enabled) return;
        if (_spnCountedCash.EditValue == null || string.IsNullOrWhiteSpace(_spnCountedCash.Text))
        {
            XtraMessageBox.Show(this, "Enter a count, including zero if the drawer is empty.");
            return;
        }

        var counted = _spnCountedCash.Value;
        var expected = _summary.ExpectedCash;
        var variance = counted - expected;

        if (!_reviewed)
        {
            ReviewCount(variance);
            return;
        }
        if (variance != 0 && string.IsNullOrWhiteSpace(_cboVarianceReason.Text))
        {
            XtraMessageBox.Show(this, "A variance reason is required when counted cash differs from expected cash.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _btnCloseShift.Enabled = _btnCancel.Enabled = false;
        try
        {
            var command = new CloseShiftCommand(
                _shiftId,
                counted,
                variance != 0 ? _cboVarianceReason.Text.Trim() : null,
                _txtNotes.Text, expected, _handover.Value);

            ClosedShiftSummary = await _mediator.Send(command);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(this, $"Failed to close shift: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed) _btnCloseShift.Enabled = _btnCancel.Enabled = true;
        }
    }
}
