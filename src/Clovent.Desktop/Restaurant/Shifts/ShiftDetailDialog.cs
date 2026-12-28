using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Forms.Base.Appearance;
using Clovent.Restaurant.Application.Shifts.Dtos;
using Clovent.Restaurant.Application.Shifts.Queries;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MediatR;

namespace Clovent.Desktop.Restaurant.Shifts;

/// <summary>
/// Professional read-only WinForms / DevExpress detail viewer for historical or active shift sessions.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public sealed class ShiftDetailDialog : XtraForm
{
    private readonly IMediator _mediator;
    private readonly Guid _shiftId;

    private LabelControl _lblHeader = null!;
    private LabelControl _lblStatusVal = null!;
    private LabelControl _lblCashierVal = null!;
    private LabelControl _lblOpenedVal = null!;
    private LabelControl _lblClosedVal = null!;

    private LabelControl _lblStartingVal = null!;
    private LabelControl _lblCashSalesVal = null!;
    private LabelControl _lblCashCollectionsVal = null!;
    private LabelControl _lblCardSalesVal = null!;
    private LabelControl _lblCashRefundsVal = null!;
    private LabelControl _lblCreditRefundsVal = null!;
    private LabelControl _lblExpectedVal = null!;
    private LabelControl _lblCountedVal = null!;
    private LabelControl _lblVarianceVal = null!;

    private GridControl _gridMovements = null!;
    private GridView _viewMovements = null!;
    private readonly SimpleButton _preview = new() { Text = "Closing receipt", Enabled = false };
    private SimpleButton _btnClose = null!;

    /// <summary>Design-time constructor.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [Obsolete("Designer only", true)]
    public ShiftDetailDialog()
    {
        _mediator = null!;
        _shiftId = Guid.Empty;
        BuildUi();
    }

    /// <summary>Constructs Shift Detail Dialog for a shift ID.</summary>
    public ShiftDetailDialog(IMediator mediator, Guid shiftId)
    {
        _mediator = mediator;
        _shiftId = shiftId;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Shift Session Details";
        AutoScaleMode = AutoScaleMode.None;
        DesktopDialogSizing.Apply(this, 760, 680, 680, 580, null, true);

        var mainPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(DesktopDpi.Scale(16, this)),
            RowCount = 4,
            ColumnCount = 1
        };

        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(35, this)));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(265, this)));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopDpi.Scale(48, this)));

        _lblHeader = new LabelControl
        {
            Text = "Shift Session Details",
            Appearance = { Font = new Font(Font.FontFamily, 12f, FontStyle.Bold), ForeColor = Color.FromArgb(13, 148, 136) },
            Dock = DockStyle.Fill
        };

        // Summary Card
        var grpInfo = new GroupControl { Text = "Shift Summary & Cash Drawer Reconciliation", Dock = DockStyle.Fill };
        var infoGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
            RowCount = 7,
            ColumnCount = 4
        };

        infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
        infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
        infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
        infoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
        for (int r = 0; r < 7; r++) infoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 14.28f));

        infoGrid.Controls.Add(new LabelControl { Text = "Status:" }, 0, 0);
        _lblStatusVal = new LabelControl { Text = "---", Appearance = { Font = new Font(Font.FontFamily, 9f, FontStyle.Bold) } };
        infoGrid.Controls.Add(_lblStatusVal, 1, 0);

        infoGrid.Controls.Add(new LabelControl { Text = "Cashier:" }, 2, 0);
        _lblCashierVal = new LabelControl { Text = "---" };
        infoGrid.Controls.Add(_lblCashierVal, 3, 0);

        infoGrid.Controls.Add(new LabelControl { Text = "Opened At:" }, 0, 1);
        _lblOpenedVal = new LabelControl { Text = "---" };
        infoGrid.Controls.Add(_lblOpenedVal, 1, 1);

        infoGrid.Controls.Add(new LabelControl { Text = "Closed At:" }, 2, 1);
        _lblClosedVal = new LabelControl { Text = "---" };
        infoGrid.Controls.Add(_lblClosedVal, 3, 1);

        infoGrid.Controls.Add(new LabelControl { Text = "Starting Float:" }, 0, 2);
        _lblStartingVal = new LabelControl { Text = "0.00" };
        infoGrid.Controls.Add(_lblStartingVal, 1, 2);

        infoGrid.Controls.Add(new LabelControl { Text = "Cash Sales:" }, 2, 2);
        _lblCashSalesVal = new LabelControl { Text = "0.00" };
        infoGrid.Controls.Add(_lblCashSalesVal, 3, 2);

        infoGrid.Controls.Add(new LabelControl { Text = "Cash Collections:" }, 0, 3);
        _lblCashCollectionsVal = new LabelControl { Text = "0.00" };
        infoGrid.Controls.Add(_lblCashCollectionsVal, 1, 3);

        infoGrid.Controls.Add(new LabelControl { Text = "Card / Non-Cash:" }, 2, 3);
        _lblCardSalesVal = new LabelControl { Text = "0.00" };
        infoGrid.Controls.Add(_lblCardSalesVal, 3, 3);

        infoGrid.Controls.Add(new LabelControl { Text = "Cash Refunds (-):" }, 0, 4);
        _lblCashRefundsVal = new LabelControl { Text = "0.00", Appearance = { ForeColor = Color.FromArgb(220, 38, 38) } };
        infoGrid.Controls.Add(_lblCashRefundsVal, 1, 4);

        infoGrid.Controls.Add(new LabelControl { Text = "Account Credit Refunds:" }, 2, 4);
        _lblCreditRefundsVal = new LabelControl { Text = "0.00" };
        infoGrid.Controls.Add(_lblCreditRefundsVal, 3, 4);

        infoGrid.Controls.Add(new LabelControl { Text = "Expected Cash:" }, 0, 5);
        _lblExpectedVal = new LabelControl { Text = "0.00", Appearance = { Font = new Font(Font.FontFamily, 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(13, 148, 136) } };
        infoGrid.Controls.Add(_lblExpectedVal, 1, 5);

        infoGrid.Controls.Add(new LabelControl { Text = "Counted Cash:" }, 2, 5);
        _lblCountedVal = new LabelControl { Text = "0.00", Appearance = { Font = new Font(Font.FontFamily, 9.5f, FontStyle.Bold) } };
        infoGrid.Controls.Add(_lblCountedVal, 3, 5);

        infoGrid.Controls.Add(new LabelControl { Text = "Cash Variance:" }, 0, 6);
        _lblVarianceVal = new LabelControl { Text = "0.00", Appearance = { Font = new Font(Font.FontFamily, 9.5f, FontStyle.Bold) } };
        infoGrid.Controls.Add(_lblVarianceVal, 1, 6);

        grpInfo.Controls.Add(infoGrid);

        // Movements Grid
        var grpMovements = new GroupControl { Text = "Expected cash · balances include filtered rows · before handover", Dock = DockStyle.Fill };
        _gridMovements = new GridControl { Dock = DockStyle.Fill };
        _viewMovements = new GridView(_gridMovements)
        {
            OptionsBehavior = { Editable = false },
            OptionsView = { ShowGroupPanel = false, ShowFooter = false, ShowAutoFilterRow = true, ColumnAutoWidth = false }
        };
        _gridMovements.MainView = _viewMovements;
        grpMovements.Controls.Add(_gridMovements);

        // Close Button
        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, DesktopDpi.Scale(6, this), 0, 0)
        };
        _btnClose = new SimpleButton { Text = "Close", DialogResult = DialogResult.OK, Size = new Size(DesktopDpi.Scale(110, this), DesktopDpi.Scale(36, this)) };
        btnPanel.Controls.Add(_btnClose);
        _preview.Size = new Size(DesktopDpi.Scale(150, this), _btnClose.Height);
        btnPanel.Controls.Add(_preview);

        mainPanel.Controls.Add(_lblHeader, 0, 0);
        mainPanel.Controls.Add(grpInfo, 0, 1);
        mainPanel.Controls.Add(grpMovements, 0, 2);
        mainPanel.Controls.Add(btnPanel, 0, 3);

        Controls.Add(mainPanel);
        CancelButton = _btnClose;

        Load += ShiftDetailDialog_Load;

        AppearanceManager.Apply(this, "Restaurant", nameof(ShiftDetailDialog));
    }

    private async void ShiftDetailDialog_Load(object? sender, EventArgs e)
    {
        if (DesignModeHelper.IsInDesignMode) return;

        try
        {
            var summary = await _mediator.Send(new GetShiftSummaryQuery(_shiftId));
            if (summary != null)
            {
                _lblHeader.Text = $"Shift #{summary.Shift.ShiftNumber} Details";
                _lblStatusVal.Text = summary.Shift.Status;
                _lblCashierVal.Text = UserDisplayNameHelper.FormatCashierName(summary.Shift.CashierName);
                _lblOpenedVal.Text = DateTimeDisplay.FormatDateTime(summary.Shift.OpenedAtUtc);
                _lblClosedVal.Text = summary.Shift.ClosedAtUtc.HasValue ? DateTimeDisplay.FormatDateTime(summary.Shift.ClosedAtUtc.Value) : "Still Open";

                _lblStartingVal.Text = CurrencyDisplay.Format(summary.StartingCash);
                _lblCashSalesVal.Text = CurrencyDisplay.Format(summary.CashSales);
                _lblCashCollectionsVal.Text = CurrencyDisplay.Format(summary.CashCollections);
                _lblCardSalesVal.Text = CurrencyDisplay.Format(summary.CardSales + summary.OtherSales);
                _lblCashRefundsVal.Text = CurrencyDisplay.Format(summary.CashRefunds);
                _lblCreditRefundsVal.Text = CurrencyDisplay.Format(summary.CustomerAccountCreditRefunds);

                _lblExpectedVal.Text = CurrencyDisplay.Format(summary.ExpectedCash);
                var isClosed = string.Equals(summary.Shift.Status, "Closed", StringComparison.OrdinalIgnoreCase)
                               && summary.Shift.ClosedAtUtc.HasValue;
                var isOpen = string.Equals(summary.Shift.Status, "Open", StringComparison.OrdinalIgnoreCase)
                             || !summary.Shift.ClosedAtUtc.HasValue;

                _lblCountedVal.Text = isClosed
                    ? CurrencyDisplay.Format(summary.CountedCash)
                    : (isOpen ? "Open / N/A" : "-");

                if (isClosed)
                {
                    _lblVarianceVal.Text = CurrencyDisplay.Format(summary.Variance);
                    _lblVarianceVal.Appearance.ForeColor = summary.Variance == 0m
                        ? Color.FromArgb(13, 148, 136)
                        : (summary.Variance < 0 ? Color.FromArgb(220, 38, 38) : Color.DarkOrange);
                }
                else
                {
                    _lblVarianceVal.Text = isOpen ? "Open / N/A" : "-";
                    _lblVarianceVal.Appearance.ForeColor = Color.Empty;
                }

                _gridMovements.DataSource = summary.DrawerLines.Select(l => new
                {
                    Time = DateTimeDisplay.Format(l.Time), l.Type, l.Reference, l.Cashier,
                    l.Description, l.CashIn, l.CashOut, l.Balance
                }).ToList();
                _viewMovements.PopulateColumns();
                foreach (DevExpress.XtraGrid.Columns.GridColumn column in _viewMovements.Columns)
                {
                    column.MinWidth = DesktopDpi.Scale(column.FieldName switch
                    {
                        "Time" => 195, "Description" => 280, "Reference" => 300,
                        "Cashier" or "Type" => 155, _ => 110
                    }, this);
                    if (column.FieldName is "CashIn" or "CashOut" or "Balance")
                    {
                        column.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                        column.DisplayFormat.FormatString = "n2";
                    }
                }
                if (isClosed)
                {
                    _preview.Enabled = true;
                    _preview.Click += async (_, _) =>
                    {
                        _preview.Enabled = false;
                        try
                        {
                            var branch = await _mediator.Send(new Clovent.Identity.Application.Branches.Queries.GetBranchByIdQuery(summary.Shift.BranchId));
                            var company = await _mediator.Send(new Clovent.Identity.Application.Companies.Queries.GetCompanyByIdQuery(branch.CompanyId));
                            var terminal = await _mediator.Send(new Clovent.MasterData.Application.Terminals.Queries.GetTerminalByIdQuery(summary.Shift.TerminalId));
                            if (IsDisposed) return;
                            using var preview = new Clovent.Desktop.Restaurant.Orders.ReceiptPreviewForm(
                                ClosingReceipt.Format(summary, company.Name, branch.Name, terminal.Name));
                            preview.ShowDialog(this);
                        }
                        catch (Exception ex) { if (!IsDisposed) XtraMessageBox.Show(this, ex.Message, "Closing receipt"); }
                        finally { if (!IsDisposed) _preview.Enabled = true; }
                    };
                }
            }
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(this, $"Failed to load shift details: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
