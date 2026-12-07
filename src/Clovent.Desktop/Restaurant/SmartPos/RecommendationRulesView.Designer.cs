using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace Clovent.Desktop.Restaurant.SmartPos;

partial class RecommendationRulesView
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
    private LabelControl headerLabel;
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
        headerLabel = new LabelControl();
        actionsPanel = new FlowLayoutPanel();
        bottomPanel = new TableLayoutPanel();
        ((System.ComponentModel.ISupportInitialize)_gridControl).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_gridView).BeginInit();
        root.SuspendLayout();
        topPanel.SuspendLayout();
        actionsPanel.SuspendLayout();
        bottomPanel.SuspendLayout();
        SuspendLayout();
        // 
        // _gridControl
        // 
        _gridControl.Dock = DockStyle.Fill;
        _gridControl.Location = new Point(3, 109);
        _gridControl.MainView = _gridView;
        _gridControl.Name = "_gridControl";
        _gridControl.Size = new Size(1135, 580);
        _gridControl.TabIndex = 1;
        _gridControl.ViewCollection.AddRange(new DevExpress.XtraGrid.Views.Base.BaseView[] { _gridView });
        // 
        // _gridView
        // 
        _gridView.Appearance.Row.Font = new Font("Segoe UI", 9.5F);
        _gridView.Appearance.Row.Options.UseFont = true;
        _gridView.GridControl = _gridControl;
        _gridView.Name = "_gridView";
        _gridView.OptionsBehavior.Editable = false;
        _gridView.OptionsView.ShowGroupPanel = false;
        _gridView.RowHeight = 30;
        _gridView.RowCellClick += GridView_RowCellClick;
        _gridView.FocusedRowChanged += GridView_FocusedRowChanged;
        // 
        // _newButton
        // 
        _newButton.Appearance.Font = new Font("Segoe UI", 9F);
        _newButton.Appearance.Options.UseFont = true;
        _newButton.Location = new Point(336, 5);
        _newButton.MinimumSize = new Size(110, 32);
        _newButton.Name = "_newButton";
        _newButton.Size = new Size(110, 32);
        _newButton.TabIndex = 4;
        _newButton.Text = "+ New Rule";
        _newButton.Click += NewButton_Click;
        // 
        // _btnEdit
        // 
        _btnEdit.Appearance.Font = new Font("Segoe UI", 9F);
        _btnEdit.Appearance.Options.UseFont = true;
        _btnEdit.Location = new Point(538, 5);
        _btnEdit.MinimumSize = new Size(80, 32);
        _btnEdit.Name = "_btnEdit";
        _btnEdit.Size = new Size(80, 32);
        _btnEdit.TabIndex = 2;
        _btnEdit.Text = "Edit";
        _btnEdit.Click += BtnEdit_Click;
        // 
        // _btnToggleStatus
        // 
        _btnToggleStatus.Appearance.Font = new Font("Segoe UI", 9F);
        _btnToggleStatus.Appearance.Options.UseFont = true;
        _btnToggleStatus.Location = new Point(624, 5);
        _btnToggleStatus.MinimumSize = new Size(100, 32);
        _btnToggleStatus.Name = "_btnToggleStatus";
        _btnToggleStatus.Size = new Size(100, 32);
        _btnToggleStatus.TabIndex = 1;
        _btnToggleStatus.Text = "Deactivate";
        _btnToggleStatus.Click += BtnToggleStatus_Click;
        // 
        // _btnOrderHealth
        // 
        _btnOrderHealth.Appearance.Font = new Font("Segoe UI", 9F);
        _btnOrderHealth.Appearance.Options.UseFont = true;
        _btnOrderHealth.Location = new Point(730, 5);
        _btnOrderHealth.MinimumSize = new Size(110, 32);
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
        _refreshButton.Location = new Point(452, 5);
        _refreshButton.MinimumSize = new Size(80, 32);
        _refreshButton.Name = "_refreshButton";
        _refreshButton.Size = new Size(80, 32);
        _refreshButton.TabIndex = 3;
        _refreshButton.Text = "Refresh";
        _refreshButton.Click += RefreshButton_Click;
        // 
        // _lblSummary
        // 
        _lblSummary.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _lblSummary.Appearance.Options.UseFont = true;
        _lblSummary.Appearance.Options.UseTextOptions = true;
        _lblSummary.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblSummary.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblSummary.Dock = DockStyle.Fill;
        _lblSummary.Location = new Point(15, 9);
        _lblSummary.Name = "_lblSummary";
        _lblSummary.Size = new Size(1105, 16);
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
        root.Location = new Point(0, 0);
        root.Name = "root";
        root.RowCount = 3;
        root.RowStyles.Add(new RowStyle());
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        root.Size = new Size(1141, 732);
        root.TabIndex = 0;
        // 
        // topPanel
        // 
        topPanel.ColumnCount = 2;
        topPanel.ColumnStyles.Add(new ColumnStyle());
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        topPanel.Controls.Add(headerLabel, 0, 0);
        topPanel.Controls.Add(actionsPanel, 1, 0);
        topPanel.Dock = DockStyle.Fill;
        topPanel.Location = new Point(3, 3);
        topPanel.Name = "topPanel";
        topPanel.Padding = new Padding(12, 6, 12, 6);
        topPanel.RowCount = 1;
        topPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        topPanel.Size = new Size(1135, 100);
        topPanel.TabIndex = 0;
        // 
        // headerLabel
        // 
        headerLabel.Appearance.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        headerLabel.Appearance.Options.UseFont = true;
        headerLabel.Appearance.Options.UseTextOptions = true;
        headerLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        headerLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        headerLabel.AutoSizeMode = LabelAutoSizeMode.Horizontal;
        headerLabel.Location = new Point(15, 9);
        headerLabel.Name = "headerLabel";
        headerLabel.Padding = new Padding(0, 4, 12, 4);
        headerLabel.Size = new Size(256, 33);
        headerLabel.TabIndex = 0;
        headerLabel.Text = "RECOMMENDATION RULES";
        // 
        // actionsPanel
        // 
        actionsPanel.Controls.Add(_btnOrderHealth);
        actionsPanel.Controls.Add(_btnToggleStatus);
        actionsPanel.Controls.Add(_btnEdit);
        actionsPanel.Controls.Add(_refreshButton);
        actionsPanel.Controls.Add(_newButton);
        actionsPanel.Dock = DockStyle.Fill;
        actionsPanel.FlowDirection = FlowDirection.RightToLeft;
        actionsPanel.Location = new Point(277, 9);
        actionsPanel.Name = "actionsPanel";
        actionsPanel.Padding = new Padding(0, 2, 0, 0);
        actionsPanel.Size = new Size(843, 82);
        actionsPanel.TabIndex = 1;
        // 
        // bottomPanel
        // 
        bottomPanel.ColumnCount = 1;
        bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        bottomPanel.Controls.Add(_lblSummary, 0, 0);
        bottomPanel.Dock = DockStyle.Fill;
        bottomPanel.Location = new Point(3, 695);
        bottomPanel.Name = "bottomPanel";
        bottomPanel.Padding = new Padding(12, 6, 12, 6);
        bottomPanel.RowCount = 1;
        bottomPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        bottomPanel.Size = new Size(1135, 34);
        bottomPanel.TabIndex = 2;
        // 
        // RecommendationRulesView
        // 
        Controls.Add(root);
        Name = "RecommendationRulesView";
        Size = new Size(1141, 732);
        Load += RecommendationRulesView_Load;
        ((System.ComponentModel.ISupportInitialize)_gridControl).EndInit();
        ((System.ComponentModel.ISupportInitialize)_gridView).EndInit();
        root.ResumeLayout(false);
        topPanel.ResumeLayout(false);
        topPanel.PerformLayout();
        actionsPanel.ResumeLayout(false);
        bottomPanel.ResumeLayout(false);
        bottomPanel.PerformLayout();
        ResumeLayout(false);
    }

    private void AddColumn(string fieldName, string caption, int width, DevExpress.Utils.HorzAlignment alignment = DevExpress.Utils.HorzAlignment.Near)
    {
        var column = _gridView.Columns.AddVisible(fieldName, caption);
        column.Width = width;
        column.AppearanceHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        column.AppearanceHeader.Options.UseFont = true;
        column.AppearanceCell.TextOptions.HAlignment = alignment;
        column.AppearanceCell.Options.UseTextOptions = true;
    }
}
