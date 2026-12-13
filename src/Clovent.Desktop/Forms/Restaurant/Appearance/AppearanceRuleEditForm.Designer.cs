using Clovent.Desktop.Forms.Base.Appearance;
using DevExpress.XtraEditors;
using System.Drawing;
using System.Windows.Forms;

namespace Clovent.Desktop.Forms.Restaurant.Appearance;

partial class AppearanceRuleEditForm
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer components = null;

    private ComboBoxEdit _scopeTypeCombo;
    private ComboBoxEdit _scopeKeyCombo;

    private CheckEdit _overrideFontCheck;
    private ComboBoxEdit _fontFamilyCombo;
    private SpinEdit _fontSizeEdit;
    private CheckEdit _boldCheck;
    private CheckEdit _italicCheck;
    private CheckEdit _underlineCheck;
    private CheckEdit _strikeoutCheck;

    private CheckEdit _overrideForeColorCheck;
    private ColorEdit _foreColorEdit;

    private CheckEdit _overrideBackColorCheck;
    private ColorEdit _backColorEdit;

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
        label1 = new Label();
        label2 = new Label();
        label4 = new Label();
        label5 = new Label();
        label6 = new Label();
        _stylePanel = new TableLayoutPanel();
        _boldCheck = new CheckEdit();
        _italicCheck = new CheckEdit();
        _underlineCheck = new CheckEdit();
        _strikeoutCheck = new CheckEdit();
        label8 = new Label();
        label10 = new Label();
        _scopeTypeCombo = new ComboBoxEdit();
        _scopeKeyCombo = new ComboBoxEdit();
        _overrideFontCheck = new CheckEdit();
        _fontFamilyCombo = new ComboBoxEdit();
        _fontSizeEdit = new SpinEdit();
        _overrideForeColorCheck = new CheckEdit();
        _foreColorEdit = new ColorEdit();
        _overrideBackColorCheck = new CheckEdit();
        _backColorEdit = new ColorEdit();
        _stylePanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_boldCheck.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_italicCheck.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_underlineCheck.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_strikeoutCheck.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_scopeTypeCombo.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_scopeKeyCombo.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_overrideFontCheck.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_fontFamilyCombo.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_fontSizeEdit.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_overrideForeColorCheck.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_foreColorEdit.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_overrideBackColorCheck.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_backColorEdit.Properties).BeginInit();
        SuspendLayout();
        _contentPanel.SuspendLayout();
        // 
        // label1
        // 
        label1.AutoSize = true;
        label1.Dock = DockStyle.Left;
        label1.Location = new Point(15, 12);
        label1.Name = "label1";
        label1.Padding = new Padding(0, 4, 0, 4);
        label1.Size = new Size(60, 26);
        label1.TabIndex = 0;
        label1.Text = "Applies To:";
        label1.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // label2
        // 
        label2.AutoSize = true;
        label2.Dock = DockStyle.Left;
        label2.Location = new Point(15, 38);
        label2.Name = "label2";
        label2.Padding = new Padding(0, 4, 0, 4);
        label2.Size = new Size(61, 26);
        label2.TabIndex = 2;
        label2.Text = "Scope Key:";
        label2.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // label4
        // 
        label4.AutoSize = true;
        label4.Dock = DockStyle.Left;
        label4.Location = new Point(15, 90);
        label4.Name = "label4";
        label4.Padding = new Padding(0, 4, 0, 4);
        label4.Size = new Size(66, 26);
        label4.TabIndex = 5;
        label4.Text = "Font Family:";
        label4.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // label5
        // 
        label5.AutoSize = true;
        label5.Dock = DockStyle.Left;
        label5.Location = new Point(15, 116);
        label5.Name = "label5";
        label5.Padding = new Padding(0, 4, 0, 4);
        label5.Size = new Size(55, 26);
        label5.TabIndex = 7;
        label5.Text = "Font Size:";
        label5.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // label6
        // 
        label6.AutoSize = true;
        label6.Dock = DockStyle.Left;
        label6.Location = new Point(15, 142);
        label6.Name = "label6";
        label6.Padding = new Padding(0, 4, 0, 4);
        label6.Size = new Size(35, 100);
        label6.TabIndex = 9;
        label6.Text = "Style:";
        label6.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _stylePanel
        // 
        _stylePanel.ColumnCount = 4;
        _stylePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _stylePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _stylePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _stylePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _stylePanel.Controls.Add(_boldCheck, 0, 0);
        _stylePanel.Controls.Add(_italicCheck, 1, 0);
        _stylePanel.Controls.Add(_underlineCheck, 2, 0);
        _stylePanel.Controls.Add(_strikeoutCheck, 3, 0);
        _stylePanel.AutoSize = true;
        _stylePanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _stylePanel.Dock = DockStyle.Fill;
        _stylePanel.Location = new Point(113, 142);
        _stylePanel.Margin = new Padding(0);
        _stylePanel.Name = "_stylePanel";
        _stylePanel.RowCount = 1;
        _stylePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _stylePanel.Size = new Size(413, 100);
        _stylePanel.TabIndex = 10;
        // 
        // _boldCheck
        // 
        _boldCheck.Location = new Point(3, 3);
        _boldCheck.Name = "_boldCheck";
        _boldCheck.Properties.Caption = "Bold";
        _boldCheck.AutoSize = true;
        _boldCheck.TabIndex = 0;
        // 
        // _italicCheck
        // 
        _italicCheck.Location = new Point(106, 3);
        _italicCheck.Name = "_italicCheck";
        _italicCheck.Properties.Caption = "Italic";
        _italicCheck.AutoSize = true;
        _italicCheck.TabIndex = 1;
        // 
        // _underlineCheck
        // 
        _underlineCheck.Location = new Point(209, 3);
        _underlineCheck.Name = "_underlineCheck";
        _underlineCheck.Properties.Caption = "Underline";
        _underlineCheck.AutoSize = true;
        _underlineCheck.TabIndex = 2;
        // 
        // _strikeoutCheck
        // 
        _strikeoutCheck.Location = new Point(312, 3);
        _strikeoutCheck.Name = "_strikeoutCheck";
        _strikeoutCheck.Properties.Caption = "Strikeout";
        _strikeoutCheck.AutoSize = true;
        _strikeoutCheck.TabIndex = 3;
        // 
        // label8
        // 
        label8.AutoSize = true;
        label8.Dock = DockStyle.Left;
        label8.Location = new Point(15, 268);
        label8.Name = "label8";
        label8.Padding = new Padding(0, 4, 0, 4);
        label8.Size = new Size(61, 26);
        label8.TabIndex = 12;
        label8.Text = "Text Color:";
        label8.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // label10
        // 
        label10.AutoSize = true;
        label10.Dock = DockStyle.Left;
        label10.Location = new Point(15, 320);
        label10.Name = "label10";
        label10.Padding = new Padding(0, 4, 0, 4);
        label10.Size = new Size(95, 108);
        label10.TabIndex = 15;
        label10.Text = "Background Color:";
        label10.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _scopeTypeCombo
        // 
        _scopeTypeCombo.Dock = DockStyle.Top;
        _scopeTypeCombo.Location = new Point(116, 15);
        _scopeTypeCombo.Name = "_scopeTypeCombo";
        _scopeTypeCombo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _scopeTypeCombo.Size = new Size(407, 20);
        _scopeTypeCombo.TabIndex = 1;
        _scopeTypeCombo.EditValueChanged += ScopeTypeCombo_EditValueChanged;
        // 
        // _scopeKeyCombo
        // 
        _scopeKeyCombo.Dock = DockStyle.Top;
        _scopeKeyCombo.Location = new Point(116, 41);
        _scopeKeyCombo.Name = "_scopeKeyCombo";
        _scopeKeyCombo.Size = new Size(407, 20);
        _scopeKeyCombo.TabIndex = 3;
        // 
        // _overrideFontCheck
        // 
        _overrideFontCheck.Dock = DockStyle.Top;
        _overrideFontCheck.Location = new Point(15, 67);
        _overrideFontCheck.Name = "_overrideFontCheck";
        _overrideFontCheck.Properties.Caption = "Override font";
        _overrideFontCheck.Size = new Size(508, 20);
        _overrideFontCheck.TabIndex = 4;
        _overrideFontCheck.CheckedChanged += OverrideFontCheck_CheckedChanged;
        // 
        // _fontFamilyCombo
        // 
        _fontFamilyCombo.Dock = DockStyle.Top;
        _fontFamilyCombo.Location = new Point(116, 93);
        _fontFamilyCombo.Name = "_fontFamilyCombo";
        _fontFamilyCombo.Size = new Size(407, 20);
        _fontFamilyCombo.TabIndex = 6;
        // 
        // _fontSizeEdit
        // 
        _fontSizeEdit.Dock = DockStyle.Top;
        _fontSizeEdit.EditValue = new decimal(new int[] { 10, 0, 0, 0 });
        _fontSizeEdit.Location = new Point(116, 119);
        _fontSizeEdit.Name = "_fontSizeEdit";
        _fontSizeEdit.Properties.MaxValue = new decimal(new int[] { 72, 0, 0, 0 });
        _fontSizeEdit.Properties.MinValue = new decimal(new int[] { 6, 0, 0, 0 });
        _fontSizeEdit.Size = new Size(407, 20);
        _fontSizeEdit.TabIndex = 8;
        // 
        // _overrideForeColorCheck
        // 
        _overrideForeColorCheck.Dock = DockStyle.Top;
        _overrideForeColorCheck.Location = new Point(15, 245);
        _overrideForeColorCheck.Name = "_overrideForeColorCheck";
        _overrideForeColorCheck.Properties.Caption = "Override text color";
        _overrideForeColorCheck.Size = new Size(508, 20);
        _overrideForeColorCheck.TabIndex = 11;
        _overrideForeColorCheck.CheckedChanged += OverrideForeColorCheck_CheckedChanged;
        // 
        // _foreColorEdit
        // 
        _foreColorEdit.Dock = DockStyle.Top;
        _foreColorEdit.EditValue = Color.Black;
        _foreColorEdit.Location = new Point(116, 271);
        _foreColorEdit.Name = "_foreColorEdit";
        _foreColorEdit.Size = new Size(407, 20);
        _foreColorEdit.TabIndex = 13;
        // 
        // _overrideBackColorCheck
        // 
        _overrideBackColorCheck.Dock = DockStyle.Top;
        _overrideBackColorCheck.Location = new Point(15, 297);
        _overrideBackColorCheck.Name = "_overrideBackColorCheck";
        _overrideBackColorCheck.Properties.Caption = "Override background color";
        _overrideBackColorCheck.Size = new Size(508, 20);
        _overrideBackColorCheck.TabIndex = 14;
        _overrideBackColorCheck.CheckedChanged += OverrideBackColorCheck_CheckedChanged;
        // 
        // _backColorEdit
        // 
        _backColorEdit.Dock = DockStyle.Top;
        _backColorEdit.EditValue = Color.White;
        _backColorEdit.Location = new Point(116, 323);
        _backColorEdit.Name = "_backColorEdit";
        _backColorEdit.Size = new Size(407, 20);
        _backColorEdit.TabIndex = 16;
        // 
        // _contentPanel
        //
        _contentPanel.RowCount = 10;
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(label1, 0, 0);
        _contentPanel.Controls.Add(_scopeTypeCombo, 1, 0);
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(label2, 0, 1);
        _contentPanel.Controls.Add(_scopeKeyCombo, 1, 1);
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(_overrideFontCheck, 0, 2);
        _contentPanel.SetColumnSpan(_overrideFontCheck, 2);
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(label4, 0, 3);
        _contentPanel.Controls.Add(_fontFamilyCombo, 1, 3);
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(label5, 0, 4);
        _contentPanel.Controls.Add(_fontSizeEdit, 1, 4);
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(label6, 0, 5);
        _contentPanel.Controls.Add(_stylePanel, 1, 5);
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(_overrideForeColorCheck, 0, 6);
        _contentPanel.SetColumnSpan(_overrideForeColorCheck, 2);
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(label8, 0, 7);
        _contentPanel.Controls.Add(_foreColorEdit, 1, 7);
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(_overrideBackColorCheck, 0, 8);
        _contentPanel.SetColumnSpan(_overrideBackColorCheck, 2);
        _contentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentPanel.Controls.Add(label10, 0, 9);
        _contentPanel.Controls.Add(_backColorEdit, 1, 9);
        //
        // AppearanceRuleEditForm
        // 
        ClientSize = new Size(538, 488);
        Name = "AppearanceRuleEditForm";
        _stylePanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_boldCheck.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_italicCheck.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_underlineCheck.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_strikeoutCheck.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_scopeTypeCombo.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_scopeKeyCombo.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_overrideFontCheck.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_fontFamilyCombo.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_fontSizeEdit.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_overrideForeColorCheck.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_foreColorEdit.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_overrideBackColorCheck.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_backColorEdit.Properties).EndInit();
        _contentPanel.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private System.Windows.Forms.Label label1;
    private System.Windows.Forms.Label label2;
    private System.Windows.Forms.Label label4;
    private System.Windows.Forms.Label label5;
    private System.Windows.Forms.Label label6;
    private System.Windows.Forms.TableLayoutPanel _stylePanel;
    private System.Windows.Forms.Label label8;
    private System.Windows.Forms.Label label10;
}
