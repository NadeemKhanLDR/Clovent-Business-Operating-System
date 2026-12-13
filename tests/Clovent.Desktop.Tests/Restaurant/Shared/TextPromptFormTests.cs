using System;
using System.Drawing;
using System.Windows.Forms;
using Clovent.Desktop.Restaurant.Shared;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Shared;

public class TextPromptFormTests
{
    private static T GetField<T>(object target, string fieldName) where T : class
    {
        var type = target.GetType();
        while (type != null)
        {
            var field = type.GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (field != null)
            {
                return (T)field.GetValue(target)!;
            }
            type = type.BaseType;
        }
        throw new InvalidOperationException($"Field {fieldName} not found on {target.GetType()}");
    }

    private static void RaiseLoad(Form form)
    {
        var method = typeof(Form).GetMethod("OnLoad",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        method.Invoke(form, [EventArgs.Empty]);
        form.PerformLayout();
    }

    private static bool InvokeValidateFields(object form, out string error)
    {
        var method = form.GetType().GetMethod("ValidateFields", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (method == null)
        {
            throw new InvalidOperationException("ValidateFields method not found");
        }
        var args = new object[] { "" };
        var result = (bool)method.Invoke(form, args)!;
        error = (string)args[0];
        return result;
    }

    [Fact]
    public void VoidReason_EmptyInput_IsRejected()
    {
        using var form = new TextPromptForm("Void Order", "Reason:", required: true);
        RaiseLoad(form);

        var textEdit = GetField<DevExpress.XtraEditors.MemoEdit>(form, "_textEdit");
        textEdit.Text = "   "; // whitespace

        var success = InvokeValidateFields(form, out var error);
        Assert.False(success);
        Assert.Equal("This field is required.", error);
        Assert.Null(form.Value);
    }

    [Fact]
    public void VoidReason_ValidInput_IsAccepted()
    {
        using var form = new TextPromptForm("Void Order", "Reason:", required: true);
        RaiseLoad(form);

        var textEdit = GetField<DevExpress.XtraEditors.MemoEdit>(form, "_textEdit");
        textEdit.Text = "  Spilled drink  ";

        var success = InvokeValidateFields(form, out var error);
        Assert.True(success);
        Assert.Empty(error);
        Assert.Equal("Spilled drink", form.Value);
    }

    [Fact]
    public void Form_LayoutAndButtons_AreConfiguredCorrectly()
    {
        using var form = new TextPromptForm("Void Order", "Reason:", required: true);
        RaiseLoad(form);

        var textEdit = GetField<DevExpress.XtraEditors.MemoEdit>(form, "_textEdit");
        var okButton = GetField<DevExpress.XtraEditors.SimpleButton>(form, "_okButton");
        var cancelButton = GetField<DevExpress.XtraEditors.SimpleButton>(form, "_cancelButton");

        // Verify button text
        Assert.Equal("Confirm", okButton.Text);
        Assert.Equal("Cancel", cancelButton.Text);

        // Verify layout styles
        Assert.Equal(DockStyle.Fill, textEdit.Dock);
        Assert.Equal(FormBorderStyle.FixedDialog, form.FormBorderStyle);
        Assert.False(form.MaximizeBox);
        Assert.False(form.MinimizeBox);

        // Verify sizing bounds
        Assert.True(form.Width > 0);
        Assert.True(form.Height > 0);
        Assert.True(form.MaximumSize.Width <= 600);
        Assert.True(form.MaximumSize.Height <= 250);

        // Verify controls fit within form bounds
        var clientW = form.ClientSize.Width;
        var clientH = form.ClientSize.Height;

        Assert.True(textEdit.Right <= clientW);
        Assert.True(okButton.Right <= clientW);
        Assert.True(cancelButton.Right <= clientW);
    }

    [Theory]
    [InlineData("Reason for cancellation:", 9F)]
    [InlineData("Reason for cancellation:", 22.5F)]
    [InlineData("Enter completed Order Number to refund:", 22.5F)]
    public void Form_LabelEditorAndButtonsFitWithoutOverlap(string labelText, float fontSize)
    {
        using var form = new TextPromptForm("Cancel Order", labelText, "Customer cancelled", required: true);
        using var font = new Font(form.Font.FontFamily, fontSize);
        form.Font = font;

        form.Show();
        form.PerformLayout();

        var content = GetField<TableLayoutPanel>(form, "_contentPanel");
        var buttons = GetField<FlowLayoutPanel>(form, "_buttonPanel");
        var label = GetField<Label>(form, "label1");
        var editor = GetField<DevExpress.XtraEditors.MemoEdit>(form, "_textEdit");
        var okButton = GetField<DevExpress.XtraEditors.SimpleButton>(form, "_okButton");
        var cancelButton = GetField<DevExpress.XtraEditors.SimpleButton>(form, "_cancelButton");

        Assert.Equal(label.Left, editor.Left);
        Assert.True(label.Bottom < editor.Top, $"Label {label.Bounds} should sit above editor {editor.Bounds}.");
        Assert.True(label.Width >= label.GetPreferredSize(Size.Empty).Width);
        Assert.True(content.ClientRectangle.Contains(label.Bounds));
        Assert.True(content.ClientRectangle.Contains(editor.Bounds));
        Assert.True(content.Top + editor.Bottom < buttons.Top,
            $"Content {content.Bounds}, editor {editor.Bounds}, buttons {buttons.Bounds}.");
        Assert.True(buttons.ClientRectangle.Contains(okButton.Bounds));
        Assert.True(buttons.ClientRectangle.Contains(cancelButton.Bounds));
        Assert.Equal("Customer cancelled", form.Value);
    }
}
