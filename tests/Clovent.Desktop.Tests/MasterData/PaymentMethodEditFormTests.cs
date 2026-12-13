using System.Windows.Forms;
using Clovent.Desktop.Forms.Restaurant.Setup;
using DevExpress.XtraEditors;
using Xunit;

namespace Clovent.Desktop.Tests.MasterData;

public sealed class PaymentMethodEditFormTests
{
    [Theory]
    [InlineData("New Payment Method", null)]
    [InlineData("Edit Payment Method", "Test Voucher")]
    public void BothModesUseTheSameNameEditorAndSaveAction(string title, string? name)
    {
        using var form = new PaymentMethodEditForm(title, name);
        var fields = Assert.IsType<TableLayoutPanel>(form.Controls["_contentPanel"]);
        var editor = Assert.IsType<TextEdit>(fields.GetControlFromPosition(1, 0));

        Assert.Equal(name ?? string.Empty, editor.Text);
        Assert.False(editor.Properties.ReadOnly);
        Assert.Equal("Save", Assert.IsType<SimpleButton>(form.AcceptButton).Text);
        Assert.Equal(DialogResult.Cancel, form.CancelButton!.DialogResult);

        editor.Text = "  Test Wallet  ";
        Assert.Equal("Test Wallet", form.NameValue);
    }
}
