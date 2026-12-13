using DevExpress.XtraEditors;

namespace Clovent.Desktop.Restaurant.Orders;

partial class TableTransferDialog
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
        label1 = new LabelControl();
        _tableCombo = new ComboBoxEdit();
        ((System.ComponentModel.ISupportInitialize)_tableCombo.Properties).BeginInit();
        SuspendLayout();
        _contentPanel.SuspendLayout();
        // 
        // label1
        // 
        label1.Dock = DockStyle.Left;
        label1.Location = new Point(15, 15);
        label1.Name = "label1";
        label1.Padding = new Padding(0, 4, 0, 4);
        label1.Size = new Size(54, 21);
        label1.TabIndex = 0;
        label1.Text = "New Table:";
        // 
        // _tableCombo
        // 
        _tableCombo.Dock = DockStyle.Top;
        _tableCombo.Location = new Point(75, 15);
        _tableCombo.Name = "_tableCombo";
        _tableCombo.Size = new Size(390, 20);
        _tableCombo.TabIndex = 1;
        // 
        // _contentPanel
        //
        _contentPanel.RowCount = 1;
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(label1, 0, 0);
        _contentPanel.Controls.Add(_tableCombo, 1, 0);
        //
        // TableTransferDialog
        // 
        ClientSize = new Size(480, 200);
        Name = "TableTransferDialog";
        ((System.ComponentModel.ISupportInitialize)_tableCombo.Properties).EndInit();
        _contentPanel.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ComboBoxEdit _tableCombo;

    private LabelControl label1;
}
