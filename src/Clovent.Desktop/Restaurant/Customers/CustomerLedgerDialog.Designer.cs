using System.Drawing;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Forms.Base.Appearance;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace Clovent.Desktop.Restaurant.Customers;

partial class CustomerLedgerDialog
{
    private System.ComponentModel.IContainer components = null;

    private LabelControl _titleLabel;
    private LabelControl _customerLabel;
    private LabelControl _subtitleLabel;

    private GridControl _ledgerGrid;
    private GridView _ledgerGridView;
    private SimpleButton _closeButton;

    private LabelControl _outstandingVal;
    private LabelControl _limitVal;
    private LabelControl _availableVal;
    private LabelControl _totalDebitVal;
    private LabelControl _totalCreditVal;

    // Filters and Tools
    private LabelControl _lblPeriod;
    private LabelControl _lblFrom;
    private LabelControl _lblTo;
    private LabelControl _lblType;
    private LabelControl _lblSearch;
    private LabelControl _lblStatus;
    private ComboBoxEdit _periodCombo;
    private DateEdit _dateFrom;
    private DateEdit _dateTo;
    private ComboBoxEdit _comboType;
    private TextEdit _txtSearchRef;
    private SimpleButton _btnLoadLedger;
    private SimpleButton _btnClear;
    private SimpleButton _btnPrint;
    private SimpleButton _btnExportPdf;
    private SimpleButton _btnExportExcel;

    // Layout Panels
    private TableLayoutPanel root;
    private FlowLayoutPanel titleRow;
    private TableLayoutPanel summaryPanel;
    private PanelControl cardPanel1;
    private TableLayoutPanel cardLayout1;
    private LabelControl cardTitle1;
    private PanelControl cardPanel2;
    private TableLayoutPanel cardLayout2;
    private LabelControl cardTitle2;
    private PanelControl cardPanel3;
    private TableLayoutPanel cardLayout3;
    private LabelControl cardTitle3;
    private PanelControl cardPanel4;
    private TableLayoutPanel cardLayout4;
    private LabelControl cardTitle4;
    private PanelControl cardPanel5;
    private TableLayoutPanel cardLayout5;
    private LabelControl cardTitle5;
    private TableLayoutPanel filterPanel;
    private TableLayoutPanel searchToolsRow;
    private PanelControl toolsPanel;
    private FlowLayoutPanel toolsFlowLeft;
    private FlowLayoutPanel toolsFlowRight;
    private TableLayoutPanel actionPanel;

