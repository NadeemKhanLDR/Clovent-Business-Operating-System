using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace Clovent.Desktop.Restaurant.SmartPos;

partial class QuickOrderTemplatesView
{
    private System.ComponentModel.IContainer components = null;

    private GridControl _gridControl;
    private GridView _gridView;
    private SimpleButton _newButton;
    private SimpleButton _btnEdit;
    private SimpleButton _btnToggleStatus;
    private SimpleButton _btnOrderHealth;
    private SimpleButton _refreshButton;
    private LabelControl _lblSummary;

    private TableLayoutPanel root;
    private TableLayoutPanel topPanel;
    private FlowLayoutPanel titleBox;
    private LabelControl headerLabel;
    private LabelControl subHeaderLabel;
    private FlowLayoutPanel actionsPanel;
    private TableLayoutPanel bottomPanel;

    private void InitializeComponent()
    {
        _gridControl = new GridControl();
        _gridView = new GridView();
        _newButton = new SimpleButton();
        _btnEdit = new SimpleButton();
        _btnToggleStatus = new SimpleButton();
        _btnOrderHealth = new SimpleButton();
        _refreshButton = new SimpleButton();
        _lblSummary = new LabelControl();
        root = new TableLayoutPanel();
        topPanel = new TableLayoutPanel();
        titleBox = new FlowLayoutPanel();
        headerLabel = new LabelControl();
        subHeaderLabel = new LabelControl();
        actionsPanel = new FlowLayoutPanel();
        bottomPanel = new TableLayoutPanel();
        ((System.ComponentModel.ISupportInitialize)_gridControl).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_gridView).BeginInit();
        root.SuspendLayout();
        topPanel.SuspendLayout();
        titleBox.SuspendLayout();
        actionsPanel.SuspendLayout();
        bottomPanel.SuspendLayout();
        SuspendLayout();
        // 
        // _gridControl
        // 
        _gridControl.Dock = DockStyle.Fill;
        _gridControl.Location = new Point(3, 75);
        _gridControl.MainView = _gridView;
        _gridControl.Name = "_gridControl";
        _gridControl.Size = new Size(1087, 578);
        _gridControl.TabIndex = 1;
        _gridControl.ViewCollection.AddRange(new DevExpress.XtraGrid.Views.Base.BaseView[] { _gridView });
        // 
        // _gridView
        // 
        _gridView.Appearance.EvenRow.BackColor = Color.FromArgb(248, 250, 252);
        _gridView.Appearance.FocusedRow.BackColor = Color.FromArgb(224, 242, 254);
        _gridView.Appearance.FocusedRow.ForeColor = Color.FromArgb(15, 23, 42);
        _gridView.Appearance.HeaderPanel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _gridView.Appearance.HeaderPanel.ForeColor = Color.FromArgb(51, 65, 85);
        _gridView.Appearance.Row.Font = new Font("Segoe UI", 9F);
        _gridView.ColumnPanelRowHeight = 36;
        _gridView.GridControl = _gridControl;
        _gridView.Name = "_gridView";
        _gridView.OptionsBehavior.Editable = false;
        _gridView.OptionsBehavior.ReadOnly = true;
        _gridView.OptionsView.EnableAppearanceEvenRow = true;
        _gridView.OptionsView.ShowGroupPanel = false;
        _gridView.OptionsView.ShowIndicator = false;
        _gridView.RowHeight = 32;
        _gridView.FocusedRowChanged += GridView_FocusedRowChanged;
        _gridView.DoubleClick += GridView_DoubleClick;
        // 
        // _newButton
        // 
        _newButton.Appearance.BackColor = Color.FromArgb(13, 148, 136);
        _newButton.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _newButton.Appearance.ForeColor = Color.White;
        _newButton.Appearance.Options.UseBackColor = true;
        _newButton.Appearance.Options.UseFont = true;
        _newButton.Appearance.Options.UseForeColor = true;
        _newButton.Cursor = Cursors.Hand;
        _newButton.Location = new Point(15, 4);
        _newButton.Margin = new Padding(0);
        _newButton.Name = "_newButton";
        _newButton.Size = new Size(130, 32);
        _newButton.TabIndex = 4;
        _newButton.Text = "+ New Template";
        _newButton.Click += NewButton_Click;
        // 
        // _btnEdit
        // 
        _btnEdit.Appearance.Font = new Font("Segoe UI", 9F);
        _btnEdit.Appearance.Options.UseFont = true;
        _btnEdit.Cursor = Cursors.Hand;
        _btnEdit.Enabled = false;
        _btnEdit.Location = new Point(151, 4);
        _btnEdit.Margin = new Padding(6, 0, 0, 0);
        _btnEdit.Name = "_btnEdit";
        _btnEdit.Size = new Size(80, 32);
        _btnEdit.TabIndex = 3;
        _btnEdit.Text = "Edit";
        _btnEdit.Click += BtnEdit_Click;
        // 
        // _btnToggleStatus
        // 
        _btnToggleStatus.Appearance.Font = new Font("Segoe UI", 9F);
        _btnToggleStatus.Appearance.Options.UseFont = true;
        _btnToggleStatus.Cursor = Cursors.Hand;
        _btnToggleStatus.Enabled = false;
        _btnToggleStatus.Location = new Point(237, 4);
        _btnToggleStatus.Margin = new Padding(6, 0, 0, 0);
        _btnToggleStatus.Name = "_btnToggleStatus";
        _btnToggleStatus.Size = new Size(95, 32);
        _btnToggleStatus.TabIndex = 2;
        _btnToggleStatus.Text = "Deactivate";
        _btnToggleStatus.Click += BtnToggleStatus_Click;
        // 
        // _btnOrderHealth
        // 
        _btnOrderHealth.Appearance.Font = new Font("Segoe UI", 9F);
        _btnOrderHealth.Appearance.Options.UseFont = true;
        _btnOrderHealth.Cursor = Cursors.Hand;
        _btnOrderHealth.Location = new Point(434, 4);
        _btnOrderHealth.Margin = new Padding(6, 0, 0, 0);
        _btnOrderHealth.Name = "_btnOrderHealth";
        _btnOrderHealth.Size = new Size(110, 32);
        _btnOrderHealth.TabIndex = 0;
        _btnOrderHealth.Text = "Order Health...";
        _btnOrderHealth.Click += BtnOrderHealth_Click;
        // 
        // _refreshButton
        // 
        _refreshButton.Appearance.Font = new Font("Segoe UI", 9F);
        _refreshButton.Appearance.Options.UseFont = true;
        _refreshButton.Cursor = Cursors.Hand;
        _refreshButton.Location = new Point(348, 4);
        _refreshButton.Margin = new Padding(16, 0, 0, 0);
        _refreshButton.Name = "_refreshButton";
        _refreshButton.Size = new Size(80, 32);
        _refreshButton.TabIndex = 1;
        _refreshButton.Text = "Refresh";
        _refreshButton.Click += RefreshButton_Click;
        // 
        // _lblSummary
        // 
        _lblSummary.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _lblSummary.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _lblSummary.Appearance.Options.UseFont = true;
        _lblSummary.Appearance.Options.UseForeColor = true;
        _lblSummary.Appearance.Options.UseTextOptions = true;
        _lblSummary.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblSummary.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblSummary.Dock = DockStyle.Fill;
        _lblSummary.Location = new Point(9, 11);
        _lblSummary.Name = "_lblSummary";
        _lblSummary.Size = new Size(1069, 16);
        _lblSummary.TabIndex = 0;
        // 
        // root
        // 
        root.ColumnCount = 1;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        root.Controls.Add(topPanel, 0, 0);
        root.Controls.Add(_gridControl, 0, 1);
        root.Controls.Add(bottomPanel, 0, 2);
        root.Dock = DockStyle.Fill;
        root.Location = new Point(24, 18);
        root.Name = "root";
        root.RowCount = 3;
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        root.Size = new Size(1093, 696);
        root.TabIndex = 0;
        // 
        // topPanel
        // 
        topPanel.ColumnCount = 2;
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        topPanel.Controls.Add(titleBox, 0, 0);
        topPanel.Controls.Add(actionsPanel, 1, 0);
        topPanel.Dock = DockStyle.Fill;
        topPanel.Location = new Point(3, 3);
        topPanel.Name = "topPanel";
        topPanel.Padding = new Padding(0, 0, 0, 10);
        topPanel.RowCount = 1;
        topPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        topPanel.Size = new Size(1087, 66);
        topPanel.TabIndex = 0;
        // 
        // titleBox
        // 
        titleBox.Controls.Add(headerLabel);
        titleBox.Controls.Add(subHeaderLabel);
        titleBox.Dock = DockStyle.Fill;
        titleBox.FlowDirection = FlowDirection.TopDown;
        titleBox.Location = new Point(0, 0);
        titleBox.Margin = new Padding(0);
        titleBox.Name = "titleBox";
        titleBox.Size = new Size(543, 56);
        titleBox.TabIndex = 0;
        titleBox.WrapContents = false;
        // 
        // headerLabel
        // 
        headerLabel.Appearance.Font = new Font("Segoe UI", 13.5F, FontStyle.Bold);
        headerLabel.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        headerLabel.Appearance.Options.UseFont = true;
        headerLabel.Appearance.Options.UseForeColor = true;
        headerLabel.Location = new Point(0, 0);
        headerLabel.Margin = new Padding(0, 0, 0, 3);
        headerLabel.Name = "headerLabel";
        headerLabel.Size = new Size(229, 25);
        headerLabel.TabIndex = 0;
        headerLabel.Text = "QUICK ORDER TEMPLATES";
        // 
        // subHeaderLabel
        // 
        subHeaderLabel.Appearance.Font = new Font("Segoe UI", 9F);
        subHeaderLabel.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        subHeaderLabel.Appearance.Options.UseFont = true;
        subHeaderLabel.Appearance.Options.UseForeColor = true;
        subHeaderLabel.Location = new Point(3, 31);
        subHeaderLabel.Name = "subHeaderLabel";
        subHeaderLabel.Size = new Size(424, 15);
        subHeaderLabel.TabIndex = 1;
        subHeaderLabel.Text = "Create reusable deals and meal combinations for faster Restaurant POS ordering.";
        // 
        // actionsPanel
        // 
        actionsPanel.Controls.Add(_btnOrderHealth);
        actionsPanel.Controls.Add(_refreshButton);
        actionsPanel.Controls.Add(_btnToggleStatus);
        actionsPanel.Controls.Add(_btnEdit);
        actionsPanel.Controls.Add(_newButton);
        actionsPanel.Dock = DockStyle.Fill;
        actionsPanel.FlowDirection = FlowDirection.RightToLeft;
        actionsPanel.Location = new Point(543, 0);
        actionsPanel.Margin = new Padding(0);
        actionsPanel.Name = "actionsPanel";
        actionsPanel.Padding = new Padding(0, 4, 0, 0);
        actionsPanel.Size = new Size(544, 56);
        actionsPanel.TabIndex = 1;
        actionsPanel.WrapContents = false;
        // 
        // bottomPanel
        // 
        bottomPanel.ColumnCount = 1;
        bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        bottomPanel.Controls.Add(_lblSummary, 0, 0);
        bottomPanel.Dock = DockStyle.Fill;
        bottomPanel.Location = new Point(3, 659);
        bottomPanel.Name = "bottomPanel";
        bottomPanel.Padding = new Padding(6, 8, 6, 4);
        bottomPanel.RowCount = 1;
        bottomPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        bottomPanel.Size = new Size(1087, 34);
        bottomPanel.TabIndex = 2;
        // 
        // QuickOrderTemplatesView
        // 
        Controls.Add(root);
        Name = "QuickOrderTemplatesView";
        Padding = new Padding(24, 18, 24, 18);
        Size = new Size(1141, 732);
        Load += QuickOrderTemplatesView_Load;
        ((System.ComponentModel.ISupportInitialize)_gridControl).EndInit();
        ((System.ComponentModel.ISupportInitialize)_gridView).EndInit();
        root.ResumeLayout(false);
        topPanel.ResumeLayout(false);
        titleBox.ResumeLayout(false);
        titleBox.PerformLayout();
        actionsPanel.ResumeLayout(false);
        bottomPanel.ResumeLayout(false);
        bottomPanel.PerformLayout();
        ResumeLayout(false);
    }

    private void AddColumn(string fieldName, string caption, int width, int minWidth, DevExpress.Utils.HorzAlignment alignment)
    {
        var column = _gridView.Columns.AddVisible(fieldName, caption);
        column.Width = width;
        column.MinWidth = minWidth;
        column.AppearanceHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        column.AppearanceHeader.Options.UseFont = true;
        column.AppearanceHeader.TextOptions.HAlignment = alignment;
        column.AppearanceCell.TextOptions.HAlignment = alignment;
        column.AppearanceCell.Options.UseTextOptions = true;
    }
}
