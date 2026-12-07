using System.Drawing;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base.Appearance;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace Clovent.Desktop.Forms.Restaurant.ActivityLog;

partial class ActivityLogView
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer components = null;

    #region Component Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify the contents of
    /// this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        _rootLayout = new TableLayoutPanel();
        _headerPanel = new PanelControl();
        titleBox = new FlowLayoutPanel();
        _titleLabel = new LabelControl();
        _subTitleLabel = new LabelControl();
        _toolbar = new FlowLayoutPanel();
        _searchEdit = new TextEdit();
        _refreshButton = new SimpleButton();
        _gridHost = new PanelControl();
        _emptyStateLabel = new LabelControl();
        _grid = new GridControl();
        _gridView = new GridView();
        _columnOccurredAtUtc = new GridColumn();
        _columnPerformedBy = new GridColumn();
        _columnMachineName = new GridColumn();
        _columnAction = new GridColumn();
        _columnDetails = new GridColumn();
        _rootLayout.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_headerPanel).BeginInit();
        _headerPanel.SuspendLayout();
        titleBox.SuspendLayout();
        _toolbar.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_searchEdit.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_gridHost).BeginInit();
        _gridHost.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_grid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_gridView).BeginInit();
        SuspendLayout();
        // 
        // _rootLayout
        // 
        _rootLayout.ColumnCount = 1;
        _rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _rootLayout.Controls.Add(_headerPanel, 0, 0);
        _rootLayout.Controls.Add(_toolbar, 0, 1);
        _rootLayout.Controls.Add(_gridHost, 0, 2);
        _rootLayout.Dock = DockStyle.Fill;
        _rootLayout.Location = new Point(0, 0);
        _rootLayout.Margin = new Padding(0);
        _rootLayout.Name = "_rootLayout";
        _rootLayout.RowCount = 3;
        _rootLayout.RowStyles.Add(new RowStyle());
        _rootLayout.RowStyles.Add(new RowStyle());
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _rootLayout.Size = new Size(1141, 732);
        _rootLayout.TabIndex = 0;
        // 
        // _headerPanel
        // 
        _headerPanel.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _headerPanel.Controls.Add(titleBox);
        _headerPanel.Dock = DockStyle.Fill;
        _headerPanel.Location = new Point(0, 0);
        _headerPanel.Margin = new Padding(0);
        _headerPanel.Name = "_headerPanel";
        _headerPanel.Padding = new Padding(24, 12, 24, 4);
        _headerPanel.Size = new Size(1141, 100);
        _headerPanel.TabIndex = 0;
        // 
        // titleBox
        // 
        titleBox.Controls.Add(_titleLabel);
        titleBox.Controls.Add(_subTitleLabel);
        titleBox.Location = new Point(0, 0);
        titleBox.Name = "titleBox";
        titleBox.Size = new Size(200, 100);
        titleBox.TabIndex = 0;
        // 
        // _titleLabel
        // 
        _titleLabel.Appearance.Font = new Font("Segoe UI", 13.5F, FontStyle.Bold);
        _titleLabel.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _titleLabel.Appearance.Options.UseFont = true;
        _titleLabel.Appearance.Options.UseForeColor = true;
        _titleLabel.Location = new Point(0, 0);
        _titleLabel.Margin = new Padding(0, 0, 0, 3);
        _titleLabel.Name = "_titleLabel";
        _titleLabel.Size = new Size(122, 25);
        _titleLabel.TabIndex = 0;
        _titleLabel.Text = "ACTIVITY LOG";
        // 
        // _subTitleLabel
        // 
        _subTitleLabel.Appearance.Font = new Font("Segoe UI", 9F);
        _subTitleLabel.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        _subTitleLabel.Appearance.Options.UseFont = true;
        _subTitleLabel.Appearance.Options.UseForeColor = true;
        _subTitleLabel.Location = new Point(0, 28);
        _subTitleLabel.Margin = new Padding(0);
        _subTitleLabel.Name = "_subTitleLabel";
        _subTitleLabel.Size = new Size(323, 15);
        _subTitleLabel.TabIndex = 1;
        _subTitleLabel.Text = "Review user and system activity across Restaurant operations.";
        // 
        // _toolbar
        // 
        _toolbar.AutoSize = true;
        _toolbar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _toolbar.Controls.Add(_searchEdit);
        _toolbar.Controls.Add(_refreshButton);
        _toolbar.Dock = DockStyle.Fill;
        _toolbar.Location = new Point(0, 100);
        _toolbar.Margin = new Padding(0);
        _toolbar.Name = "_toolbar";
        _toolbar.Padding = new Padding(24, 4, 24, 8);
        _toolbar.Size = new Size(1141, 48);
        _toolbar.TabIndex = 1;
        _toolbar.WrapContents = false;
        // 
        // _searchEdit
        // 
        _searchEdit.Location = new Point(27, 7);
        _searchEdit.MinimumSize = new Size(280, 30);
        _searchEdit.Name = "_searchEdit";
        _searchEdit.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _searchEdit.Properties.Appearance.Options.UseFont = true;
        _searchEdit.Properties.NullValuePrompt = "Search action, user, or details...";
        _searchEdit.Size = new Size(400, 30);
        _searchEdit.TabIndex = 0;
        _searchEdit.EditValueChanged += SearchEdit_EditValueChanged;
        _searchEdit.HandleCreated += SearchEdit_HandleCreated;
        // 
        // _refreshButton
        // 
        _refreshButton.Appearance.Font = new Font("Segoe UI", 9.5F);
        _refreshButton.Appearance.Options.UseFont = true;
        _refreshButton.Location = new Point(438, 4);
        _refreshButton.Margin = new Padding(8, 0, 0, 0);
        _refreshButton.MinimumSize = new Size(100, 30);
        _refreshButton.Name = "_refreshButton";
        _refreshButton.Size = new Size(100, 30);
        _refreshButton.TabIndex = 1;
        _refreshButton.Text = "Refresh";
        _refreshButton.Click += RefreshButton_Click;
        // 
        // _gridHost
        // 
        _gridHost.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _gridHost.Controls.Add(_emptyStateLabel);
        _gridHost.Controls.Add(_grid);
        _gridHost.Dock = DockStyle.Fill;
        _gridHost.Location = new Point(0, 148);
        _gridHost.Margin = new Padding(0);
        _gridHost.Name = "_gridHost";
        _gridHost.Padding = new Padding(24, 0, 24, 16);
        _gridHost.Size = new Size(1141, 584);
        _gridHost.TabIndex = 2;
        // 
        // _emptyStateLabel
        // 
        _emptyStateLabel.Appearance.Font = new Font("Segoe UI", 10F);
        _emptyStateLabel.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        _emptyStateLabel.Appearance.Options.UseFont = true;
        _emptyStateLabel.Appearance.Options.UseForeColor = true;
        _emptyStateLabel.Appearance.Options.UseTextOptions = true;
        _emptyStateLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _emptyStateLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _emptyStateLabel.Dock = DockStyle.Fill;
        _emptyStateLabel.Location = new Point(24, 0);
        _emptyStateLabel.Name = "_emptyStateLabel";
        _emptyStateLabel.Size = new Size(143, 17);
        _emptyStateLabel.TabIndex = 0;
        _emptyStateLabel.Text = "No activity recorded yet.";
        _emptyStateLabel.Visible = false;
        // 
        // _grid
        // 
        _grid.Dock = DockStyle.Fill;
        _grid.Location = new Point(24, 0);
        _grid.MainView = _gridView;
        _grid.Name = "_grid";
        _grid.Size = new Size(1093, 568);
        _grid.TabIndex = 1;
        _grid.ViewCollection.AddRange(new DevExpress.XtraGrid.Views.Base.BaseView[] { _gridView });
        // 
        // _gridView
        // 
        _gridView.Appearance.Row.Font = new Font("Segoe UI", 9.5F);
        _gridView.Appearance.Row.Options.UseFont = true;
        _gridView.ColumnPanelRowHeight = 32;
        _gridView.Columns.AddRange(new GridColumn[] { _columnOccurredAtUtc, _columnPerformedBy, _columnMachineName, _columnAction, _columnDetails });
        _gridView.GridControl = _grid;
        _gridView.Name = "_gridView";
        _gridView.OptionsBehavior.Editable = false;
        _gridView.OptionsView.ShowGroupPanel = false;
        _gridView.RowHeight = 32;
        _gridView.CustomColumnDisplayText += GridView_CustomColumnDisplayText;
        // 
        // _columnOccurredAtUtc
        // 
        _columnOccurredAtUtc.AppearanceHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _columnOccurredAtUtc.AppearanceHeader.Options.UseFont = true;
        _columnOccurredAtUtc.Caption = "Date/Time";
        _columnOccurredAtUtc.FieldName = "OccurredAtUtc";
        _columnOccurredAtUtc.Name = "_columnOccurredAtUtc";
        _columnOccurredAtUtc.Visible = true;
        _columnOccurredAtUtc.VisibleIndex = 0;
        _columnOccurredAtUtc.Width = 160;
        // 
        // _columnPerformedBy
        // 
        _columnPerformedBy.AppearanceHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _columnPerformedBy.AppearanceHeader.Options.UseFont = true;
        _columnPerformedBy.Caption = "User";
        _columnPerformedBy.FieldName = "PerformedBy";
        _columnPerformedBy.Name = "_columnPerformedBy";
        _columnPerformedBy.Visible = true;
        _columnPerformedBy.VisibleIndex = 1;
        _columnPerformedBy.Width = 140;
        // 
        // _columnMachineName
        // 
        _columnMachineName.AppearanceHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _columnMachineName.AppearanceHeader.Options.UseFont = true;
        _columnMachineName.Caption = "Workstation";
        _columnMachineName.FieldName = "MachineName";
        _columnMachineName.Name = "_columnMachineName";
        _columnMachineName.Visible = true;
        _columnMachineName.VisibleIndex = 2;
        _columnMachineName.Width = 140;
        // 
        // _columnAction
        // 
        _columnAction.AppearanceHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _columnAction.AppearanceHeader.Options.UseFont = true;
        _columnAction.Caption = "Action";
        _columnAction.FieldName = "Action";
        _columnAction.Name = "_columnAction";
        _columnAction.Visible = true;
        _columnAction.VisibleIndex = 3;
        _columnAction.Width = 140;
        // 
        // _columnDetails
        // 
        _columnDetails.AppearanceHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _columnDetails.AppearanceHeader.Options.UseFont = true;
        _columnDetails.Caption = "Details";
        _columnDetails.FieldName = "Details";
        _columnDetails.Name = "_columnDetails";
        _columnDetails.Visible = true;
        _columnDetails.VisibleIndex = 4;
        _columnDetails.Width = 300;
        // 
        // ActivityLogView
        // 
        Controls.Add(_rootLayout);
        Name = "ActivityLogView";
        Size = new Size(1141, 732);
        Load += ActivityLogView_Load;
        _rootLayout.ResumeLayout(false);
        _rootLayout.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_headerPanel).EndInit();
        _headerPanel.ResumeLayout(false);
        titleBox.ResumeLayout(false);
        titleBox.PerformLayout();
        _toolbar.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_searchEdit.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_gridHost).EndInit();
        _gridHost.ResumeLayout(false);
        _gridHost.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_grid).EndInit();
        ((System.ComponentModel.ISupportInitialize)_gridView).EndInit();
        ResumeLayout(false);
    }

    #endregion

    private TableLayoutPanel _rootLayout;
    private PanelControl _headerPanel;
    private LabelControl _titleLabel;
    private LabelControl _subTitleLabel;
    private FlowLayoutPanel _toolbar;
    private TextEdit _searchEdit;
    private SimpleButton _refreshButton;
    private PanelControl _gridHost;
    private GridControl _grid;
    private GridView _gridView;
    private LabelControl _emptyStateLabel;
    private GridColumn _columnOccurredAtUtc;
    private GridColumn _columnPerformedBy;
    private GridColumn _columnMachineName;
    private GridColumn _columnAction;
    private GridColumn _columnDetails;
    private FlowLayoutPanel titleBox;
}
