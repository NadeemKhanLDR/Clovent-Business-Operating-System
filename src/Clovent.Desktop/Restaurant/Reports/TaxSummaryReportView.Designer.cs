using System.Drawing;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Forms.Base.Appearance;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace Clovent.Desktop.Restaurant.Reports;

partial class TaxSummaryReportView
{
    private System.ComponentModel.IContainer components = null;

    private readonly TableLayoutPanel _rootLayout = new();
    private readonly PanelControl _filterPanel = new();
    private readonly LabelControl _warehouseLabel = new();
    private readonly ComboBoxEdit _warehouseCombo = new();
    private readonly LabelControl _periodLabel = new();
    private readonly ComboBoxEdit _periodCombo = new();
    private readonly LabelControl _fromLabel = new();
    private readonly DateEdit _fromDateEdit = new();
    private readonly LabelControl _toLabel = new();
    private readonly DateEdit _toDateEdit = new();
    private readonly SimpleButton _refreshButton = new();

    private readonly PanelControl _kpiPanel = new();
    private readonly LabelControl _kpiGrossSales = new();
    private readonly LabelControl _kpiTaxableBase = new();
    private readonly LabelControl _kpiTaxCharged = new();
    private readonly LabelControl _kpiTaxRefunded = new();
    private readonly LabelControl _kpiNetTax = new();
    private readonly LabelControl _kpiNetSales = new();

    private readonly GridControl _gridControl = new();
    private readonly GridView _gridView = new();

    /// <summary>Standard Designer-generated disposal of components.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            AppearanceManager.Changed -= AppearanceManager_Changed;
            _gate.Dispose();
            _scope.Dispose();
            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        SuspendLayout();
        // 
        // TaxSummaryReportView
        // 
        Name = "TaxSummaryReportView";
        Size = new Size(1141, 732);
        Load += TaxSummaryReportView_Load;
        ResumeLayout(false);
    }

    private void BuildLayout()
    {
        _rootLayout.Dock = DockStyle.Fill;
        _rootLayout.ColumnCount = 1;
        _rootLayout.RowCount = 3;
        _rootLayout.Padding = new Padding(12);
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        // 1. Filter Strip
        _filterPanel.Dock = DockStyle.Fill;
        _filterPanel.AutoSize = true;
        _filterPanel.MinimumSize = new Size(0, 56);
        _filterPanel.Padding = new Padding(10, 8, 10, 8);
        _filterPanel.Margin = new Padding(0, 0, 0, 10);

        var filterFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        _warehouseLabel.Text = "Warehouse:";
        _warehouseLabel.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _warehouseLabel.Appearance.Options.UseFont = true;
        _warehouseLabel.Padding = new Padding(0, 7, 6, 0);
        _warehouseCombo.Width = 220;
        _warehouseCombo.Font = new Font("Segoe UI", 9.5F);
        _warehouseCombo.Properties.AutoHeight = false;
        _warehouseCombo.Height = 32;
        _warehouseCombo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        _periodLabel.Text = "Period:";
        _periodLabel.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _periodLabel.Appearance.Options.UseFont = true;
        _periodLabel.Padding = new Padding(12, 7, 6, 0);
        _periodCombo.Width = 140;
        _periodCombo.Font = new Font("Segoe UI", 9.5F);
        _periodCombo.Properties.AutoHeight = false;
        _periodCombo.Height = 32;
        _periodCombo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        _fromLabel.Text = "From:";
        _fromLabel.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _fromLabel.Appearance.Options.UseFont = true;
        _fromLabel.Padding = new Padding(12, 7, 6, 0);
        _fromDateEdit.Width = 135;
        _fromDateEdit.Font = new Font("Segoe UI", 9.5F);
        _fromDateEdit.Properties.AutoHeight = false;
        _fromDateEdit.Height = 32;

        _toLabel.Text = "To:";
        _toLabel.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _toLabel.Appearance.Options.UseFont = true;
        _toLabel.Padding = new Padding(12, 7, 6, 0);
        _toDateEdit.Width = 135;
        _toDateEdit.Font = new Font("Segoe UI", 9.5F);
        _toDateEdit.Properties.AutoHeight = false;
        _toDateEdit.Height = 32;

        _refreshButton.Text = "Generate Report";
        _refreshButton.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _refreshButton.Appearance.Options.UseFont = true;
        _refreshButton.AutoSize = true;
        _refreshButton.Margin = new Padding(16, 0, 0, 0);
        _refreshButton.Size = new Size(140, 32);
        _refreshButton.MinimumSize = new Size(140, 32);

        filterFlow.Controls.Add(_warehouseLabel);
        filterFlow.Controls.Add(_warehouseCombo);
        filterFlow.Controls.Add(_periodLabel);
        filterFlow.Controls.Add(_periodCombo);
        filterFlow.Controls.Add(_fromLabel);
        filterFlow.Controls.Add(_fromDateEdit);
        filterFlow.Controls.Add(_toLabel);
        filterFlow.Controls.Add(_toDateEdit);
        filterFlow.Controls.Add(_refreshButton);

        _filterPanel.Controls.Add(filterFlow);
        _rootLayout.Controls.Add(_filterPanel, 0, 0);

        // 2. KPI Summary Strip
        _kpiPanel.Dock = DockStyle.Fill;
        _kpiPanel.AutoSize = true;
        _kpiPanel.MinimumSize = new Size(0, 42);
        _kpiPanel.Padding = new Padding(10);
        _kpiPanel.Margin = new Padding(0, 0, 0, 10);

        var kpiFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        void StyleKpi(LabelControl lbl, string text, Color color)
        {
            lbl.Text = text;
            lbl.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lbl.Appearance.ForeColor = color;
            lbl.Appearance.Options.UseFont = true;
            lbl.Appearance.Options.UseForeColor = true;
            lbl.Padding = new Padding(0, 0, 24, 6);
        }

        StyleKpi(_kpiGrossSales, "Gross Sales: 0.00", Color.Black);
        StyleKpi(_kpiTaxableBase, "Taxable Base: 0.00", Color.Black);
        StyleKpi(_kpiTaxCharged, "Tax Charged: 0.00", Color.SteelBlue);
        StyleKpi(_kpiTaxRefunded, "Tax Refunded: 0.00", Color.IndianRed);
        StyleKpi(_kpiNetTax, "Net Tax Payable: 0.00", Color.DarkGreen);
        StyleKpi(_kpiNetSales, "Net Sales: 0.00", Color.Black);

        kpiFlow.Controls.Add(_kpiGrossSales);
        kpiFlow.Controls.Add(_kpiTaxableBase);
        kpiFlow.Controls.Add(_kpiTaxCharged);
        kpiFlow.Controls.Add(_kpiTaxRefunded);
        kpiFlow.Controls.Add(_kpiNetTax);
        kpiFlow.Controls.Add(_kpiNetSales);

        _kpiPanel.Controls.Add(kpiFlow);
        _rootLayout.Controls.Add(_kpiPanel, 0, 1);

        // 3. Grid
        _gridControl.Dock = DockStyle.Fill;
        _gridControl.MainView = _gridView;
        _gridControl.ViewCollection.Add(_gridView);
        _gridView.OptionsView.ShowGroupPanel = false;
        _gridView.OptionsView.ShowIndicator = false;
        _gridView.OptionsBehavior.Editable = false;
        _gridView.RowHeight = 28;

        _rootLayout.Controls.Add(_gridControl, 0, 2);
        Controls.Add(_rootLayout);
    }
}
