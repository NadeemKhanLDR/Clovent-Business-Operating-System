using System.ComponentModel;
using System.ComponentModel.Design;
using Clovent.Desktop.Forms.Identity.Users;
using DevExpress.XtraEditors;
using Xunit;

namespace Clovent.Desktop.Tests;

[CollectionDefinition(nameof(WinFormsDesignTime), DisableParallelization = true)]
public sealed class WinFormsDesignTime;

[Collection(nameof(WinFormsDesignTime))]
public sealed class UserEditFormTests
{
    [Fact]
    public void DesignerConstructor_ShowsBothMaskedPinFieldsAndDialogButtons()
    {
        var previousContext = LicenseManager.CurrentContext;
        try
        {
            LicenseManager.CurrentContext = new DesigntimeLicenseContext();
            using var dialog = (UserEditForm)Activator.CreateInstance(typeof(UserEditForm))!;

            var content = Assert.IsType<TableLayoutPanel>(dialog.Controls["_contentPanel"]);
            Assert.Equal(9, content.RowCount);
            Assert.Equal("New PIN:", content.GetControlFromPosition(0, 6)?.Text);
            Assert.Equal("Confirm PIN:", content.GetControlFromPosition(0, 7)?.Text);
            var newPin = Assert.IsType<TextEdit>(content.GetControlFromPosition(1, 6));
            var confirmation = Assert.IsType<TextEdit>(content.GetControlFromPosition(1, 7));
            Assert.Equal('*', newPin.Properties.PasswordChar);
            Assert.Equal('*', confirmation.Properties.PasswordChar);
            Assert.True(newPin.TabIndex < confirmation.TabIndex);
            Assert.NotNull(dialog.AcceptButton);
            Assert.NotNull(dialog.CancelButton);
        }
        finally
        {
            LicenseManager.CurrentContext = previousContext;
        }
    }

    [Fact]
    public void PinRowsAlignAndToggleTogether()
    {
        using var dialog = new UserEditForm("New User", true);
        dialog.ConfigureAccess("PendingActivation", true, true, true);
        var content = Assert.IsType<TableLayoutPanel>(dialog.Controls["_contentPanel"]);
        typeof(UserEditForm).GetMethod("ApplyUserLayout", System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic)!.Invoke(dialog, null);
        Assert.Empty(dialog.NewPin);
        dialog.ClientSize = new System.Drawing.Size(960, 1100);
        dialog.PerformLayout();
        content.PerformLayout();
        var first = Assert.IsType<TextEdit>(content.GetControlFromPosition(1, 6));
        var second = Assert.IsType<TextEdit>(content.GetControlFromPosition(1, 7));
        Assert.True(first.Bottom < second.Top);
        Assert.Equal(first.Left, second.Left);
        Assert.Equal(first.Width, second.Width);
        foreach (var row in new[] { 6, 7 })
        {
            var label = content.GetControlFromPosition(0, row)!;
            var editor = content.GetControlFromPosition(1, row)!;
            Assert.InRange(Math.Abs(label.Top + label.Bottom - editor.Top - editor.Bottom), 0, 2);
        }

        var toggle = Assert.IsType<SimpleButton>(content.Controls.Find("_visibilityButton", true).Single());
        // PerformClick skips controls on a hidden form.
        var click = typeof(Control).GetMethod("OnClick",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        first.Text = "0123";
        second.Text = "0124";
        click.Invoke(toggle, [EventArgs.Empty]);
        Assert.Equal('\0', first.Properties.PasswordChar);
        Assert.Equal('\0', second.Properties.PasswordChar);
        click.Invoke(toggle, [EventArgs.Empty]);
        Assert.Equal('*', first.Properties.PasswordChar);
        Assert.Equal('*', second.Properties.PasswordChar);
        Assert.Equal("0123", dialog.NewPin);
        Assert.Equal("0124", second.Text);
    }

    [Theory]
    [InlineData("PendingActivation", true, false, true)]
    [InlineData("Inactive", true, false, true)]
    [InlineData("Active", false, true, true)]
    [InlineData("Locked", true, true, false)]
    [InlineData("Active", true, false, false)]
    [InlineData("Inactive", false, true, false)]
    public void StatusRequiresPermission(string status, bool activate, bool deactivate, bool enabled)
    {
        using var form = new UserEditForm("User", status == "PendingActivation");
        form.ConfigureAccess(status, false, activate, deactivate);
        var active = Assert.IsType<CheckBox>(form.Controls.Find("_active", true).Single());
        Assert.Equal(enabled, active.Enabled);
        Assert.Equal(status == "Active", active.Checked);
        Assert.Null(form.ActiveChange);
        active.Checked = !active.Checked;
        Assert.Equal(enabled ? active.Checked : (bool?)null, form.ActiveChange);
        Assert.False(form.Controls.Find("_newPinEdit", true).Single().Enabled);
    }

    [Fact]
    public void BlankPreservesPinAndClearDiscardsReplacement()
    {
        using var form = new UserEditForm("Edit User", false, "test@example.org", "test", "Test");
        form.ConfigureAccess("Active", true, true, true);
        bool Valid() => (bool)typeof(UserEditForm).GetMethod("ValidateFields",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(form, [null])!;
        Assert.True(Valid());
        Assert.False(form.ClearPin);
        var first = form.Controls.Find("_newPinEdit", true).Single();
        var second = form.Controls.Find("_confirmPinEdit", true).Single();
        first.Text = "0284";
        Assert.False(Valid());
        second.Text = first.Text;
        Assert.True(Valid());
        first.Text = second.Text = "1111";
        Assert.False(Valid());
        Assert.IsType<CheckBox>(form.Controls.Find("_clearPin", true).Single()).Checked = true;
        Assert.True(form.ClearPin);
        Assert.Empty(form.NewPin);
        Assert.True(Valid());
    }
}