    /// <summary>Clean up any resources being used.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            AppearanceManager.Changed -= AppearanceManager_Changed;
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        titleRow = new FlowLayoutPanel();
        _titleLabel = new LabelControl();
        _customerLabel = new LabelControl();
        _subtitleLabel = new LabelControl();
        _ledgerGrid = new GridControl();
        _ledgerGridView = new GridView();
        colDate = new DevExpress.XtraGrid.Columns.GridColumn();
        colReference = new DevExpress.XtraGrid.Columns.GridColumn();
        colDescription = new DevExpress.XtraGrid.Columns.GridColumn();
        colDebit = new DevExpress.XtraGrid.Columns.GridColumn();
        colCredit = new DevExpress.XtraGrid.Columns.GridColumn();
        colRunningBalance = new DevExpress.XtraGrid.Columns.GridColumn();
        _closeButton = new SimpleButton();
        _lblPeriod = new LabelControl();
        _lblFrom = new LabelControl();
        _lblTo = new LabelControl();
        _lblType = new LabelControl();
        _lblSearch = new LabelControl();
        _lblStatus = new LabelControl();
        _periodCombo = new ComboBoxEdit();
        _dateFrom = new DateEdit();
        _dateTo = new DateEdit();
        _comboType = new ComboBoxEdit();
        _txtSearchRef = new TextEdit();
        _btnLoadLedger = new SimpleButton();
        _btnClear = new SimpleButton();
        _btnPrint = new SimpleButton();
        _btnExportPdf = new SimpleButton();
        _btnExportExcel = new SimpleButton();
        root = new TableLayoutPanel();
        summaryPanel = new TableLayoutPanel();
        cardPanel1 = new PanelControl();
        cardLayout1 = new TableLayoutPanel();
        cardTitle1 = new LabelControl();
        _outstandingVal = new LabelControl();
        cardPanel2 = new PanelControl();
        cardLayout2 = new TableLayoutPanel();
        cardTitle2 = new LabelControl();
        _limitVal = new LabelControl();
        cardPanel3 = new PanelControl();
        cardLayout3 = new TableLayoutPanel();
        cardTitle3 = new LabelControl();
        _availableVal = new LabelControl();
        cardPanel4 = new PanelControl();
        cardLayout4 = new TableLayoutPanel();
        cardTitle4 = new LabelControl();
        _totalDebitVal = new LabelControl();
        cardPanel5 = new PanelControl();
        cardLayout5 = new TableLayoutPanel();
        cardTitle5 = new LabelControl();
        _totalCreditVal = new LabelControl();
        filterPanel = new TableLayoutPanel();
        searchToolsRow = new TableLayoutPanel();
        toolsPanel = new PanelControl();
        toolsFlowLeft = new FlowLayoutPanel();
        toolsFlowRight = new FlowLayoutPanel();
        actionPanel = new TableLayoutPanel();
        titleRow.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_ledgerGrid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_ledgerGridView).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_periodCombo.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_dateFrom.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_dateFrom.Properties.CalendarTimeProperties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_dateTo.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_dateTo.Properties.CalendarTimeProperties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_comboType.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtSearchRef.Properties).BeginInit();
        root.SuspendLayout();
        summaryPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)cardPanel1).BeginInit();
        cardPanel1.SuspendLayout();
        cardLayout1.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)cardPanel2).BeginInit();
        cardPanel2.SuspendLayout();
        cardLayout2.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)cardPanel3).BeginInit();
        cardPanel3.SuspendLayout();
        cardLayout3.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)cardPanel4).BeginInit();
        cardPanel4.SuspendLayout();
        cardLayout4.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)cardPanel5).BeginInit();
        cardPanel5.SuspendLayout();
        cardLayout5.SuspendLayout();
        filterPanel.SuspendLayout();
        searchToolsRow.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)toolsPanel).BeginInit();
        toolsPanel.SuspendLayout();
        toolsFlowLeft.SuspendLayout();
        toolsFlowRight.SuspendLayout();
        actionPanel.SuspendLayout();
        SuspendLayout();
        // 
        // titleRow
        // 
        titleRow.Controls.Add(_titleLabel);
        titleRow.Controls.Add(_customerLabel);
        titleRow.Dock = DockStyle.Fill;
        titleRow.Location = new Point(16, 12);
        titleRow.Margin = new Padding(0, 0, 0, 2);
        titleRow.Name = "titleRow";
        titleRow.Size = new Size(1006, 26);
        titleRow.TabIndex = 0;
        titleRow.WrapContents = false;
        // 
        // _titleLabel
        // 
        _titleLabel.Appearance.Font = new Font("Segoe UI", 12.5F, FontStyle.Bold);
        _titleLabel.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _titleLabel.Appearance.Options.UseFont = true;
        _titleLabel.Appearance.Options.UseForeColor = true;
        _titleLabel.Location = new Point(0, 0);
        _titleLabel.Margin = new Padding(0, 0, 10, 0);
        _titleLabel.Name = "_titleLabel";
        _titleLabel.Size = new Size(264, 23);
        _titleLabel.TabIndex = 0;
        _titleLabel.Text = "CUSTOMER LEDGER STATEMENT";
        // 
        // _customerLabel
        // 
        _customerLabel.Appearance.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
        _customerLabel.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _customerLabel.Appearance.Options.UseFont = true;
        _customerLabel.Appearance.Options.UseForeColor = true;
        _customerLabel.Location = new Point(274, 0);
        _customerLabel.Margin = new Padding(0);
        _customerLabel.Name = "_customerLabel";
        _customerLabel.Size = new Size(0, 20);
        _customerLabel.TabIndex = 1;
        // 
        // _subtitleLabel
        // 
        _subtitleLabel.Appearance.Font = new Font("Segoe UI", 9F);
        _subtitleLabel.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        _subtitleLabel.Appearance.Options.UseFont = true;
        _subtitleLabel.Appearance.Options.UseForeColor = true;
        _subtitleLabel.Dock = DockStyle.Fill;
        _subtitleLabel.Location = new Point(16, 40);
        _subtitleLabel.Margin = new Padding(0, 0, 0, 4);
        _subtitleLabel.Name = "_subtitleLabel";
        _subtitleLabel.Size = new Size(1006, 18);
        _subtitleLabel.TabIndex = 1;
        _subtitleLabel.Text = "Review customer debits, payments and running balance.";
        // 
        // _ledgerGrid
        // 
        _ledgerGrid.Dock = DockStyle.Fill;
        _ledgerGrid.Location = new Point(19, 261);
        _ledgerGrid.MainView = _ledgerGridView;
        _ledgerGrid.Name = "_ledgerGrid";
        _ledgerGrid.Size = new Size(1000, 324);
        _ledgerGrid.TabIndex = 6;
        _ledgerGrid.ViewCollection.AddRange(new DevExpress.XtraGrid.Views.Base.BaseView[] { _ledgerGridView });
        // 
        // _ledgerGridView
        // 
        _ledgerGridView.Appearance.Row.Font = new Font("Segoe UI", 9.5F);
        _ledgerGridView.Appearance.Row.Options.UseFont = true;
        _ledgerGridView.ColumnPanelRowHeight = 32;
        _ledgerGridView.Columns.AddRange(new DevExpress.XtraGrid.Columns.GridColumn[] { colDate, colReference, colDescription, colDebit, colCredit, colRunningBalance });
        _ledgerGridView.GridControl = _ledgerGrid;
        _ledgerGridView.Name = "_ledgerGridView";
        _ledgerGridView.OptionsBehavior.Editable = false;
        _ledgerGridView.OptionsView.ShowGroupPanel = false;
        _ledgerGridView.RowHeight = 30;
        _ledgerGridView.CustomDrawEmptyForeground += LedgerGridView_CustomDrawEmptyForeground;
        _ledgerGridView.CustomColumnDisplayText += LedgerGridView_CustomColumnDisplayText;
        // 
        // colDate
        // 
        colDate.AppearanceHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        colDate.AppearanceHeader.Options.UseFont = true;
        colDate.Caption = "Date";
        colDate.FieldName = "Date";
        colDate.MinWidth = 110;
        colDate.Name = "colDate";
        colDate.Visible = true;
        colDate.VisibleIndex = 0;
        colDate.Width = 130;
        // 
        // colReference
        // 
        colReference.Caption = "Reference";
        colReference.FieldName = "Reference";
        colReference.Name = "colReference";
        colReference.Visible = true;
        colReference.VisibleIndex = 1;
        // 
        // colDescription
        // 
        colDescription.Caption = "Description / Type";
        colDescription.FieldName = "Description";
        colDescription.Name = "colDescription";
        colDescription.Visible = true;
        colDescription.VisibleIndex = 2;
        // 
        // colDebit
        // 
        colDebit.AppearanceCell.Options.UseTextOptions = true;
        colDebit.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        colDebit.AppearanceHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        colDebit.AppearanceHeader.Options.UseFont = true;
        colDebit.AppearanceHeader.Options.UseTextOptions = true;
        colDebit.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        colDebit.Caption = "Debit (Sale)";
        colDebit.FieldName = "Debit";
        colDebit.MinWidth = 95;
        colDebit.Name = "colDebit";
        colDebit.Visible = true;
        colDebit.VisibleIndex = 3;
        colDebit.Width = 110;
        // 
        // colCredit
        // 
        colCredit.AppearanceCell.Options.UseTextOptions = true;
        colCredit.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        colCredit.AppearanceHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        colCredit.AppearanceHeader.Options.UseFont = true;
        colCredit.AppearanceHeader.Options.UseTextOptions = true;
        colCredit.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        colCredit.Caption = "Credit (Payment)";
        colCredit.FieldName = "Credit";
        colCredit.MinWidth = 95;
        colCredit.Name = "colCredit";
        colCredit.Visible = true;
        colCredit.VisibleIndex = 4;
        colCredit.Width = 110;
        // 
        // colRunningBalance
        // 
        colRunningBalance.Caption = "Running Balance";
        colRunningBalance.FieldName = "RunningBalance";
        colRunningBalance.Name = "colRunningBalance";
        colRunningBalance.Visible = true;
        colRunningBalance.VisibleIndex = 5;
        // 
        // _closeButton
        // 
        _closeButton.Anchor = AnchorStyles.Right;
        _closeButton.DialogResult = DialogResult.OK;
        _closeButton.Location = new Point(883, 3);
        _closeButton.MinimumSize = new Size(120, 36);
        _closeButton.Name = "_closeButton";
        _closeButton.Size = new Size(120, 36);
        _closeButton.TabIndex = 1;
        _closeButton.Text = "Close";
        // 
        // _lblPeriod
        // 
        _lblPeriod.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _lblPeriod.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _lblPeriod.Appearance.Options.UseFont = true;
        _lblPeriod.Appearance.Options.UseForeColor = true;
        _lblPeriod.Dock = DockStyle.Fill;
        _lblPeriod.Location = new Point(0, 2);
        _lblPeriod.Margin = new Padding(0, 2, 0, 2);
        _lblPeriod.Name = "_lblPeriod";
        _lblPeriod.Size = new Size(140, 18);
        _lblPeriod.TabIndex = 0;
        _lblPeriod.Text = "Report Period";
        // 
        // _lblFrom
        // 
        _lblFrom.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _lblFrom.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _lblFrom.Appearance.Options.UseFont = true;
        _lblFrom.Appearance.Options.UseForeColor = true;
        _lblFrom.Dock = DockStyle.Fill;
        _lblFrom.Location = new Point(140, 2);
        _lblFrom.Margin = new Padding(0, 2, 0, 2);
        _lblFrom.Name = "_lblFrom";
        _lblFrom.Size = new Size(130, 18);
        _lblFrom.TabIndex = 1;
        _lblFrom.Text = "From";
        // 
        // _lblTo
        // 
        _lblTo.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _lblTo.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _lblTo.Appearance.Options.UseFont = true;
        _lblTo.Appearance.Options.UseForeColor = true;
        _lblTo.Dock = DockStyle.Fill;
        _lblTo.Location = new Point(270, 2);
        _lblTo.Margin = new Padding(0, 2, 0, 2);
        _lblTo.Name = "_lblTo";
        _lblTo.Size = new Size(130, 18);
        _lblTo.TabIndex = 2;
        _lblTo.Text = "To";
        // 
        // _lblType
        // 
        _lblType.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _lblType.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _lblType.Appearance.Options.UseFont = true;
        _lblType.Appearance.Options.UseForeColor = true;
        _lblType.Dock = DockStyle.Fill;
        _lblType.Location = new Point(400, 2);
        _lblType.Margin = new Padding(0, 2, 0, 2);
        _lblType.Name = "_lblType";
        _lblType.Size = new Size(160, 18);
        _lblType.TabIndex = 3;
        _lblType.Text = "Transactions";
        // 
        // _lblSearch
        // 
        _lblSearch.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _lblSearch.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _lblSearch.Appearance.Options.UseFont = true;
        _lblSearch.Appearance.Options.UseForeColor = true;
        _lblSearch.Dock = DockStyle.Fill;
        _lblSearch.Location = new Point(16, 202);
        _lblSearch.Margin = new Padding(0, 4, 0, 2);
        _lblSearch.Name = "_lblSearch";
        _lblSearch.Size = new Size(1006, 18);
        _lblSearch.TabIndex = 4;
        _lblSearch.Text = "Reference / Description";
        // 
        // _lblStatus
        // 
        _lblStatus.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Italic);
        _lblStatus.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _lblStatus.Appearance.Options.UseFont = true;
        _lblStatus.Appearance.Options.UseForeColor = true;
        _lblStatus.Appearance.Options.UseTextOptions = true;
        _lblStatus.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblStatus.AutoSizeMode = LabelAutoSizeMode.None;
        _lblStatus.Dock = DockStyle.Fill;
        _lblStatus.Location = new Point(3, 3);
        _lblStatus.Name = "_lblStatus";
        _lblStatus.Size = new Size(874, 36);
        _lblStatus.TabIndex = 0;
        // 
        // _periodCombo
        // 
        _periodCombo.Dock = DockStyle.Fill;
        _periodCombo.Location = new Point(3, 25);
        _periodCombo.Name = "_periodCombo";
        _periodCombo.Properties.Appearance.Font = new Font("Segoe UI", 9F);
        _periodCombo.Properties.Appearance.Options.UseFont = true;
        _periodCombo.Properties.AppearanceDropDown.Font = new Font("Segoe UI", 9F);
        _periodCombo.Properties.AppearanceDropDown.Options.UseFont = true;
        _periodCombo.Properties.Items.AddRange(new object[] { "Today", "Yesterday", "This Week", "Last Week", "This Month", "Last Month", "This Quarter", "Last Quarter", "This Year", "Last Year", "Last 7 Days", "Last 30 Days", "Custom", "All Time" });
        _periodCombo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _periodCombo.Size = new Size(134, 22);
        _periodCombo.TabIndex = 4;
        _periodCombo.SelectedIndexChanged += PeriodCombo_SelectedIndexChanged;
        // 
        // _dateFrom
        // 
        _dateFrom.Dock = DockStyle.Fill;
        _dateFrom.EditValue = new DateTime(2026, 12, 5, 0, 0, 0, 0);
        _dateFrom.Location = new Point(143, 25);
        _dateFrom.Name = "_dateFrom";
        _dateFrom.Properties.Appearance.Font = new Font("Segoe UI", 9F);
        _dateFrom.Properties.Appearance.Options.UseFont = true;
        _dateFrom.Properties.NullValuePrompt = "From Date";
        _dateFrom.Size = new Size(124, 22);
        _dateFrom.TabIndex = 5;
        _dateFrom.EditValueChanged += DateEdit_EditValueChanged;
        // 
        // _dateTo
        // 
        _dateTo.Dock = DockStyle.Fill;
        _dateTo.EditValue = new DateTime(2026, 12, 5, 0, 0, 0, 0);
        _dateTo.Location = new Point(273, 25);
        _dateTo.Name = "_dateTo";
        _dateTo.Properties.Appearance.Font = new Font("Segoe UI", 9F);
        _dateTo.Properties.Appearance.Options.UseFont = true;
        _dateTo.Properties.NullValuePrompt = "To Date";
        _dateTo.Size = new Size(124, 22);
        _dateTo.TabIndex = 6;
        _dateTo.EditValueChanged += DateEdit_EditValueChanged;
        // 
        // _comboType
        // 
        _comboType.Dock = DockStyle.Fill;
        _comboType.EditValue = "All Transactions";
        _comboType.Location = new Point(403, 25);
        _comboType.Name = "_comboType";
        _comboType.Properties.Appearance.Font = new Font("Segoe UI", 9F);
        _comboType.Properties.Appearance.Options.UseFont = true;
        _comboType.Properties.Items.AddRange(new object[] { "All Transactions", "Sales (Debits)", "Payments (Credits)", "Opening Balance" });
        _comboType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _comboType.Size = new Size(154, 22);
        _comboType.TabIndex = 7;
        _comboType.SelectedIndexChanged += Filter_EditValueChanged;
        // 
        // _txtSearchRef
        // 
        _txtSearchRef.Dock = DockStyle.Fill;
        _txtSearchRef.Location = new Point(0, 2);
        _txtSearchRef.Margin = new Padding(0, 2, 8, 2);
        _txtSearchRef.Name = "_txtSearchRef";
        _txtSearchRef.Properties.Appearance.Font = new Font("Segoe UI", 9F);
        _txtSearchRef.Properties.Appearance.Options.UseFont = true;
        _txtSearchRef.Properties.NullValuePrompt = "Search reference or description...";
        _txtSearchRef.Size = new Size(272, 22);
        _txtSearchRef.TabIndex = 0;
        _txtSearchRef.EditValueChanged += Filter_EditValueChanged;
        // 
        // _btnLoadLedger
        // 
        _btnLoadLedger.Appearance.BackColor = Color.FromArgb(13, 148, 136);
        _btnLoadLedger.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _btnLoadLedger.Appearance.ForeColor = Color.White;
        _btnLoadLedger.Appearance.Options.UseBackColor = true;
        _btnLoadLedger.Appearance.Options.UseFont = true;
        _btnLoadLedger.Appearance.Options.UseForeColor = true;
        _btnLoadLedger.Cursor = Cursors.Hand;
        _btnLoadLedger.Location = new Point(0, 0);
        _btnLoadLedger.Margin = new Padding(0, 0, 6, 0);
        _btnLoadLedger.MinimumSize = new Size(110, 32);
        _btnLoadLedger.Name = "_btnLoadLedger";
        _btnLoadLedger.Size = new Size(110, 32);
        _btnLoadLedger.TabIndex = 0;
        _btnLoadLedger.Text = "Load Ledger";
        _btnLoadLedger.Click += BtnLoadLedger_Click;
        // 
        // _btnClear
        // 
        _btnClear.Appearance.Font = new Font("Segoe UI", 9F);
        _btnClear.Appearance.Options.UseFont = true;
        _btnClear.Cursor = Cursors.Hand;
        _btnClear.Location = new Point(116, 0);
        _btnClear.Margin = new Padding(0, 0, 6, 0);
        _btnClear.MinimumSize = new Size(70, 32);
        _btnClear.Name = "_btnClear";
        _btnClear.Size = new Size(75, 32);
        _btnClear.TabIndex = 1;
        _btnClear.Text = "Clear";
        _btnClear.Click += BtnClear_Click;
        // 
        // _btnPrint
        // 
        _btnPrint.Appearance.Font = new Font("Segoe UI", 9F);
        _btnPrint.Appearance.Options.UseFont = true;
        _btnPrint.Cursor = Cursors.Hand;
        _btnPrint.Location = new Point(0, 0);
        _btnPrint.Margin = new Padding(0, 0, 6, 0);
        _btnPrint.MinimumSize = new Size(70, 32);
        _btnPrint.Name = "_btnPrint";
        _btnPrint.Size = new Size(75, 32);
        _btnPrint.TabIndex = 0;
        _btnPrint.Text = "Print";
        _btnPrint.Click += BtnPrint_Click;
        // 
        // _btnExportPdf
        // 
        _btnExportPdf.Appearance.Font = new Font("Segoe UI", 9F);
        _btnExportPdf.Appearance.Options.UseFont = true;
        _btnExportPdf.Cursor = Cursors.Hand;
        _btnExportPdf.Location = new Point(81, 0);
        _btnExportPdf.Margin = new Padding(0, 0, 6, 0);
        _btnExportPdf.MinimumSize = new Size(60, 32);
        _btnExportPdf.Name = "_btnExportPdf";
        _btnExportPdf.Size = new Size(75, 32);
        _btnExportPdf.TabIndex = 1;
        _btnExportPdf.Text = "PDF";
        _btnExportPdf.Click += BtnExportPdf_Click;
        // 
        // _btnExportExcel
        // 
        _btnExportExcel.Appearance.Font = new Font("Segoe UI", 9F);
        _btnExportExcel.Appearance.Options.UseFont = true;
        _btnExportExcel.Cursor = Cursors.Hand;
        _btnExportExcel.Location = new Point(162, 0);
        _btnExportExcel.Margin = new Padding(0);
        _btnExportExcel.MinimumSize = new Size(65, 32);
        _btnExportExcel.Name = "_btnExportExcel";
        _btnExportExcel.Size = new Size(75, 32);
        _btnExportExcel.TabIndex = 2;
        _btnExportExcel.Text = "Excel";
        _btnExportExcel.Click += BtnExportExcel_Click;
        // 
        // root
        // 
        root.ColumnCount = 1;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.Controls.Add(titleRow, 0, 0);
        root.Controls.Add(_subtitleLabel, 0, 1);
        root.Controls.Add(summaryPanel, 0, 2);
        root.Controls.Add(filterPanel, 0, 3);
        root.Controls.Add(_lblSearch, 0, 4);
        root.Controls.Add(searchToolsRow, 0, 5);
        root.Controls.Add(_ledgerGrid, 0, 6);
        root.Controls.Add(actionPanel, 0, 7);
        root.Dock = DockStyle.Fill;
        root.Location = new Point(0, 0);
        root.Name = "root";
        root.Padding = new Padding(16, 12, 16, 12);
        root.RowCount = 8;
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
        root.Size = new Size(1038, 648);
        root.TabIndex = 0;
        // 
        // summaryPanel
        // 
        summaryPanel.ColumnCount = 5;
        summaryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        summaryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        summaryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        summaryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        summaryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        summaryPanel.Controls.Add(cardPanel1, 0, 0);
        summaryPanel.Controls.Add(cardPanel2, 1, 0);
        summaryPanel.Controls.Add(cardPanel3, 2, 0);
        summaryPanel.Controls.Add(cardPanel4, 3, 0);
        summaryPanel.Controls.Add(cardPanel5, 4, 0);
        summaryPanel.Dock = DockStyle.Fill;
        summaryPanel.Location = new Point(16, 62);
        summaryPanel.Margin = new Padding(0, 0, 0, 8);
        summaryPanel.Name = "summaryPanel";
        summaryPanel.RowCount = 1;
        summaryPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        summaryPanel.Size = new Size(1006, 70);
        summaryPanel.TabIndex = 2;
        // 
        // cardPanel1
        // 
        cardPanel1.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        cardPanel1.Controls.Add(cardLayout1);
        cardPanel1.Dock = DockStyle.Fill;
        cardPanel1.Location = new Point(3, 3);
        cardPanel1.Name = "cardPanel1";
        cardPanel1.Size = new Size(195, 64);
        cardPanel1.TabIndex = 0;
        // 
        // cardLayout1
        // 
        cardLayout1.ColumnCount = 1;
        cardLayout1.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        cardLayout1.Controls.Add(cardTitle1, 0, 0);
        cardLayout1.Controls.Add(_outstandingVal, 0, 1);
        cardLayout1.Dock = DockStyle.Fill;
        cardLayout1.Location = new Point(2, 2);
        cardLayout1.Name = "cardLayout1";
        cardLayout1.Padding = new Padding(4);
        cardLayout1.RowCount = 2;
        cardLayout1.RowStyles.Add(new RowStyle(SizeType.Percent, 35F));
        cardLayout1.RowStyles.Add(new RowStyle(SizeType.Percent, 65F));
        cardLayout1.Size = new Size(191, 60);
        cardLayout1.TabIndex = 0;
        // 
        // cardTitle1
        // 
        cardTitle1.Appearance.Font = new Font("Segoe UI", 8F);
        cardTitle1.Appearance.ForeColor = Color.Gray;
        cardTitle1.Appearance.Options.UseFont = true;
        cardTitle1.Appearance.Options.UseForeColor = true;
        cardTitle1.Appearance.Options.UseTextOptions = true;
        cardTitle1.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        cardTitle1.Dock = DockStyle.Fill;
        cardTitle1.Location = new Point(7, 7);
        cardTitle1.Name = "cardTitle1";
        cardTitle1.Size = new Size(177, 12);
        cardTitle1.TabIndex = 0;
        cardTitle1.Text = "Outstanding Balance";
        // 
        // _outstandingVal
        // 
        _outstandingVal.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _outstandingVal.Appearance.Options.UseFont = true;
        _outstandingVal.Appearance.Options.UseTextOptions = true;
        _outstandingVal.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _outstandingVal.Dock = DockStyle.Fill;
        _outstandingVal.Location = new Point(7, 25);
        _outstandingVal.Name = "_outstandingVal";
        _outstandingVal.Size = new Size(177, 28);
        _outstandingVal.TabIndex = 1;
        _outstandingVal.Text = "0.00";
        // 
        // cardPanel2
        // 
        cardPanel2.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        cardPanel2.Controls.Add(cardLayout2);
        cardPanel2.Dock = DockStyle.Fill;
        cardPanel2.Location = new Point(204, 3);
        cardPanel2.Name = "cardPanel2";
        cardPanel2.Size = new Size(195, 64);
        cardPanel2.TabIndex = 1;
        // 
        // cardLayout2
        // 
        cardLayout2.ColumnCount = 1;
        cardLayout2.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        cardLayout2.Controls.Add(cardTitle2, 0, 0);
        cardLayout2.Controls.Add(_limitVal, 0, 1);
        cardLayout2.Dock = DockStyle.Fill;
        cardLayout2.Location = new Point(2, 2);
        cardLayout2.Name = "cardLayout2";
        cardLayout2.Padding = new Padding(4);
        cardLayout2.RowCount = 2;
        cardLayout2.RowStyles.Add(new RowStyle(SizeType.Percent, 35F));
        cardLayout2.RowStyles.Add(new RowStyle(SizeType.Percent, 65F));
        cardLayout2.Size = new Size(191, 60);
        cardLayout2.TabIndex = 0;
        // 
        // cardTitle2
        // 
        cardTitle2.Appearance.Font = new Font("Segoe UI", 8F);
        cardTitle2.Appearance.ForeColor = Color.Gray;
        cardTitle2.Appearance.Options.UseFont = true;
        cardTitle2.Appearance.Options.UseForeColor = true;
        cardTitle2.Appearance.Options.UseTextOptions = true;
        cardTitle2.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        cardTitle2.Dock = DockStyle.Fill;
        cardTitle2.Location = new Point(7, 7);
        cardTitle2.Name = "cardTitle2";
        cardTitle2.Size = new Size(177, 12);
        cardTitle2.TabIndex = 0;
        cardTitle2.Text = "Credit Limit";
        // 
        // _limitVal
        // 
        _limitVal.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _limitVal.Appearance.Options.UseFont = true;
        _limitVal.Appearance.Options.UseTextOptions = true;
        _limitVal.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _limitVal.Dock = DockStyle.Fill;
        _limitVal.Location = new Point(7, 25);
        _limitVal.Name = "_limitVal";
        _limitVal.Size = new Size(177, 28);
        _limitVal.TabIndex = 1;
        _limitVal.Text = "0.00";
        // 
        // cardPanel3
        // 
        cardPanel3.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        cardPanel3.Controls.Add(cardLayout3);
        cardPanel3.Dock = DockStyle.Fill;
        cardPanel3.Location = new Point(405, 3);
        cardPanel3.Name = "cardPanel3";
        cardPanel3.Size = new Size(195, 64);
        cardPanel3.TabIndex = 2;
        // 
        // cardLayout3
        // 
        cardLayout3.ColumnCount = 1;
        cardLayout3.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        cardLayout3.Controls.Add(cardTitle3, 0, 0);
        cardLayout3.Controls.Add(_availableVal, 0, 1);
        cardLayout3.Dock = DockStyle.Fill;
        cardLayout3.Location = new Point(2, 2);
        cardLayout3.Name = "cardLayout3";
        cardLayout3.Padding = new Padding(4);
        cardLayout3.RowCount = 2;
        cardLayout3.RowStyles.Add(new RowStyle(SizeType.Percent, 35F));
        cardLayout3.RowStyles.Add(new RowStyle(SizeType.Percent, 65F));
        cardLayout3.Size = new Size(191, 60);
        cardLayout3.TabIndex = 0;
        // 
        // cardTitle3
        // 
        cardTitle3.Appearance.Font = new Font("Segoe UI", 8F);
        cardTitle3.Appearance.ForeColor = Color.Gray;
        cardTitle3.Appearance.Options.UseFont = true;
        cardTitle3.Appearance.Options.UseForeColor = true;
        cardTitle3.Appearance.Options.UseTextOptions = true;
        cardTitle3.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        cardTitle3.Dock = DockStyle.Fill;
        cardTitle3.Location = new Point(7, 7);
        cardTitle3.Name = "cardTitle3";
        cardTitle3.Size = new Size(177, 12);
        cardTitle3.TabIndex = 0;
        cardTitle3.Text = "Available Credit";
        // 
        // _availableVal
        // 
        _availableVal.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _availableVal.Appearance.Options.UseFont = true;
        _availableVal.Appearance.Options.UseTextOptions = true;
        _availableVal.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _availableVal.Dock = DockStyle.Fill;
        _availableVal.Location = new Point(7, 25);
        _availableVal.Name = "_availableVal";
        _availableVal.Size = new Size(177, 28);
        _availableVal.TabIndex = 1;
        _availableVal.Text = "0.00";
        // 
        // cardPanel4
        // 
        cardPanel4.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        cardPanel4.Controls.Add(cardLayout4);
        cardPanel4.Dock = DockStyle.Fill;
        cardPanel4.Location = new Point(606, 3);
        cardPanel4.Name = "cardPanel4";
        cardPanel4.Size = new Size(195, 64);
        cardPanel4.TabIndex = 3;
        // 
        // cardLayout4
        // 
        cardLayout4.ColumnCount = 1;
        cardLayout4.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        cardLayout4.Controls.Add(cardTitle4, 0, 0);
        cardLayout4.Controls.Add(_totalDebitVal, 0, 1);
        cardLayout4.Dock = DockStyle.Fill;
        cardLayout4.Location = new Point(2, 2);
        cardLayout4.Name = "cardLayout4";
        cardLayout4.Padding = new Padding(4);
        cardLayout4.RowCount = 2;
        cardLayout4.RowStyles.Add(new RowStyle(SizeType.Percent, 35F));
        cardLayout4.RowStyles.Add(new RowStyle(SizeType.Percent, 65F));
        cardLayout4.Size = new Size(191, 60);
        cardLayout4.TabIndex = 0;
        // 
        // cardTitle4
        // 
        cardTitle4.Appearance.Font = new Font("Segoe UI", 8F);
        cardTitle4.Appearance.ForeColor = Color.Gray;
        cardTitle4.Appearance.Options.UseFont = true;
        cardTitle4.Appearance.Options.UseForeColor = true;
        cardTitle4.Appearance.Options.UseTextOptions = true;
        cardTitle4.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        cardTitle4.Dock = DockStyle.Fill;
        cardTitle4.Location = new Point(7, 7);
        cardTitle4.Name = "cardTitle4";
        cardTitle4.Size = new Size(177, 12);
        cardTitle4.TabIndex = 0;
        cardTitle4.Text = "Total Purchases";
        // 
        // _totalDebitVal
        // 
        _totalDebitVal.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _totalDebitVal.Appearance.Options.UseFont = true;
        _totalDebitVal.Appearance.Options.UseTextOptions = true;
        _totalDebitVal.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _totalDebitVal.Dock = DockStyle.Fill;
        _totalDebitVal.Location = new Point(7, 25);
        _totalDebitVal.Name = "_totalDebitVal";
        _totalDebitVal.Size = new Size(177, 28);
        _totalDebitVal.TabIndex = 1;
        _totalDebitVal.Text = "0.00";
        // 
        // cardPanel5
        // 
        cardPanel5.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        cardPanel5.Controls.Add(cardLayout5);
        cardPanel5.Dock = DockStyle.Fill;
        cardPanel5.Location = new Point(807, 3);
        cardPanel5.Name = "cardPanel5";
        cardPanel5.Size = new Size(196, 64);
        cardPanel5.TabIndex = 4;
        // 
        // cardLayout5
        // 
        cardLayout5.ColumnCount = 1;
        cardLayout5.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        cardLayout5.Controls.Add(cardTitle5, 0, 0);
        cardLayout5.Controls.Add(_totalCreditVal, 0, 1);
        cardLayout5.Dock = DockStyle.Fill;
        cardLayout5.Location = new Point(2, 2);
        cardLayout5.Name = "cardLayout5";
        cardLayout5.Padding = new Padding(4);
        cardLayout5.RowCount = 2;
        cardLayout5.RowStyles.Add(new RowStyle(SizeType.Percent, 35F));
        cardLayout5.RowStyles.Add(new RowStyle(SizeType.Percent, 65F));
        cardLayout5.Size = new Size(192, 60);
        cardLayout5.TabIndex = 0;
        // 
        // cardTitle5
        // 
        cardTitle5.Appearance.Font = new Font("Segoe UI", 8F);
        cardTitle5.Appearance.ForeColor = Color.Gray;
        cardTitle5.Appearance.Options.UseFont = true;
        cardTitle5.Appearance.Options.UseForeColor = true;
        cardTitle5.Appearance.Options.UseTextOptions = true;
        cardTitle5.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        cardTitle5.Dock = DockStyle.Fill;
        cardTitle5.Location = new Point(7, 7);
        cardTitle5.Name = "cardTitle5";
        cardTitle5.Size = new Size(178, 12);
        cardTitle5.TabIndex = 0;
        cardTitle5.Text = "Total Payments";
        // 
        // _totalCreditVal
        // 
        _totalCreditVal.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _totalCreditVal.Appearance.Options.UseFont = true;
        _totalCreditVal.Appearance.Options.UseTextOptions = true;
        _totalCreditVal.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _totalCreditVal.Dock = DockStyle.Fill;
        _totalCreditVal.Location = new Point(7, 25);
        _totalCreditVal.Name = "_totalCreditVal";
        _totalCreditVal.Size = new Size(178, 28);
        _totalCreditVal.TabIndex = 1;
        _totalCreditVal.Text = "0.00";
        // 
        // filterPanel
        // 
        filterPanel.ColumnCount = 5;
        filterPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
        filterPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        filterPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        filterPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
        filterPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        filterPanel.Controls.Add(_lblPeriod, 0, 0);
        filterPanel.Controls.Add(_lblFrom, 1, 0);
        filterPanel.Controls.Add(_lblTo, 2, 0);
        filterPanel.Controls.Add(_lblType, 3, 0);
        filterPanel.Controls.Add(_periodCombo, 0, 1);
        filterPanel.Controls.Add(_dateFrom, 1, 1);
        filterPanel.Controls.Add(_dateTo, 2, 1);
        filterPanel.Controls.Add(_comboType, 3, 1);
        filterPanel.Dock = DockStyle.Fill;
        filterPanel.Location = new Point(16, 140);
        filterPanel.Margin = new Padding(0, 0, 0, 4);
        filterPanel.Name = "filterPanel";
        filterPanel.RowCount = 2;
        filterPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
        filterPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        filterPanel.Size = new Size(1006, 54);
        filterPanel.TabIndex = 3;
        // 
        // searchToolsRow
        // 
        searchToolsRow.ColumnCount = 2;
        searchToolsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280F));
        searchToolsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        searchToolsRow.Controls.Add(_txtSearchRef, 0, 0);
        searchToolsRow.Controls.Add(toolsPanel, 1, 0);
        searchToolsRow.Dock = DockStyle.Fill;
        searchToolsRow.Location = new Point(16, 222);
        searchToolsRow.Margin = new Padding(0, 0, 0, 4);
        searchToolsRow.Name = "searchToolsRow";
        searchToolsRow.RowCount = 1;
        searchToolsRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        searchToolsRow.Size = new Size(1006, 32);
        searchToolsRow.TabIndex = 5;
        // 
        // toolsPanel
        // 
        toolsPanel.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        toolsPanel.Controls.Add(toolsFlowLeft);
        toolsPanel.Controls.Add(toolsFlowRight);
        toolsPanel.Dock = DockStyle.Fill;
        toolsPanel.Location = new Point(280, 0);
        toolsPanel.Margin = new Padding(0);
        toolsPanel.Name = "toolsPanel";
        toolsPanel.Size = new Size(726, 32);
        toolsPanel.TabIndex = 1;
        // 
        // toolsFlowLeft
        // 
        toolsFlowLeft.AutoSize = true;
        toolsFlowLeft.Controls.Add(_btnLoadLedger);
        toolsFlowLeft.Controls.Add(_btnClear);
        toolsFlowLeft.Dock = DockStyle.Left;
        toolsFlowLeft.Location = new Point(0, 0);
        toolsFlowLeft.Margin = new Padding(0);
        toolsFlowLeft.Name = "toolsFlowLeft";
        toolsFlowLeft.Size = new Size(197, 32);
        toolsFlowLeft.TabIndex = 0;
        toolsFlowLeft.WrapContents = false;
        // 
        // toolsFlowRight
        // 
        toolsFlowRight.AutoSize = true;
        toolsFlowRight.Controls.Add(_btnPrint);
        toolsFlowRight.Controls.Add(_btnExportPdf);
        toolsFlowRight.Controls.Add(_btnExportExcel);
        toolsFlowRight.Dock = DockStyle.Right;
        toolsFlowRight.Location = new Point(489, 0);
        toolsFlowRight.Margin = new Padding(0);
        toolsFlowRight.Name = "toolsFlowRight";
        toolsFlowRight.Size = new Size(237, 32);
        toolsFlowRight.TabIndex = 1;
        toolsFlowRight.WrapContents = false;
        // 
        // actionPanel
        // 
        actionPanel.ColumnCount = 2;
        actionPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        actionPanel.ColumnStyles.Add(new ColumnStyle());
        actionPanel.Controls.Add(_lblStatus, 0, 0);
        actionPanel.Controls.Add(_closeButton, 1, 0);
        actionPanel.Dock = DockStyle.Fill;
        actionPanel.Location = new Point(16, 594);
        actionPanel.Margin = new Padding(0, 6, 0, 0);
        actionPanel.Name = "actionPanel";
        actionPanel.RowCount = 1;
        actionPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        actionPanel.Size = new Size(1006, 42);
        actionPanel.TabIndex = 7;
        // 
        // CustomerLedgerDialog
        // 
        ClientSize = new Size(1038, 648);
        Controls.Add(root);
        MinimizeBox = false;
        MinimumSize = new Size(1000, 600);
        Name = "CustomerLedgerDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Customer Ledger";
        Load += CustomerLedgerDialog_Load;
        titleRow.ResumeLayout(false);
        titleRow.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_ledgerGrid).EndInit();
        ((System.ComponentModel.ISupportInitialize)_ledgerGridView).EndInit();
        ((System.ComponentModel.ISupportInitialize)_periodCombo.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_dateFrom.Properties.CalendarTimeProperties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_dateFrom.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_dateTo.Properties.CalendarTimeProperties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_dateTo.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_comboType.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtSearchRef.Properties).EndInit();
        root.ResumeLayout(false);
        root.PerformLayout();
        summaryPanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)cardPanel1).EndInit();
        cardPanel1.ResumeLayout(false);
        cardLayout1.ResumeLayout(false);
        cardLayout1.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)cardPanel2).EndInit();
        cardPanel2.ResumeLayout(false);
        cardLayout2.ResumeLayout(false);
        cardLayout2.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)cardPanel3).EndInit();
        cardPanel3.ResumeLayout(false);
        cardLayout3.ResumeLayout(false);
        cardLayout3.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)cardPanel4).EndInit();
        cardPanel4.ResumeLayout(false);
        cardLayout4.ResumeLayout(false);
        cardLayout4.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)cardPanel5).EndInit();
        cardPanel5.ResumeLayout(false);
        cardLayout5.ResumeLayout(false);
        cardLayout5.PerformLayout();
        filterPanel.ResumeLayout(false);
        filterPanel.PerformLayout();
        searchToolsRow.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)toolsPanel).EndInit();
        toolsPanel.ResumeLayout(false);
        toolsPanel.PerformLayout();
        toolsFlowLeft.ResumeLayout(false);
        toolsFlowRight.ResumeLayout(false);
        actionPanel.ResumeLayout(false);
        actionPanel.PerformLayout();
        ResumeLayout(false);
    }

    private DevExpress.XtraGrid.Columns.GridColumn colDate;
    private DevExpress.XtraGrid.Columns.GridColumn colReference;
    private DevExpress.XtraGrid.Columns.GridColumn colDescription;
    private DevExpress.XtraGrid.Columns.GridColumn colDebit;
    private DevExpress.XtraGrid.Columns.GridColumn colCredit;
    private DevExpress.XtraGrid.Columns.GridColumn colRunningBalance;
}
