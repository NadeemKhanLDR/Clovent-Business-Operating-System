using System.ComponentModel;
using System.ComponentModel.Design;
using Clovent.Desktop.Identity.Users;
using DevExpress.XtraEditors;
using Xunit;

namespace Clovent.Desktop.Tests;

[CollectionDefinition(nameof(WinFormsDesignTime), DisableParallelization = true)]
public sealed class WinFormsDesignTime;

[Collection(nameof(WinFormsDesignTime))]
public sealed class PinPromptFormLayoutTests
{
    [Fact]
    public void DesignerConstructor_ShowsBothMaskedPinFieldsAndDialogButtons()
    {
        var previousContext = LicenseManager.CurrentContext;
        try
        {
            LicenseManager.CurrentContext = new DesigntimeLicenseContext();
            using var dialog = (PinPromptForm)Activator.CreateInstance(typeof(PinPromptForm))!;

            var content = Assert.IsType<TableLayoutPanel>(dialog.Controls["_contentPanel"]);
            Assert.Equal("Set PIN", dialog.Text);
            Assert.Equal(2, content.RowCount);
            Assert.Equal(4, content.Controls.Count);
            Assert.Equal("New PIN:", content.GetControlFromPosition(0, 0)?.Text);
            Assert.Equal("Confirm PIN:", content.GetControlFromPosition(0, 1)?.Text);

            var newPin = Assert.IsType<TextEdit>(content.GetControlFromPosition(1, 0));
            var confirmation = Assert.IsType<TextEdit>(content.GetControlFromPosition(1, 1));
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
    public void RuntimeConstructor_KeepsCallerTitleAndPinFields()
    {
        using var dialog = new PinPromptForm("Set PIN - test user");

        var content = Assert.IsType<TableLayoutPanel>(dialog.Controls["_contentPanel"]);
        Assert.Equal("Set PIN - test user", dialog.Text);
        Assert.Equal(4, content.Controls.Count);
        Assert.Empty(dialog.NewPin);
    }
}
