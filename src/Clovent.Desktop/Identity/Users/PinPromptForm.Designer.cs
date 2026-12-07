namespace Clovent.Desktop.Identity.Users;

partial class PinPromptForm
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
        _newPinLabel = new DevExpress.XtraEditors.LabelControl();
        _confirmPinLabel = new DevExpress.XtraEditors.LabelControl();
        _newPinEdit = new DevExpress.XtraEditors.TextEdit();
        _confirmPinEdit = new DevExpress.XtraEditors.TextEdit();
        ((System.ComponentModel.ISupportInitialize)_newPinEdit.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_confirmPinEdit.Properties).BeginInit();
        _contentPanel.SuspendLayout();
        SuspendLayout();
        //
        // _contentPanel
        //
        _contentPanel.RowCount = 2;
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(_newPinLabel, 0, 0);
        _contentPanel.Controls.Add(_newPinEdit, 1, 0);
        _contentPanel.Controls.Add(_confirmPinLabel, 0, 1);
        _contentPanel.Controls.Add(_confirmPinEdit, 1, 1);
        //
        // _newPinLabel
        //
        _newPinLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _newPinLabel.Appearance.Options.UseTextOptions = true;
        _newPinLabel.Dock = DockStyle.Fill;
        _newPinLabel.Name = "_newPinLabel";
        _newPinLabel.Padding = new Padding(0, 6, 8, 0);
        _newPinLabel.TabIndex = 0;
        _newPinLabel.Text = "New PIN:";
        //
        // _confirmPinLabel
        //
        _confirmPinLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _confirmPinLabel.Appearance.Options.UseTextOptions = true;
        _confirmPinLabel.Dock = DockStyle.Fill;
        _confirmPinLabel.Name = "_confirmPinLabel";
        _confirmPinLabel.Padding = new Padding(0, 6, 8, 0);
        _confirmPinLabel.TabIndex = 2;
        _confirmPinLabel.Text = "Confirm PIN:";
        //
        // _newPinEdit
        //
        _newPinEdit.Margin = new Padding(0, 3, 0, 3);
        _newPinEdit.MinimumSize = new Size(0, 30);
        _newPinEdit.Name = "_newPinEdit";
        _newPinEdit.Properties.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _newPinEdit.Properties.Appearance.Options.UseTextOptions = true;
        _newPinEdit.Properties.PasswordChar = '*';
        _newPinEdit.Size = new Size(280, 30);
        _newPinEdit.TabIndex = 1;
        //
        // _confirmPinEdit
        //
        _confirmPinEdit.Margin = new Padding(0, 3, 0, 3);
        _confirmPinEdit.MinimumSize = new Size(0, 30);
        _confirmPinEdit.Name = "_confirmPinEdit";
        _confirmPinEdit.Properties.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _confirmPinEdit.Properties.Appearance.Options.UseTextOptions = true;
        _confirmPinEdit.Properties.PasswordChar = '*';
        _confirmPinEdit.Size = new Size(280, 30);
        _confirmPinEdit.TabIndex = 3;
        //
        // PinPromptForm
        //
        Name = "PinPromptForm";
        Text = "Set PIN";
        ((System.ComponentModel.ISupportInitialize)_newPinEdit.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_confirmPinEdit.Properties).EndInit();
        _contentPanel.ResumeLayout(false);
        _contentPanel.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private DevExpress.XtraEditors.LabelControl _newPinLabel;
    private DevExpress.XtraEditors.LabelControl _confirmPinLabel;
    private DevExpress.XtraEditors.TextEdit _newPinEdit;
    private DevExpress.XtraEditors.TextEdit _confirmPinEdit;
}
