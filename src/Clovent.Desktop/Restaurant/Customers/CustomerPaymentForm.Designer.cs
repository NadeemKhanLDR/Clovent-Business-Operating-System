using System.Drawing;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base.Appearance;
using DevExpress.XtraEditors;

namespace Clovent.Desktop.Restaurant.Customers;

partial class CustomerPaymentForm
{
    private System.ComponentModel.IContainer components = null;

    private TextEdit _txtCustomer;
    private TextEdit _txtOutstanding;
    private TextEdit _txtAdvance;
    private SpinEdit _spinAmount;
    private TextEdit _txtApplied;
    private TextEdit _txtNewAdvance;
    private ComboBoxEdit _comboPaymentMethod;
    private TextEdit _txtReference;
    private MemoEdit _txtNotes;
    private SimpleButton _btnCancel;
    private SimpleButton _btnSubmit;

    // Layout Panels and Static Labels
    private TableLayoutPanel root;
    private TableLayoutPanel fieldTable;
    private FlowLayoutPanel btnPanel;
    private LabelControl lblCustomer;
    private LabelControl lblOutstanding;
    private LabelControl lblAdvance;
    private LabelControl lblAmount;
    private LabelControl lblApplied;
    private LabelControl lblNewAdvance;
    private LabelControl lblPaymentMethod;
    private LabelControl lblReference;
    private LabelControl lblNotes;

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
        _txtCustomer = new TextEdit();
        _txtOutstanding = new TextEdit();
        _txtAdvance = new TextEdit();
        _spinAmount = new SpinEdit();
        _txtApplied = new TextEdit();
        _txtNewAdvance = new TextEdit();
        _comboPaymentMethod = new ComboBoxEdit();
        _txtReference = new TextEdit();
        _txtNotes = new MemoEdit();
        _btnCancel = new SimpleButton();
        _btnSubmit = new SimpleButton();
        root = new TableLayoutPanel();
        fieldTable = new TableLayoutPanel();
        lblCustomer = new LabelControl();
        lblOutstanding = new LabelControl();
        lblAdvance = new LabelControl();
        lblAmount = new LabelControl();
        lblApplied = new LabelControl();
        lblNewAdvance = new LabelControl();
        lblPaymentMethod = new LabelControl();
        lblReference = new LabelControl();
        lblNotes = new LabelControl();
        btnPanel = new FlowLayoutPanel();
        ((System.ComponentModel.ISupportInitialize)_txtCustomer.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtOutstanding.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtAdvance.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_spinAmount.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtApplied.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtNewAdvance.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_comboPaymentMethod.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtReference.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_txtNotes.Properties).BeginInit();
        root.SuspendLayout();
        fieldTable.SuspendLayout();
        btnPanel.SuspendLayout();
        SuspendLayout();
        // 
        // _txtCustomer
        // 
        _txtCustomer.Dock = DockStyle.Fill;
        _txtCustomer.Location = new Point(153, 3);
        _txtCustomer.Name = "_txtCustomer";
        _txtCustomer.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _txtCustomer.Properties.Appearance.Options.UseFont = true;
        _txtCustomer.Properties.ReadOnly = true;
        _txtCustomer.Size = new Size(296, 24);
        _txtCustomer.TabIndex = 1;
        // 
        // _txtOutstanding
        // 
        _txtOutstanding.Dock = DockStyle.Fill;
        _txtOutstanding.Location = new Point(153, 37);
        _txtOutstanding.Name = "_txtOutstanding";
        _txtOutstanding.Properties.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _txtOutstanding.Properties.Appearance.Options.UseFont = true;
        _txtOutstanding.Properties.ReadOnly = true;
        _txtOutstanding.Size = new Size(296, 24);
        _txtOutstanding.TabIndex = 3;
        // 
        // _txtAdvance
        // 
        _txtAdvance.Dock = DockStyle.Fill;
        _txtAdvance.Location = new Point(153, 71);
        _txtAdvance.Name = "_txtAdvance";
        _txtAdvance.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _txtAdvance.Properties.Appearance.Options.UseFont = true;
        _txtAdvance.Properties.ReadOnly = true;
        _txtAdvance.Size = new Size(296, 24);
        _txtAdvance.TabIndex = 5;
        // 
        // _spinAmount
        // 
        _spinAmount.Dock = DockStyle.Fill;
        _spinAmount.EditValue = new decimal(new int[] { 0, 0, 0, 0 });
        _spinAmount.Location = new Point(153, 105);
        _spinAmount.Name = "_spinAmount";
        _spinAmount.Properties.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _spinAmount.Properties.Appearance.Options.UseFont = true;
        _spinAmount.Properties.Mask.EditMask = "n2";
        _spinAmount.Properties.Mask.UseMaskAsDisplayFormat = true;
        _spinAmount.Properties.MaxValue = new decimal(new int[] { 99999999, 0, 0, 0 });
        _spinAmount.Size = new Size(296, 24);
        _spinAmount.TabIndex = 7;
        // 
        // _txtApplied
        // 
        _txtApplied.Dock = DockStyle.Fill;
        _txtApplied.Location = new Point(153, 139);
        _txtApplied.Name = "_txtApplied";
        _txtApplied.Properties.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _txtApplied.Properties.Appearance.ForeColor = Color.FromArgb(22, 101, 52);
        _txtApplied.Properties.Appearance.Options.UseFont = true;
        _txtApplied.Properties.Appearance.Options.UseForeColor = true;
        _txtApplied.Properties.ReadOnly = true;
        _txtApplied.Size = new Size(296, 24);
        _txtApplied.TabIndex = 9;
        // 
        // _txtNewAdvance
        // 
        _txtNewAdvance.Dock = DockStyle.Fill;
        _txtNewAdvance.Location = new Point(153, 173);
        _txtNewAdvance.Name = "_txtNewAdvance";
        _txtNewAdvance.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _txtNewAdvance.Properties.Appearance.ForeColor = Color.FromArgb(30, 64, 175);
        _txtNewAdvance.Properties.Appearance.Options.UseFont = true;
        _txtNewAdvance.Properties.Appearance.Options.UseForeColor = true;
        _txtNewAdvance.Properties.ReadOnly = true;
        _txtNewAdvance.Size = new Size(296, 24);
        _txtNewAdvance.TabIndex = 11;
        // 
        // _comboPaymentMethod
        // 
        _comboPaymentMethod.Dock = DockStyle.Fill;
        _comboPaymentMethod.Location = new Point(153, 207);
        _comboPaymentMethod.Name = "_comboPaymentMethod";
        _comboPaymentMethod.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _comboPaymentMethod.Properties.Appearance.Options.UseFont = true;
        _comboPaymentMethod.Properties.Items.AddRange(new object[] { "Cash", "Credit Card" });
        _comboPaymentMethod.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _comboPaymentMethod.Size = new Size(296, 24);
        _comboPaymentMethod.TabIndex = 13;
        // 
        // _txtReference
        // 
        _txtReference.Dock = DockStyle.Fill;
        _txtReference.Location = new Point(153, 241);
        _txtReference.Name = "_txtReference";
        _txtReference.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _txtReference.Properties.Appearance.Options.UseFont = true;
        _txtReference.Size = new Size(296, 24);
        _txtReference.TabIndex = 15;
        // 
        // _txtNotes
        // 
        _txtNotes.Dock = DockStyle.Fill;
        _txtNotes.Location = new Point(153, 275);
        _txtNotes.Name = "_txtNotes";
        _txtNotes.Properties.Appearance.Font = new Font("Segoe UI", 9.5F);
        _txtNotes.Properties.Appearance.Options.UseFont = true;
        _txtNotes.Size = new Size(296, 64);
        _txtNotes.TabIndex = 17;
        // 
        // _btnCancel
        // 
        _btnCancel.DialogResult = DialogResult.Cancel;
        _btnCancel.Location = new Point(354, 9);
        _btnCancel.MinimumSize = new Size(95, 34);
        _btnCancel.Name = "_btnCancel";
        _btnCancel.Size = new Size(95, 34);
        _btnCancel.TabIndex = 0;
        _btnCancel.Text = "Cancel";
        // 
        // _btnSubmit
        // 
        _btnSubmit.Location = new Point(208, 9);
        _btnSubmit.MinimumSize = new Size(140, 34);
        _btnSubmit.Name = "_btnSubmit";
        _btnSubmit.Size = new Size(140, 34);
        _btnSubmit.TabIndex = 1;
        _btnSubmit.Text = "Record Payment";
        _btnSubmit.Click += BtnSubmit_Click;
        // 
        // root
        // 
        root.ColumnCount = 1;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.Controls.Add(fieldTable, 0, 0);
        root.Controls.Add(btnPanel, 0, 1);
        root.Dock = DockStyle.Fill;
        root.Location = new Point(0, 0);
        root.Name = "root";
        root.Padding = new Padding(16);
        root.RowCount = 2;
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
        root.Size = new Size(490, 430);
        root.TabIndex = 0;
        // 
        // fieldTable
        // 
        fieldTable.ColumnCount = 2;
        fieldTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
        fieldTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        fieldTable.Controls.Add(lblCustomer, 0, 0);
        fieldTable.Controls.Add(_txtCustomer, 1, 0);
        fieldTable.Controls.Add(lblOutstanding, 0, 1);
        fieldTable.Controls.Add(_txtOutstanding, 1, 1);
        fieldTable.Controls.Add(lblAdvance, 0, 2);
        fieldTable.Controls.Add(_txtAdvance, 1, 2);
        fieldTable.Controls.Add(lblAmount, 0, 3);
        fieldTable.Controls.Add(_spinAmount, 1, 3);
        fieldTable.Controls.Add(lblApplied, 0, 4);
        fieldTable.Controls.Add(_txtApplied, 1, 4);
        fieldTable.Controls.Add(lblNewAdvance, 0, 5);
        fieldTable.Controls.Add(_txtNewAdvance, 1, 5);
        fieldTable.Controls.Add(lblPaymentMethod, 0, 6);
        fieldTable.Controls.Add(_comboPaymentMethod, 1, 6);
        fieldTable.Controls.Add(lblReference, 0, 7);
        fieldTable.Controls.Add(_txtReference, 1, 7);
        fieldTable.Controls.Add(lblNotes, 0, 8);
        fieldTable.Controls.Add(_txtNotes, 1, 8);
        fieldTable.Dock = DockStyle.Fill;
        fieldTable.Location = new Point(19, 19);
        fieldTable.Name = "fieldTable";
        fieldTable.RowCount = 9;
        fieldTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        fieldTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        fieldTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        fieldTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        fieldTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        fieldTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        fieldTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        fieldTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        fieldTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        fieldTable.Size = new Size(452, 342);
        fieldTable.TabIndex = 0;
        // 
        // lblCustomer
        // 
        lblCustomer.Appearance.Font = new Font("Segoe UI", 9.5F);
        lblCustomer.Appearance.Options.UseFont = true;
        lblCustomer.Appearance.Options.UseTextOptions = true;
        lblCustomer.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        lblCustomer.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblCustomer.Dock = DockStyle.Fill;
        lblCustomer.Location = new Point(3, 3);
        lblCustomer.Name = "lblCustomer";
        lblCustomer.Padding = new Padding(0, 0, 8, 0);
        lblCustomer.Size = new Size(144, 28);
        lblCustomer.TabIndex = 0;
        lblCustomer.Text = "Customer:";
        // 
        // lblOutstanding
        // 
        lblOutstanding.Appearance.Font = new Font("Segoe UI", 9.5F);
        lblOutstanding.Appearance.Options.UseFont = true;
        lblOutstanding.Appearance.Options.UseTextOptions = true;
        lblOutstanding.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        lblOutstanding.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblOutstanding.Dock = DockStyle.Fill;
        lblOutstanding.Location = new Point(3, 37);
        lblOutstanding.Name = "lblOutstanding";
        lblOutstanding.Padding = new Padding(0, 0, 8, 0);
        lblOutstanding.Size = new Size(144, 28);
        lblOutstanding.TabIndex = 2;
        lblOutstanding.Text = "Outstanding A/R:";
        // 
        // lblAdvance
        // 
        lblAdvance.Appearance.Font = new Font("Segoe UI", 9.5F);
        lblAdvance.Appearance.Options.UseFont = true;
        lblAdvance.Appearance.Options.UseTextOptions = true;
        lblAdvance.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        lblAdvance.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblAdvance.Dock = DockStyle.Fill;
        lblAdvance.Location = new Point(3, 71);
        lblAdvance.Name = "lblAdvance";
        lblAdvance.Padding = new Padding(0, 0, 8, 0);
        lblAdvance.Size = new Size(144, 28);
        lblAdvance.TabIndex = 4;
        lblAdvance.Text = "Advance Balance:";
        // 
        // lblAmount
        // 
        lblAmount.Appearance.Font = new Font("Segoe UI", 9.5F);
        lblAmount.Appearance.Options.UseFont = true;
        lblAmount.Appearance.Options.UseTextOptions = true;
        lblAmount.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        lblAmount.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblAmount.Dock = DockStyle.Fill;
        lblAmount.Location = new Point(3, 105);
        lblAmount.Name = "lblAmount";
        lblAmount.Padding = new Padding(0, 0, 8, 0);
        lblAmount.Size = new Size(144, 28);
        lblAmount.TabIndex = 6;
        lblAmount.Text = "Payment Amount *:";
        // 
        // lblApplied
        // 
        lblApplied.Appearance.Font = new Font("Segoe UI", 9.5F);
        lblApplied.Appearance.Options.UseFont = true;
        lblApplied.Appearance.Options.UseTextOptions = true;
        lblApplied.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        lblApplied.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblApplied.Dock = DockStyle.Fill;
        lblApplied.Location = new Point(3, 139);
        lblApplied.Name = "lblApplied";
        lblApplied.Padding = new Padding(0, 0, 8, 0);
        lblApplied.Size = new Size(144, 28);
        lblApplied.TabIndex = 8;
        lblApplied.Text = "Applied to A/R:";
        // 
        // lblNewAdvance
        // 
        lblNewAdvance.Appearance.Font = new Font("Segoe UI", 9.5F);
        lblNewAdvance.Appearance.Options.UseFont = true;
        lblNewAdvance.Appearance.Options.UseTextOptions = true;
        lblNewAdvance.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        lblNewAdvance.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblNewAdvance.Dock = DockStyle.Fill;
        lblNewAdvance.Location = new Point(3, 173);
        lblNewAdvance.Name = "lblNewAdvance";
        lblNewAdvance.Padding = new Padding(0, 0, 8, 0);
        lblNewAdvance.Size = new Size(144, 28);
        lblNewAdvance.TabIndex = 10;
        lblNewAdvance.Text = "New Advance:";
        // 
        // lblPaymentMethod
        // 
        lblPaymentMethod.Appearance.Font = new Font("Segoe UI", 9.5F);
        lblPaymentMethod.Appearance.Options.UseFont = true;
        lblPaymentMethod.Appearance.Options.UseTextOptions = true;
        lblPaymentMethod.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        lblPaymentMethod.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblPaymentMethod.Dock = DockStyle.Fill;
        lblPaymentMethod.Location = new Point(3, 207);
        lblPaymentMethod.Name = "lblPaymentMethod";
        lblPaymentMethod.Padding = new Padding(0, 0, 8, 0);
        lblPaymentMethod.Size = new Size(144, 28);
        lblPaymentMethod.TabIndex = 12;
        lblPaymentMethod.Text = "Payment Method *:";
        // 
        // lblReference
        // 
        lblReference.Appearance.Font = new Font("Segoe UI", 9.5F);
        lblReference.Appearance.Options.UseFont = true;
        lblReference.Appearance.Options.UseTextOptions = true;
        lblReference.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        lblReference.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblReference.Dock = DockStyle.Fill;
        lblReference.Location = new Point(3, 241);
        lblReference.Name = "lblReference";
        lblReference.Padding = new Padding(0, 0, 8, 0);
        lblReference.Size = new Size(144, 28);
        lblReference.TabIndex = 14;
        lblReference.Text = "Reference #:";
        // 
        // lblNotes
        // 
        lblNotes.Appearance.Font = new Font("Segoe UI", 9.5F);
        lblNotes.Appearance.Options.UseFont = true;
        lblNotes.Appearance.Options.UseTextOptions = true;
        lblNotes.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        lblNotes.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblNotes.Dock = DockStyle.Fill;
        lblNotes.Location = new Point(3, 275);
        lblNotes.Name = "lblNotes";
        lblNotes.Padding = new Padding(0, 0, 8, 0);
        lblNotes.Size = new Size(144, 64);
        lblNotes.TabIndex = 16;
        lblNotes.Text = "Notes:";
        // 
        // btnPanel
        // 
        btnPanel.Controls.Add(_btnCancel);
        btnPanel.Controls.Add(_btnSubmit);
        btnPanel.Dock = DockStyle.Fill;
        btnPanel.FlowDirection = FlowDirection.RightToLeft;
        btnPanel.Location = new Point(19, 367);
        btnPanel.Name = "btnPanel";
        btnPanel.Padding = new Padding(0, 6, 0, 0);
        btnPanel.Size = new Size(452, 44);
        btnPanel.TabIndex = 1;
        // 
        // CustomerPaymentForm
        // 
        AcceptButton = _btnSubmit;
        CancelButton = _btnCancel;
        ClientSize = new Size(490, 430);
        Controls.Add(root);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        IconOptions.ShowIcon = false;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "CustomerPaymentForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Receive Customer Payment";
        Load += CustomerPaymentForm_Load;
        ((System.ComponentModel.ISupportInitialize)_txtCustomer.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtOutstanding.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtAdvance.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_spinAmount.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtApplied.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtNewAdvance.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_comboPaymentMethod.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtReference.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_txtNotes.Properties).EndInit();
        root.ResumeLayout(false);
        fieldTable.ResumeLayout(false);
        fieldTable.PerformLayout();
        btnPanel.ResumeLayout(false);
        ResumeLayout(false);
    }
}
