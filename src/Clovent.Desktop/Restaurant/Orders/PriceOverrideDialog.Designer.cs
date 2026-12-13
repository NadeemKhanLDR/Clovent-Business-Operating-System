using DevExpress.XtraEditors;

namespace Clovent.Desktop.Restaurant.Orders;

partial class PriceOverrideDialog
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>Clean up any resources being used.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    #region Component Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify the contents of
    /// this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        label2 = new Label();
        label3 = new Label();
        _currentPriceLabel = new LabelControl();
        _newPriceEdit = new SpinEdit();
        _reasonEdit = new MemoEdit();
        ((System.ComponentModel.ISupportInitialize)_newPriceEdit.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_reasonEdit.Properties).BeginInit();
        SuspendLayout();
        _contentPanel.SuspendLayout();
        // 
        // label2
        // 
        label2.AutoSize = true;
        label2.Dock = DockStyle.Left;
        label2.Location = new Point(15, 35);
        label2.Name = "label2";
        label2.Padding = new Padding(0, 4, 0, 4);
        label2.Size = new Size(67, 26);
        label2.TabIndex = 1;
        label2.Text = "New Price: *";
        label2.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // label3
        // 
        label3.AutoSize = true;
        label3.Dock = DockStyle.Left;
        label3.Location = new Point(15, 61);
        label3.Name = "label3";
        label3.Padding = new Padding(0, 4, 0, 4);
        label3.Size = new Size(47, 367);
        label3.TabIndex = 3;
        label3.Text = "Reason:";
        label3.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _currentPriceLabel
        // 
        _currentPriceLabel.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _currentPriceLabel.Appearance.Options.UseFont = true;
        _currentPriceLabel.Dock = DockStyle.Top;
        _currentPriceLabel.Location = new Point(15, 15);
        _currentPriceLabel.Name = "_currentPriceLabel";
        _currentPriceLabel.Size = new Size(84, 17);
        _currentPriceLabel.TabIndex = 0;
        _currentPriceLabel.Text = "Current price:";
        // 
        // _newPriceEdit
        // 
        _newPriceEdit.Dock = DockStyle.Top;
        _newPriceEdit.EditValue = new decimal(new int[] { 0, 0, 0, 0 });
        _newPriceEdit.Location = new Point(88, 38);
        _newPriceEdit.Name = "_newPriceEdit";
        _newPriceEdit.Properties.Increment = new decimal(new int[] { 1, 0, 0, 131072 });
        _newPriceEdit.Properties.MaxValue = new decimal(new int[] { 1000000, 0, 0, 0 });
        _newPriceEdit.Size = new Size(435, 20);
        _newPriceEdit.TabIndex = 2;
        // 
        // _reasonEdit
        // 
        _reasonEdit.Dock = DockStyle.Top;
        _reasonEdit.Location = new Point(88, 64);
        _reasonEdit.Name = "_reasonEdit";
        _reasonEdit.Size = new Size(435, 60);
        _reasonEdit.TabIndex = 4;
        // 
        // _contentPanel
        //
        _contentPanel.RowCount = 3;
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(_currentPriceLabel, 0, 0);
        _contentPanel.SetColumnSpan(_currentPriceLabel, 2);
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(label2, 0, 1);
        _contentPanel.Controls.Add(_newPriceEdit, 1, 1);
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(label3, 0, 2);
        _contentPanel.Controls.Add(_reasonEdit, 1, 2);
        //
        // PriceOverrideDialog
        // 
        ClientSize = new Size(538, 488);
        Name = "PriceOverrideDialog";
        ((System.ComponentModel.ISupportInitialize)_newPriceEdit.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_reasonEdit.Properties).EndInit();
        _contentPanel.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private LabelControl _currentPriceLabel;
    private SpinEdit _newPriceEdit;
    private MemoEdit _reasonEdit;

    private System.Windows.Forms.Label label2;
    private System.Windows.Forms.Label label3;
}
