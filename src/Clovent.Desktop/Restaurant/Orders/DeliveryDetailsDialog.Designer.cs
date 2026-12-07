using System;
using System.Drawing;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using DevExpress.XtraEditors;

namespace Clovent.Desktop.Restaurant.Orders;

partial class DeliveryDetailsDialog
{
    private System.ComponentModel.IContainer components = null;

    private TableLayoutPanel root;
    private TableLayoutPanel topPanel;
    private TableLayoutPanel formPanel;
    private FlowLayoutPanel bottomPanel;

    private LabelControl headerLabel;
    private LabelControl subheaderLabel;

    private LabelControl _lblCustomer;
    private TableLayoutPanel _customerPickerPanel;
    private SearchLookUpEdit _customerLookup;
    private SimpleButton _btnNewCustomer;

    private LabelControl _lblName;
    private TextEdit _txtName;

    private LabelControl _lblPhone;
    private TextEdit _txtPhone;

    private LabelControl _lblAddress;
    private MemoEdit _txtAddress;

    private LabelControl _lblSource;
    private ComboBoxEdit _comboSource;

    private LabelControl _lblFee;
    private SpinEdit _spinDeliveryFee;

    private LabelControl _lblRider;
    private TextEdit _txtRider;

    private LabelControl _lblRiderPhone;
    private TextEdit _txtRiderPhone;

    private LabelControl _lblNotes;
    private MemoEdit _txtNotes;
    private LabelControl _lblPacking;
    private ComboBoxEdit _comboPacking;

    private SimpleButton _btnConfirm;
    private SimpleButton _btnCancel;

