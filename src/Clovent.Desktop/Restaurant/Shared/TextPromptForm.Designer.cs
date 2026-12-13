namespace Clovent.Desktop.Restaurant.Shared;

partial class TextPromptForm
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
        label1 = new System.Windows.Forms.Label();
        _textEdit = new DevExpress.XtraEditors.MemoEdit();
        ((System.ComponentModel.ISupportInitialize)_textEdit.Properties).BeginInit();
        SuspendLayout();
        _contentPanel.SuspendLayout();
        _contentPanel.RowCount = 2;
        _contentPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        _contentPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 64F));
        _contentPanel.Controls.Add(label1, 0, 0);
        _contentPanel.Controls.Add(_textEdit, 0, 1);
        _contentPanel.SetColumnSpan(label1, 2);
        _contentPanel.SetColumnSpan(_textEdit, 2);
        // label1
        label1.AutoSize = true;
        label1.Dock = System.Windows.Forms.DockStyle.Fill;
        label1.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
        label1.Name = "label1";
        label1.Text = "Value:";
        label1.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        // _textEdit
        _textEdit.Dock = System.Windows.Forms.DockStyle.Fill;
        _textEdit.Margin = new System.Windows.Forms.Padding(0);
        _textEdit.Name = "_textEdit";
        // TextPromptForm
        ClientSize = new System.Drawing.Size(420, 170);
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ((System.ComponentModel.ISupportInitialize)_textEdit.Properties).EndInit();
        _contentPanel.ResumeLayout(false);
        _contentPanel.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private DevExpress.XtraEditors.MemoEdit _textEdit;

    private System.Windows.Forms.Label label1;
}
