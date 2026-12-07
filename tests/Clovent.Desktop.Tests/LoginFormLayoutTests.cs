using Clovent.Desktop.Forms.Identity;
using DevExpress.XtraEditors;
using Xunit;

namespace Clovent.Desktop.Tests;

[Collection(nameof(WinFormsDesignTime))]
public sealed class LoginFormLayoutTests
{
    [Theory]
    [InlineData("cardPos", 13, 148, 136)]
    [InlineData("cardBackOffice", 32, 45, 74)]
    public void ModuleCard_HasAccentBackgroundBeforeAnyPointerInput(string name, int red, int green, int blue)
    {
        using var form = new LoginForm();

        var card = Assert.IsType<PanelControl>(Assert.Single(form.Controls.Find(name, searchAllChildren: true)));
        Assert.True(card.Appearance.Options.UseBackColor);
        Assert.Equal(Color.FromArgb(red, green, blue), card.Appearance.BackColor);
        Assert.True(card.Enabled);
        Assert.True(card.TabStop);
    }
}
