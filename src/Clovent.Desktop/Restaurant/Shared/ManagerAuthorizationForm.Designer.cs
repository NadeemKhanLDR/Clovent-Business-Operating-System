namespace Clovent.Desktop.Restaurant.Shared;

partial class ManagerAuthorizationForm
{
    private System.ComponentModel.IContainer components = null;

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        _rootLayout = new TableLayoutPanel();
        _headerPanel = new Panel();
        _lblSubtitle = new DevExpress.XtraEditors.LabelControl();
        _headerLabel = new DevExpress.XtraEditors.LabelControl();
        _cardPanel = new DevExpress.XtraEditors.PanelControl();
        _summaryTable = new TableLayoutPanel();
        _lblInstruction = new DevExpress.XtraEditors.LabelControl();
        _detailLabel = new DevExpress.XtraEditors.LabelControl();
        _financialsGrid = new TableLayoutPanel();
        _lblCustomerTitle = new DevExpress.XtraEditors.LabelControl();
        _lblCustomerVal = new DevExpress.XtraEditors.LabelControl();
        _lblOutstandingTitle = new DevExpress.XtraEditors.LabelControl();
        _lblOutstandingVal = new DevExpress.XtraEditors.LabelControl();
        _lblLimitTitle = new DevExpress.XtraEditors.LabelControl();
        _lblLimitVal = new DevExpress.XtraEditors.LabelControl();
        _lblSaleTitle = new DevExpress.XtraEditors.LabelControl();
        _lblSaleVal = new DevExpress.XtraEditors.LabelControl();
        _lblNewBalanceTitle = new DevExpress.XtraEditors.LabelControl();
        _lblNewBalanceVal = new DevExpress.XtraEditors.LabelControl();
        _lblNotice = new DevExpress.XtraEditors.LabelControl();
        _lblErrorMessage = new DevExpress.XtraEditors.LabelControl();
        _credentialsPanel = new TableLayoutPanel();
        _lblUserName = new DevExpress.XtraEditors.LabelControl();
        _userNameEdit = new DevExpress.XtraEditors.TextEdit();
        _lblPassword = new DevExpress.XtraEditors.LabelControl();
        _passwordEdit = new DevExpress.XtraEditors.TextEdit();
        _buttonPanel = new FlowLayoutPanel();
        _btnAuthorize = new DevExpress.XtraEditors.SimpleButton();
        _btnCancel = new DevExpress.XtraEditors.SimpleButton();
        _rootLayout.SuspendLayout();
        _headerPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_cardPanel).BeginInit();
        _cardPanel.SuspendLayout();
        _summaryTable.SuspendLayout();
        _financialsGrid.SuspendLayout();
        _credentialsPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_userNameEdit.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_passwordEdit.Properties).BeginInit();
        _buttonPanel.SuspendLayout();
        SuspendLayout();
        // 
        // _rootLayout
        // 
        _rootLayout.ColumnCount = 1;
        _rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _rootLayout.Controls.Add(_headerPanel, 0, 0);
        _rootLayout.Controls.Add(_cardPanel, 0, 1);
        _rootLayout.Controls.Add(_lblErrorMessage, 0, 2);
        _rootLayout.Controls.Add(_credentialsPanel, 0, 3);
        _rootLayout.Controls.Add(_buttonPanel, 0, 4);
        _rootLayout.Dock = DockStyle.Fill;
        _rootLayout.Location = new Point(0, 0);
        _rootLayout.Name = "_rootLayout";
        _rootLayout.Padding = new Padding(16, 12, 16, 12);
        _rootLayout.RowCount = 5;
        _rootLayout.RowStyles.Add(new RowStyle());
        _rootLayout.RowStyles.Add(new RowStyle());
        _rootLayout.RowStyles.Add(new RowStyle());
        _rootLayout.RowStyles.Add(new RowStyle());
        _rootLayout.RowStyles.Add(new RowStyle());
        _rootLayout.Size = new Size(540, 450);
        _rootLayout.TabIndex = 0;
        // 
        // _headerPanel
        // 
        _headerPanel.AutoSize = true;
        _headerPanel.Controls.Add(_lblSubtitle);
        _headerPanel.Controls.Add(_headerLabel);
        _headerPanel.Dock = DockStyle.Top;
        _headerPanel.Location = new Point(16, 12);
        _headerPanel.Margin = new Padding(0, 0, 0, 10);
        _headerPanel.Name = "_headerPanel";
        _headerPanel.Size = new Size(508, 33);
        _headerPanel.TabIndex = 0;
        // 
        // _lblSubtitle
        // 
        _lblSubtitle.Appearance.Font = new Font("Segoe UI", 8.5F);
        _lblSubtitle.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        _lblSubtitle.Appearance.Options.UseFont = true;
        _lblSubtitle.Appearance.Options.UseForeColor = true;
        _lblSubtitle.Dock = DockStyle.Top;
        _lblSubtitle.Location = new Point(0, 20);
        _lblSubtitle.Margin = new Padding(0, 2, 0, 0);
        _lblSubtitle.Name = "_lblSubtitle";
        _lblSubtitle.Size = new Size(105, 13);
        _lblSubtitle.TabIndex = 1;
        _lblSubtitle.Text = "Credit Limit Override";
        // 
        // _headerLabel
        // 
        _headerLabel.Appearance.Font = new Font("Segoe UI", 11.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
        _headerLabel.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _headerLabel.Appearance.Options.UseFont = true;
        _headerLabel.Appearance.Options.UseForeColor = true;
        _headerLabel.Dock = DockStyle.Top;
        _headerLabel.Location = new Point(0, 0);
        _headerLabel.Name = "_headerLabel";
        _headerLabel.Size = new Size(163, 20);
        _headerLabel.TabIndex = 0;
        _headerLabel.Text = "Manager Authorization";
        // 
        // _cardPanel
        // 
        _cardPanel.AutoSize = true;
        _cardPanel.Controls.Add(_summaryTable);
        _cardPanel.Dock = DockStyle.Top;
        _cardPanel.Location = new Point(16, 55);
        _cardPanel.Margin = new Padding(0, 0, 0, 10);
        _cardPanel.Name = "_cardPanel";
        _cardPanel.Padding = new Padding(12, 10, 12, 10);
        _cardPanel.Size = new Size(508, 187);
        _cardPanel.TabIndex = 1;
        // 
        // _summaryTable
        // 
        _summaryTable.AutoSize = true;
        _summaryTable.ColumnCount = 1;
        _summaryTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _summaryTable.Controls.Add(_lblInstruction, 0, 0);
        _summaryTable.Controls.Add(_detailLabel, 0, 1);
        _summaryTable.Controls.Add(_financialsGrid, 0, 2);
        _summaryTable.Controls.Add(_lblNotice, 0, 3);
        _summaryTable.Dock = DockStyle.Fill;
        _summaryTable.Location = new Point(14, 12);
        _summaryTable.Margin = new Padding(0);
        _summaryTable.Name = "_summaryTable";
        _summaryTable.RowCount = 4;
        _summaryTable.RowStyles.Add(new RowStyle());
        _summaryTable.RowStyles.Add(new RowStyle());
        _summaryTable.RowStyles.Add(new RowStyle());
        _summaryTable.RowStyles.Add(new RowStyle());
        _summaryTable.Size = new Size(480, 163);
        _summaryTable.TabIndex = 0;
        // 
        // _lblInstruction
        // 
        _lblInstruction.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Italic, GraphicsUnit.Point, 0);
        _lblInstruction.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _lblInstruction.Appearance.Options.UseFont = true;
        _lblInstruction.Appearance.Options.UseForeColor = true;
        _lblInstruction.Appearance.Options.UseTextOptions = true;
        _lblInstruction.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lblInstruction.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        _lblInstruction.Dock = DockStyle.Top;
        _lblInstruction.Location = new Point(0, 0);
        _lblInstruction.Margin = new Padding(0, 0, 0, 6);
        _lblInstruction.Name = "_lblInstruction";
        _lblInstruction.Size = new Size(480, 13);
        _lblInstruction.TabIndex = 0;
        _lblInstruction.Text = "Manager authorization is required to approve this credit sale.";
        // 
        // _detailLabel
        // 
        _detailLabel.Appearance.Font = new Font("Segoe UI", 9F);
        _detailLabel.Appearance.Options.UseFont = true;
        _detailLabel.Appearance.Options.UseTextOptions = true;
        _detailLabel.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _detailLabel.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        _detailLabel.Dock = DockStyle.Top;
        _detailLabel.Location = new Point(0, 19);
        _detailLabel.Margin = new Padding(0, 0, 0, 6);
        _detailLabel.Name = "_detailLabel";
        _detailLabel.Size = new Size(480, 0);
        _detailLabel.TabIndex = 1;
        _detailLabel.Visible = false;
        // 
        // _financialsGrid
        // 
        _financialsGrid.AutoSize = true;
        _financialsGrid.ColumnCount = 2;
        _financialsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
        _financialsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _financialsGrid.Controls.Add(_lblCustomerTitle, 0, 0);
        _financialsGrid.Controls.Add(_lblCustomerVal, 1, 0);
        _financialsGrid.Controls.Add(_lblOutstandingTitle, 0, 1);
        _financialsGrid.Controls.Add(_lblOutstandingVal, 1, 1);
        _financialsGrid.Controls.Add(_lblLimitTitle, 0, 2);
        _financialsGrid.Controls.Add(_lblLimitVal, 1, 2);
        _financialsGrid.Controls.Add(_lblSaleTitle, 0, 3);
        _financialsGrid.Controls.Add(_lblSaleVal, 1, 3);
        _financialsGrid.Controls.Add(_lblNewBalanceTitle, 0, 4);
        _financialsGrid.Controls.Add(_lblNewBalanceVal, 1, 4);
        _financialsGrid.Dock = DockStyle.Top;
        _financialsGrid.Location = new Point(0, 27);
        _financialsGrid.Margin = new Padding(0, 2, 0, 4);
        _financialsGrid.Name = "_financialsGrid";
        _financialsGrid.RowCount = 5;
        _financialsGrid.RowStyles.Add(new RowStyle());
        _financialsGrid.RowStyles.Add(new RowStyle());
        _financialsGrid.RowStyles.Add(new RowStyle());
        _financialsGrid.RowStyles.Add(new RowStyle());
        _financialsGrid.RowStyles.Add(new RowStyle());
        _financialsGrid.Size = new Size(480, 107);
        _financialsGrid.TabIndex = 2;
        // 
        // _lblCustomerTitle
        // 
        _lblCustomerTitle.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        _lblCustomerTitle.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        _lblCustomerTitle.Appearance.Options.UseFont = true;
        _lblCustomerTitle.Appearance.Options.UseForeColor = true;
        _lblCustomerTitle.Dock = DockStyle.Fill;
        _lblCustomerTitle.Location = new Point(2, 3);
        _lblCustomerTitle.Margin = new Padding(2, 3, 2, 3);
        _lblCustomerTitle.Name = "_lblCustomerTitle";
        _lblCustomerTitle.Size = new Size(156, 15);
        _lblCustomerTitle.TabIndex = 0;
        _lblCustomerTitle.Text = "Customer:";
        // 
        // _lblCustomerVal
        // 
        _lblCustomerVal.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, 0);
        _lblCustomerVal.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _lblCustomerVal.Appearance.Options.UseFont = true;
        _lblCustomerVal.Appearance.Options.UseForeColor = true;
        _lblCustomerVal.Dock = DockStyle.Fill;
        _lblCustomerVal.Location = new Point(162, 3);
        _lblCustomerVal.Margin = new Padding(2, 3, 2, 3);
        _lblCustomerVal.Name = "_lblCustomerVal";
        _lblCustomerVal.Size = new Size(316, 15);
        _lblCustomerVal.TabIndex = 1;
        _lblCustomerVal.Text = "-";
        // 
        // _lblOutstandingTitle
        // 
        _lblOutstandingTitle.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        _lblOutstandingTitle.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        _lblOutstandingTitle.Appearance.Options.UseFont = true;
        _lblOutstandingTitle.Appearance.Options.UseForeColor = true;
        _lblOutstandingTitle.Dock = DockStyle.Fill;
        _lblOutstandingTitle.Location = new Point(2, 24);
        _lblOutstandingTitle.Margin = new Padding(2, 3, 2, 3);
        _lblOutstandingTitle.Name = "_lblOutstandingTitle";
        _lblOutstandingTitle.Size = new Size(156, 15);
        _lblOutstandingTitle.TabIndex = 2;
        _lblOutstandingTitle.Text = "Current Outstanding:";
        // 
        // _lblOutstandingVal
        // 
        _lblOutstandingVal.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        _lblOutstandingVal.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _lblOutstandingVal.Appearance.Options.UseFont = true;
        _lblOutstandingVal.Appearance.Options.UseForeColor = true;
        _lblOutstandingVal.Dock = DockStyle.Fill;
        _lblOutstandingVal.Location = new Point(162, 24);
        _lblOutstandingVal.Margin = new Padding(2, 3, 2, 3);
        _lblOutstandingVal.Name = "_lblOutstandingVal";
        _lblOutstandingVal.Size = new Size(316, 15);
        _lblOutstandingVal.TabIndex = 3;
        _lblOutstandingVal.Text = "-";
        // 
        // _lblLimitTitle
        // 
        _lblLimitTitle.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        _lblLimitTitle.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        _lblLimitTitle.Appearance.Options.UseFont = true;
        _lblLimitTitle.Appearance.Options.UseForeColor = true;
        _lblLimitTitle.Dock = DockStyle.Fill;
        _lblLimitTitle.Location = new Point(2, 45);
        _lblLimitTitle.Margin = new Padding(2, 3, 2, 3);
        _lblLimitTitle.Name = "_lblLimitTitle";
        _lblLimitTitle.Size = new Size(156, 15);
        _lblLimitTitle.TabIndex = 4;
        _lblLimitTitle.Text = "Current Credit Limit:";
        // 
        // _lblLimitVal
        // 
        _lblLimitVal.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        _lblLimitVal.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _lblLimitVal.Appearance.Options.UseFont = true;
        _lblLimitVal.Appearance.Options.UseForeColor = true;
        _lblLimitVal.Dock = DockStyle.Fill;
        _lblLimitVal.Location = new Point(162, 45);
        _lblLimitVal.Margin = new Padding(2, 3, 2, 3);
        _lblLimitVal.Name = "_lblLimitVal";
        _lblLimitVal.Size = new Size(316, 15);
        _lblLimitVal.TabIndex = 5;
        _lblLimitVal.Text = "-";
        // 
        // _lblSaleTitle
        // 
        _lblSaleTitle.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        _lblSaleTitle.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        _lblSaleTitle.Appearance.Options.UseFont = true;
        _lblSaleTitle.Appearance.Options.UseForeColor = true;
        _lblSaleTitle.Dock = DockStyle.Fill;
        _lblSaleTitle.Location = new Point(2, 66);
        _lblSaleTitle.Margin = new Padding(2, 3, 2, 3);
        _lblSaleTitle.Name = "_lblSaleTitle";
        _lblSaleTitle.Size = new Size(156, 15);
        _lblSaleTitle.TabIndex = 6;
        _lblSaleTitle.Text = "New Sale Amount:";
        // 
        // _lblSaleVal
        // 
        _lblSaleVal.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        _lblSaleVal.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _lblSaleVal.Appearance.Options.UseFont = true;
        _lblSaleVal.Appearance.Options.UseForeColor = true;
        _lblSaleVal.Dock = DockStyle.Fill;
        _lblSaleVal.Location = new Point(162, 66);
        _lblSaleVal.Margin = new Padding(2, 3, 2, 3);
        _lblSaleVal.Name = "_lblSaleVal";
        _lblSaleVal.Size = new Size(316, 15);
        _lblSaleVal.TabIndex = 7;
        _lblSaleVal.Text = "-";
        // 
        // _lblNewBalanceTitle
        // 
        _lblNewBalanceTitle.Appearance.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
        _lblNewBalanceTitle.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _lblNewBalanceTitle.Appearance.Options.UseFont = true;
        _lblNewBalanceTitle.Appearance.Options.UseForeColor = true;
        _lblNewBalanceTitle.Dock = DockStyle.Fill;
        _lblNewBalanceTitle.Location = new Point(2, 88);
        _lblNewBalanceTitle.Margin = new Padding(2, 4, 2, 4);
        _lblNewBalanceTitle.Name = "_lblNewBalanceTitle";
        _lblNewBalanceTitle.Size = new Size(156, 15);
        _lblNewBalanceTitle.TabIndex = 8;
        _lblNewBalanceTitle.Text = "Balance After Sale:";
        // 
        // _lblNewBalanceVal
        // 
        _lblNewBalanceVal.Appearance.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
        _lblNewBalanceVal.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _lblNewBalanceVal.Appearance.Options.UseFont = true;
        _lblNewBalanceVal.Appearance.Options.UseForeColor = true;
        _lblNewBalanceVal.Dock = DockStyle.Fill;
        _lblNewBalanceVal.Location = new Point(162, 88);
        _lblNewBalanceVal.Margin = new Padding(2, 4, 2, 4);
        _lblNewBalanceVal.Name = "_lblNewBalanceVal";
        _lblNewBalanceVal.Size = new Size(316, 15);
        _lblNewBalanceVal.TabIndex = 9;
        _lblNewBalanceVal.Text = "-";
        // 
        // _lblNotice
        // 
        _lblNotice.Appearance.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
        _lblNotice.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
        _lblNotice.Appearance.Options.UseFont = true;
        _lblNotice.Appearance.Options.UseForeColor = true;
        _lblNotice.Dock = DockStyle.Top;
        _lblNotice.Location = new Point(0, 146);
        _lblNotice.Margin = new Padding(0, 8, 0, 0);
        _lblNotice.Name = "_lblNotice";
        _lblNotice.Size = new Size(135, 17);
        _lblNotice.TabIndex = 3;
        _lblNotice.Text = "Credit limit exceeded.";
        // 
        // _lblErrorMessage
        // 
        _lblErrorMessage.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, 0);
        _lblErrorMessage.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
        _lblErrorMessage.Appearance.Options.UseFont = true;
        _lblErrorMessage.Appearance.Options.UseForeColor = true;
        _lblErrorMessage.Appearance.Options.UseTextOptions = true;
        _lblErrorMessage.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lblErrorMessage.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        _lblErrorMessage.Dock = DockStyle.Top;
        _lblErrorMessage.Location = new Point(16, 252);
        _lblErrorMessage.Margin = new Padding(0, 0, 0, 8);
        _lblErrorMessage.Name = "_lblErrorMessage";
        _lblErrorMessage.Size = new Size(508, 0);
        _lblErrorMessage.TabIndex = 2;
        _lblErrorMessage.Visible = false;
        // 
        // _credentialsPanel
        // 
        _credentialsPanel.AutoSize = true;
        _credentialsPanel.ColumnCount = 2;
        _credentialsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
        _credentialsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _credentialsPanel.Controls.Add(_lblUserName, 0, 0);
        _credentialsPanel.Controls.Add(_userNameEdit, 1, 0);
        _credentialsPanel.Controls.Add(_lblPassword, 0, 1);
        _credentialsPanel.Controls.Add(_passwordEdit, 1, 1);
        _credentialsPanel.Dock = DockStyle.Top;
        _credentialsPanel.Location = new Point(16, 260);
        _credentialsPanel.Margin = new Padding(0, 0, 0, 10);
        _credentialsPanel.Name = "_credentialsPanel";
        _credentialsPanel.RowCount = 2;
        _credentialsPanel.RowStyles.Add(new RowStyle());
        _credentialsPanel.RowStyles.Add(new RowStyle());
        _credentialsPanel.Size = new Size(508, 76);
        _credentialsPanel.TabIndex = 3;
        // 
        // _lblUserName
        // 
        _lblUserName.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        _lblUserName.Appearance.Options.UseFont = true;
        _lblUserName.Appearance.Options.UseTextOptions = true;
        _lblUserName.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblUserName.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        _lblUserName.Dock = DockStyle.Fill;
        _lblUserName.Location = new Point(3, 2);
        _lblUserName.Margin = new Padding(3, 2, 3, 2);
        _lblUserName.Name = "_lblUserName";
        _lblUserName.Size = new Size(144, 34);
        _lblUserName.TabIndex = 0;
        _lblUserName.Text = "Manager Username:";
        // 
        // _userNameEdit
        // 
        _userNameEdit.Dock = DockStyle.Fill;
        _userNameEdit.Location = new Point(153, 2);
        _userNameEdit.Margin = new Padding(3, 2, 3, 2);
        _userNameEdit.Name = "_userNameEdit";
        _userNameEdit.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _userNameEdit.Properties.Appearance.Options.UseFont = true;
        _userNameEdit.Size = new Size(352, 24);
        _userNameEdit.TabIndex = 0;
        // 
        // _lblPassword
        // 
        _lblPassword.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        _lblPassword.Appearance.Options.UseFont = true;
        _lblPassword.Appearance.Options.UseTextOptions = true;
        _lblPassword.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblPassword.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        _lblPassword.Dock = DockStyle.Fill;
        _lblPassword.Location = new Point(3, 40);
        _lblPassword.Margin = new Padding(3, 2, 3, 2);
        _lblPassword.Name = "_lblPassword";
        _lblPassword.Size = new Size(144, 34);
        _lblPassword.TabIndex = 2;
        _lblPassword.Text = "Manager Password:";
        // 
        // _passwordEdit
        // 
        _passwordEdit.Dock = DockStyle.Fill;
        _passwordEdit.Location = new Point(153, 40);
        _passwordEdit.Margin = new Padding(3, 2, 3, 2);
        _passwordEdit.Name = "_passwordEdit";
        _passwordEdit.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _passwordEdit.Properties.Appearance.Options.UseFont = true;
        _passwordEdit.Properties.UseSystemPasswordChar = true;
        _passwordEdit.Size = new Size(352, 24);
        _passwordEdit.TabIndex = 1;
        // 
        // _buttonPanel
        // 
        _buttonPanel.AutoSize = true;
        _buttonPanel.Controls.Add(_btnAuthorize);
        _buttonPanel.Controls.Add(_btnCancel);
        _buttonPanel.Dock = DockStyle.Fill;
        _buttonPanel.FlowDirection = FlowDirection.RightToLeft;
        _buttonPanel.Location = new Point(16, 350);
        _buttonPanel.Margin = new Padding(0, 4, 0, 0);
        _buttonPanel.Name = "_buttonPanel";
        _buttonPanel.Size = new Size(508, 88);
        _buttonPanel.TabIndex = 4;
        // 
        // _btnAuthorize
        // 
        _btnAuthorize.Appearance.BackColor = Color.FromArgb(13, 148, 136);
        _btnAuthorize.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, 0);
        _btnAuthorize.Appearance.ForeColor = Color.White;
        _btnAuthorize.Appearance.Options.UseBackColor = true;
        _btnAuthorize.Appearance.Options.UseFont = true;
        _btnAuthorize.Appearance.Options.UseForeColor = true;
        _btnAuthorize.Location = new Point(398, 3);
        _btnAuthorize.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _btnAuthorize.LookAndFeel.UseDefaultLookAndFeel = false;
        _btnAuthorize.Name = "_btnAuthorize";
        _btnAuthorize.Size = new Size(107, 34);
        _btnAuthorize.TabIndex = 2;
        _btnAuthorize.Text = "Authorize";
        // 
        // _btnCancel
        // 
        _btnCancel.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        _btnCancel.Appearance.Options.UseFont = true;
        _btnCancel.DialogResult = DialogResult.Cancel;
        _btnCancel.Location = new Point(305, 3);
        _btnCancel.Name = "_btnCancel";
        _btnCancel.Size = new Size(87, 34);
        _btnCancel.TabIndex = 3;
        _btnCancel.Text = "Cancel";
        // 
        // ManagerAuthorizationForm
        // 
        AcceptButton = _btnAuthorize;
        CancelButton = _btnCancel;
        ClientSize = new Size(540, 450);
        Controls.Add(_rootLayout);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        MinimumSize = new Size(480, 380);
        Name = "ManagerAuthorizationForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Manager Authorization";
        _rootLayout.ResumeLayout(false);
        _rootLayout.PerformLayout();
        _headerPanel.ResumeLayout(false);
        _headerPanel.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_cardPanel).EndInit();
        _cardPanel.ResumeLayout(false);
        _cardPanel.PerformLayout();
        _summaryTable.ResumeLayout(false);
        _summaryTable.PerformLayout();
        _financialsGrid.ResumeLayout(false);
        _financialsGrid.PerformLayout();
        _credentialsPanel.ResumeLayout(false);
        _credentialsPanel.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_userNameEdit.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_passwordEdit.Properties).EndInit();
        _buttonPanel.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private System.Windows.Forms.TableLayoutPanel _rootLayout;
    private System.Windows.Forms.Panel _headerPanel;
    private DevExpress.XtraEditors.LabelControl _headerLabel;
    private DevExpress.XtraEditors.LabelControl _lblSubtitle;
    private DevExpress.XtraEditors.PanelControl _cardPanel;
    private System.Windows.Forms.TableLayoutPanel _summaryTable;
    private DevExpress.XtraEditors.LabelControl _lblNotice;
    private System.Windows.Forms.TableLayoutPanel _financialsGrid;
    private DevExpress.XtraEditors.LabelControl _lblCustomerTitle;
    private DevExpress.XtraEditors.LabelControl _lblCustomerVal;
    private DevExpress.XtraEditors.LabelControl _lblOutstandingTitle;
    private DevExpress.XtraEditors.LabelControl _lblOutstandingVal;
    private DevExpress.XtraEditors.LabelControl _lblLimitTitle;
    private DevExpress.XtraEditors.LabelControl _lblLimitVal;
    private DevExpress.XtraEditors.LabelControl _lblSaleTitle;
    private DevExpress.XtraEditors.LabelControl _lblSaleVal;
    private DevExpress.XtraEditors.LabelControl _lblNewBalanceTitle;
    private DevExpress.XtraEditors.LabelControl _lblNewBalanceVal;
    private DevExpress.XtraEditors.LabelControl _detailLabel;
    private DevExpress.XtraEditors.LabelControl _lblInstruction;
    private DevExpress.XtraEditors.LabelControl _lblErrorMessage;
    private System.Windows.Forms.TableLayoutPanel _credentialsPanel;
    private DevExpress.XtraEditors.LabelControl _lblUserName;
    private DevExpress.XtraEditors.TextEdit _userNameEdit;
    private DevExpress.XtraEditors.LabelControl _lblPassword;
    private DevExpress.XtraEditors.TextEdit _passwordEdit;
    private System.Windows.Forms.FlowLayoutPanel _buttonPanel;
    private DevExpress.XtraEditors.SimpleButton _btnAuthorize;
    private DevExpress.XtraEditors.SimpleButton _btnCancel;
}