    private void InitializeComponent()
    {
        root = new TableLayoutPanel();
        topPanel = new TableLayoutPanel();
        headerLabel = new LabelControl();
        subheaderLabel = new LabelControl();
        formPanel = new TableLayoutPanel();
        _lblCustomer = new LabelControl();
        _customerPickerPanel = new TableLayoutPanel();
        _customerLookup = new SearchLookUpEdit();
        _btnNewCustomer = new SimpleButton();
        _lblName = new LabelControl();
        _txtName = new TextEdit();
        _lblPhone = new LabelControl();
        _txtPhone = new TextEdit();
        _lblAddress = new LabelControl();
        _txtAddress = new MemoEdit();
        _lblSource = new LabelControl();
        _comboSource = new ComboBoxEdit();
        _lblFee = new LabelControl();
        _spinDeliveryFee = new SpinEdit();
        _lblRider = new LabelControl();
        _txtRider = new TextEdit();
        _lblRiderPhone = new LabelControl();
        _txtRiderPhone = new TextEdit();
        _lblNotes = new LabelControl();
        _txtNotes = new MemoEdit();
        _lblPacking = new LabelControl();
        _comboPacking = new ComboBoxEdit();
        bottomPanel = new FlowLayoutPanel();
        _btnConfirm = new SimpleButton();
        _btnCancel = new SimpleButton();
        root.SuspendLayout();
        topPanel.SuspendLayout();
        formPanel.SuspendLayout();
        _customerPickerPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_customerLookup.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtName.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtPhone.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtAddress.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_comboSource.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_spinDeliveryFee.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtRider.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtRiderPhone.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtNotes.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_comboPacking.Properties).BeginInit();
        bottomPanel.SuspendLayout();
        SuspendLayout();
        // 
        // root
        // 
        root.ColumnCount = 1;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.Controls.Add(topPanel, 0, 0);
        root.Controls.Add(formPanel, 0, 1);
        root.Controls.Add(bottomPanel, 0, 2);
        root.Dock = DockStyle.Fill;
        root.Location = new Point(0, 0);
        root.Name = "root";
        root.Padding = new Padding(18, 10, 18, 10);
        root.RowCount = 3;
        root.RowStyles.Add(new RowStyle());
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle());
        root.Size = new Size(642, 535);
        root.TabIndex = 0;
        // 
        // topPanel
        // 
        topPanel.AutoSize = true;
        topPanel.ColumnCount = 1;
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        topPanel.Controls.Add(headerLabel, 0, 0);
        topPanel.Controls.Add(subheaderLabel, 0, 1);
        topPanel.Dock = DockStyle.Top;
        topPanel.Location = new Point(18, 10);
        topPanel.Margin = new Padding(0, 0, 0, 6);
        topPanel.Name = "topPanel";
        topPanel.RowCount = 2;
        topPanel.RowStyles.Add(new RowStyle());
        topPanel.RowStyles.Add(new RowStyle());
        topPanel.Size = new Size(606, 52);
        topPanel.TabIndex = 0;
        // 
        // headerLabel
        // 
        headerLabel.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        headerLabel.Appearance.Options.UseFont = true;
        headerLabel.Location = new Point(3, 3);
        headerLabel.Name = "headerLabel";
        headerLabel.Size = new Size(168, 21);
        headerLabel.TabIndex = 0;
        headerLabel.Text = "Delivery Order Details";
        // 
        // subheaderLabel
        // 
        subheaderLabel.Appearance.Font = new Font("Segoe UI", 8.75F);
        subheaderLabel.Appearance.ForeColor = Color.Gray;
        subheaderLabel.Appearance.Options.UseFont = true;
        subheaderLabel.Appearance.Options.UseForeColor = true;
        subheaderLabel.Location = new Point(3, 30);
        subheaderLabel.Name = "subheaderLabel";
        subheaderLabel.Padding = new Padding(0, 2, 0, 2);
        subheaderLabel.Size = new Size(404, 19);
        subheaderLabel.TabIndex = 1;
        subheaderLabel.Text = "Customer destination address, contact number, delivery fee and rider details.";
        // 
        // formPanel
        // 
        formPanel.AutoScroll = true;
        formPanel.ColumnCount = 2;
        formPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
        formPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        formPanel.Controls.Add(_lblCustomer, 0, 0);
        formPanel.Controls.Add(_customerPickerPanel, 1, 0);
        formPanel.Controls.Add(_lblName, 0, 1);
        formPanel.Controls.Add(_txtName, 1, 1);
        formPanel.Controls.Add(_lblPhone, 0, 2);
        formPanel.Controls.Add(_txtPhone, 1, 2);
        formPanel.Controls.Add(_lblAddress, 0, 3);
        formPanel.Controls.Add(_txtAddress, 1, 3);
        formPanel.Controls.Add(_lblSource, 0, 4);
        formPanel.Controls.Add(_comboSource, 1, 4);
        formPanel.Controls.Add(_lblFee, 0, 5);
        formPanel.Controls.Add(_spinDeliveryFee, 1, 5);
        formPanel.Controls.Add(_lblRider, 0, 6);
        formPanel.Controls.Add(_txtRider, 1, 6);
        formPanel.Controls.Add(_lblRiderPhone, 0, 7);
        formPanel.Controls.Add(_txtRiderPhone, 1, 7);
        formPanel.Controls.Add(_lblNotes, 0, 8);
        formPanel.Controls.Add(_txtNotes, 1, 8);
        formPanel.Controls.Add(_lblPacking, 0, 9);
        formPanel.Controls.Add(_comboPacking, 1, 9);
        formPanel.Dock = DockStyle.Fill;
        formPanel.Location = new Point(21, 71);
        formPanel.Name = "formPanel";
        formPanel.RowCount = 10;
        formPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        formPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        formPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        formPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
        formPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        formPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        formPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        formPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        formPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
        formPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        formPanel.Size = new Size(600, 410);
        formPanel.TabIndex = 1;
        // 
        // _lblCustomer
        // 
        _lblCustomer.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _lblCustomer.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _lblCustomer.Appearance.Options.UseFont = true;
        _lblCustomer.Appearance.Options.UseForeColor = true;
        _lblCustomer.Appearance.Options.UseTextOptions = true;
        _lblCustomer.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblCustomer.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblCustomer.Dock = DockStyle.Fill;
        _lblCustomer.Location = new Point(0, 0);
        _lblCustomer.Margin = new Padding(0, 0, 8, 0);
        _lblCustomer.Name = "_lblCustomer";
        _lblCustomer.Size = new Size(142, 34);
        _lblCustomer.TabIndex = 0;
        _lblCustomer.Text = "Select Customer";
        // 
        // _customerPickerPanel
        // 
        _customerPickerPanel.ColumnCount = 2;
        _customerPickerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _customerPickerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 75F));
        _customerPickerPanel.Controls.Add(_customerLookup, 0, 0);
        _customerPickerPanel.Controls.Add(_btnNewCustomer, 1, 0);
        _customerPickerPanel.Dock = DockStyle.Fill;
        _customerPickerPanel.Font = new Font("Segoe UI", 9.5F);
        _customerPickerPanel.Location = new Point(150, 2);
        _customerPickerPanel.Margin = new Padding(0, 2, 0, 4);
        _customerPickerPanel.Name = "_customerPickerPanel";
        _customerPickerPanel.RowCount = 1;
        _customerPickerPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _customerPickerPanel.Size = new Size(450, 28);
        _customerPickerPanel.TabIndex = 1;
        // 
        // _customerLookup
        // 
        _customerLookup.Dock = DockStyle.Fill;
        _customerLookup.Location = new Point(0, 0);
        _customerLookup.Margin = new Padding(0, 0, 4, 0);
        _customerLookup.Name = "_customerLookup";
        _customerLookup.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _customerLookup.Properties.Appearance.Options.UseFont = true;
        _customerLookup.Properties.NullText = "Search existing customer...";
        _customerLookup.Size = new Size(371, 24);
        _customerLookup.TabIndex = 0;
        // 
        // _btnNewCustomer
        // 
        _btnNewCustomer.Dock = DockStyle.Fill;
        _btnNewCustomer.Location = new Point(375, 0);
        _btnNewCustomer.Margin = new Padding(0);
        _btnNewCustomer.Name = "_btnNewCustomer";
        _btnNewCustomer.Size = new Size(75, 28);
        _btnNewCustomer.TabIndex = 1;
        _btnNewCustomer.Text = "+ New";
        // 
        // _lblName
        // 
        _lblName.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _lblName.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _lblName.Appearance.Options.UseFont = true;
        _lblName.Appearance.Options.UseForeColor = true;
        _lblName.Appearance.Options.UseTextOptions = true;
        _lblName.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblName.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblName.Dock = DockStyle.Fill;
        _lblName.Location = new Point(0, 34);
        _lblName.Margin = new Padding(0, 0, 8, 0);
        _lblName.Name = "_lblName";
        _lblName.Size = new Size(142, 34);
        _lblName.TabIndex = 2;
        _lblName.Text = "Customer Name *";
        // 
        // _txtName
        // 
        _txtName.Dock = DockStyle.Fill;
        _txtName.Location = new Point(150, 36);
        _txtName.Margin = new Padding(0, 2, 0, 4);
        _txtName.Name = "_txtName";
        _txtName.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _txtName.Properties.Appearance.Options.UseFont = true;
        _txtName.Size = new Size(450, 24);
        _txtName.TabIndex = 3;
        // 
        // _lblPhone
        // 
        _lblPhone.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _lblPhone.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _lblPhone.Appearance.Options.UseFont = true;
        _lblPhone.Appearance.Options.UseForeColor = true;
        _lblPhone.Appearance.Options.UseTextOptions = true;
        _lblPhone.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblPhone.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblPhone.Dock = DockStyle.Fill;
        _lblPhone.Location = new Point(0, 68);
        _lblPhone.Margin = new Padding(0, 0, 8, 0);
        _lblPhone.Name = "_lblPhone";
        _lblPhone.Size = new Size(142, 34);
        _lblPhone.TabIndex = 4;
        _lblPhone.Text = "Contact Phone *";
        // 
        // _txtPhone
        // 
        _txtPhone.Dock = DockStyle.Fill;
        _txtPhone.Location = new Point(150, 70);
        _txtPhone.Margin = new Padding(0, 2, 0, 4);
        _txtPhone.Name = "_txtPhone";
        _txtPhone.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _txtPhone.Properties.Appearance.Options.UseFont = true;
        _txtPhone.Size = new Size(450, 24);
        _txtPhone.TabIndex = 5;
        // 
        // _lblAddress
        // 
        _lblAddress.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _lblAddress.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _lblAddress.Appearance.Options.UseFont = true;
        _lblAddress.Appearance.Options.UseForeColor = true;
        _lblAddress.Appearance.Options.UseTextOptions = true;
        _lblAddress.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblAddress.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        _lblAddress.Dock = DockStyle.Fill;
        _lblAddress.Location = new Point(0, 102);
        _lblAddress.Margin = new Padding(0, 0, 8, 0);
        _lblAddress.Name = "_lblAddress";
        _lblAddress.Padding = new Padding(0, 6, 0, 0);
        _lblAddress.Size = new Size(142, 62);
        _lblAddress.TabIndex = 6;
        _lblAddress.Text = "Delivery Address *";
        // 
        // _txtAddress
        // 
        _txtAddress.Dock = DockStyle.Fill;
        _txtAddress.Location = new Point(150, 104);
        _txtAddress.Margin = new Padding(0, 2, 0, 4);
        _txtAddress.Name = "_txtAddress";
        _txtAddress.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _txtAddress.Properties.Appearance.Options.UseFont = true;
        _txtAddress.Size = new Size(450, 56);
        _txtAddress.TabIndex = 7;
        // 
        // _lblSource
        // 
        _lblSource.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _lblSource.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _lblSource.Appearance.Options.UseFont = true;
        _lblSource.Appearance.Options.UseForeColor = true;
        _lblSource.Appearance.Options.UseTextOptions = true;
        _lblSource.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblSource.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblSource.Dock = DockStyle.Fill;
        _lblSource.Location = new Point(0, 164);
        _lblSource.Margin = new Padding(0, 0, 8, 0);
        _lblSource.Name = "_lblSource";
        _lblSource.Size = new Size(142, 34);
        _lblSource.TabIndex = 8;
        _lblSource.Text = "Order Source";
        // 
        // _comboSource
        // 
        _comboSource.Dock = DockStyle.Fill;
        _comboSource.EditValue = "Phone";
        _comboSource.Location = new Point(150, 166);
        _comboSource.Margin = new Padding(0, 2, 0, 4);
        _comboSource.Name = "_comboSource";
        _comboSource.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _comboSource.Properties.Appearance.Options.UseFont = true;
        _comboSource.Properties.Items.AddRange(new object[] { "Phone", "Online", "Walk-In" });
        _comboSource.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _comboSource.Size = new Size(450, 24);
        _comboSource.TabIndex = 9;
        // 
        // _lblFee
        // 
        _lblFee.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _lblFee.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _lblFee.Appearance.Options.UseFont = true;
        _lblFee.Appearance.Options.UseForeColor = true;
        _lblFee.Appearance.Options.UseTextOptions = true;
        _lblFee.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblFee.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblFee.Dock = DockStyle.Fill;
        _lblFee.Location = new Point(0, 198);
        _lblFee.Margin = new Padding(0, 0, 8, 0);
        _lblFee.Name = "_lblFee";
        _lblFee.Size = new Size(142, 34);
        _lblFee.TabIndex = 10;
        _lblFee.Text = "Delivery Fee";
        // 
        // _spinDeliveryFee
        // 
        _spinDeliveryFee.Dock = DockStyle.Fill;
        _spinDeliveryFee.EditValue = new decimal(new int[] { 10000, 0, 0, 131072 });
        _spinDeliveryFee.Location = new Point(150, 200);
        _spinDeliveryFee.Margin = new Padding(0, 2, 0, 4);
        _spinDeliveryFee.Name = "_spinDeliveryFee";
        _spinDeliveryFee.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _spinDeliveryFee.Properties.Appearance.Options.UseFont = true;
        _spinDeliveryFee.Properties.Mask.EditMask = "n2";
        _spinDeliveryFee.Properties.Mask.UseMaskAsDisplayFormat = true;
        _spinDeliveryFee.Size = new Size(450, 24);
        _spinDeliveryFee.TabIndex = 11;
        // 
        // _lblRider
        // 
        _lblRider.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _lblRider.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _lblRider.Appearance.Options.UseFont = true;
        _lblRider.Appearance.Options.UseForeColor = true;
        _lblRider.Appearance.Options.UseTextOptions = true;
        _lblRider.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblRider.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblRider.Dock = DockStyle.Fill;
        _lblRider.Location = new Point(0, 232);
        _lblRider.Margin = new Padding(0, 0, 8, 0);
        _lblRider.Name = "_lblRider";
        _lblRider.Size = new Size(142, 34);
        _lblRider.TabIndex = 12;
        _lblRider.Text = "Rider / Driver";
        // 
        // _txtRider
        // 
        _txtRider.Dock = DockStyle.Fill;
        _txtRider.Location = new Point(150, 234);
        _txtRider.Margin = new Padding(0, 2, 0, 4);
        _txtRider.Name = "_txtRider";
        _txtRider.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _txtRider.Properties.Appearance.Options.UseFont = true;
        _txtRider.Size = new Size(450, 24);
        _txtRider.TabIndex = 13;
        // 
        // _lblRiderPhone
        // 
        _lblRiderPhone.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _lblRiderPhone.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _lblRiderPhone.Appearance.Options.UseFont = true;
        _lblRiderPhone.Appearance.Options.UseForeColor = true;
        _lblRiderPhone.Appearance.Options.UseTextOptions = true;
        _lblRiderPhone.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblRiderPhone.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblRiderPhone.Dock = DockStyle.Fill;
        _lblRiderPhone.Location = new Point(0, 266);
        _lblRiderPhone.Margin = new Padding(0, 0, 8, 0);
        _lblRiderPhone.Name = "_lblRiderPhone";
        _lblRiderPhone.Size = new Size(142, 34);
        _lblRiderPhone.TabIndex = 14;
        _lblRiderPhone.Text = "Rider Phone";
        // 
        // _txtRiderPhone
        // 
        _txtRiderPhone.Dock = DockStyle.Fill;
        _txtRiderPhone.Location = new Point(150, 268);
        _txtRiderPhone.Margin = new Padding(0, 2, 0, 4);
        _txtRiderPhone.Name = "_txtRiderPhone";
        _txtRiderPhone.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _txtRiderPhone.Properties.Appearance.Options.UseFont = true;
        _txtRiderPhone.Size = new Size(450, 24);
        _txtRiderPhone.TabIndex = 15;
        // 
        // _lblNotes
        // 
        _lblNotes.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _lblNotes.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _lblNotes.Appearance.Options.UseFont = true;
        _lblNotes.Appearance.Options.UseForeColor = true;
        _lblNotes.Appearance.Options.UseTextOptions = true;
        _lblNotes.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblNotes.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        _lblNotes.Dock = DockStyle.Fill;
        _lblNotes.Location = new Point(0, 300);
        _lblNotes.Margin = new Padding(0, 0, 8, 0);
        _lblNotes.Name = "_lblNotes";
        _lblNotes.Padding = new Padding(0, 6, 0, 0);
        _lblNotes.Size = new Size(142, 54);
        _lblNotes.TabIndex = 16;
        _lblNotes.Text = "Special Notes";
        // 
        // _txtNotes
        // 
        _txtNotes.Dock = DockStyle.Fill;
        _txtNotes.Location = new Point(150, 302);
        _txtNotes.Margin = new Padding(0, 2, 0, 4);
        _txtNotes.MinimumSize = new Size(0, 50);
        _txtNotes.Name = "_txtNotes";
        _txtNotes.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _txtNotes.Properties.Appearance.Options.UseFont = true;
        _txtNotes.Size = new Size(450, 50);
        _txtNotes.TabIndex = 17;
        // 
        // _lblPacking
        // 
        _lblPacking.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _lblPacking.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _lblPacking.Appearance.Options.UseFont = true;
        _lblPacking.Appearance.Options.UseForeColor = true;
        _lblPacking.Appearance.Options.UseTextOptions = true;
        _lblPacking.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblPacking.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblPacking.Dock = DockStyle.Fill;
        _lblPacking.Location = new Point(0, 354);
        _lblPacking.Margin = new Padding(0, 0, 8, 0);
        _lblPacking.Name = "_lblPacking";
        _lblPacking.Size = new Size(142, 56);
        _lblPacking.TabIndex = 18;
        _lblPacking.Text = "Packing";
        // 
        // _comboPacking
        // 
        _comboPacking.Dock = DockStyle.Fill;
        _comboPacking.EditValue = "No";
        _comboPacking.Location = new Point(150, 356);
        _comboPacking.Margin = new Padding(0, 2, 0, 4);
        _comboPacking.Name = "_comboPacking";
        _comboPacking.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _comboPacking.Properties.Appearance.Options.UseFont = true;
        _comboPacking.Properties.Items.AddRange(new object[] { "No", "Yes" });
        _comboPacking.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _comboPacking.Size = new Size(450, 24);
        _comboPacking.TabIndex = 19;
        // 
        // bottomPanel
        // 
        bottomPanel.AutoSize = true;
        bottomPanel.Controls.Add(_btnConfirm);
        bottomPanel.Controls.Add(_btnCancel);
        bottomPanel.Dock = DockStyle.Fill;
        bottomPanel.FlowDirection = FlowDirection.RightToLeft;
        bottomPanel.Location = new Point(18, 492);
        bottomPanel.Margin = new Padding(0, 8, 0, 0);
        bottomPanel.Name = "bottomPanel";
        bottomPanel.Padding = new Padding(0, 4, 0, 0);
        bottomPanel.Size = new Size(606, 33);
        bottomPanel.TabIndex = 2;
        // 
        // _btnConfirm
        // 
        _btnConfirm.Appearance.BackColor = Color.FromArgb(13, 148, 136);
        _btnConfirm.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _btnConfirm.Appearance.ForeColor = Color.White;
        _btnConfirm.Appearance.Options.UseBackColor = true;
        _btnConfirm.Appearance.Options.UseFont = true;
        _btnConfirm.Appearance.Options.UseForeColor = true;
        _btnConfirm.Cursor = Cursors.Hand;
        _btnConfirm.DialogResult = DialogResult.OK;
        _btnConfirm.Location = new Point(456, 7);
        _btnConfirm.Name = "_btnConfirm";
        _btnConfirm.Size = new Size(147, 23);
        _btnConfirm.TabIndex = 0;
        _btnConfirm.Text = "Confirm Delivery";
        // 
        // _btnCancel
        // 
        _btnCancel.Appearance.Font = new Font("Segoe UI", 9.5F);
        _btnCancel.Appearance.Options.UseFont = true;
        _btnCancel.DialogResult = DialogResult.Cancel;
        _btnCancel.Location = new Point(378, 4);
        _btnCancel.Margin = new Padding(8, 0, 0, 0);
        _btnCancel.Name = "_btnCancel";
        _btnCancel.Size = new Size(75, 23);
        _btnCancel.TabIndex = 1;
        _btnCancel.Text = "Cancel";
        // 
        // DeliveryDetailsDialog
        // 
        AcceptButton = _btnConfirm;
        CancelButton = _btnCancel;
        ClientSize = new Size(642, 535);
        Controls.Add(root);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        MinimumSize = new Size(580, 470);
        Name = "DeliveryDetailsDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Delivery Order Details";
        root.ResumeLayout(false);
        root.PerformLayout();
        topPanel.ResumeLayout(false);
        topPanel.PerformLayout();
        formPanel.ResumeLayout(false);
        formPanel.PerformLayout();
        _customerPickerPanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_customerLookup.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtName.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtPhone.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtAddress.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_comboSource.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_spinDeliveryFee.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtRider.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtRiderPhone.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtNotes.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_comboPacking.Properties).EndInit();
        bottomPanel.ResumeLayout(false);
        ResumeLayout(false);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }
}
