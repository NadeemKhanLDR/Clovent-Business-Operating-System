using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.MasterData;
using DevExpress.Images;
using DevExpress.XtraEditors;
using Xunit;

namespace Clovent.Desktop.Tests.Navigation;

public sealed class BackOfficeButtonIconTests
{
    [Fact]
    public void BackOfficeTree_AddsActionAndFallbackIconsAndPreservesExistingArtwork()
    {
        using var root = new PanelControl();
        using var nested = new PanelControl();
        root.Controls.Add(nested);

        var add = new SimpleButton { Text = "+ New Product" };
        var custom = new SimpleButton { Text = "Manage Listing" };
        var save = new SimpleButton { Text = "Save" };
        var existing = ImageResourceCache.Default.GetSvgImage(DesktopIcons.Edit);
        Assert.NotNull(existing);
        save.ImageOptions.SvgImage = existing;
        nested.Controls.AddRange([add, custom, save]);

        DesktopIcons.ApplyMissingToTree(root);

        Assert.Same(ImageResourceCache.Default.GetSvgImage(DesktopIcons.Add), add.ImageOptions.SvgImage);
        Assert.Same(ImageResourceCache.Default.GetSvgImage(DesktopIcons.Operations), custom.ImageOptions.SvgImage);
        Assert.Same(existing, save.ImageOptions.SvgImage);

        var cancel = new SimpleButton { Text = "Cancel" };
        using var latePanel = new PanelControl();
        latePanel.Controls.Add(cancel);
        nested.Controls.Add(latePanel);
        Assert.Same(ImageResourceCache.Default.GetSvgImage(DesktopIcons.CancelIcon), cancel.ImageOptions.SvgImage);
        Assert.Equal("Cancel", cancel.Text);
    }

    [Fact]
    public void SharedEditForm_DesignerIncludesAcceptAndCancelIcons()
    {
        using var form = new MasterDataEditFormBase();

        Assert.True(Assert.IsType<SimpleButton>(form.AcceptButton).ImageOptions.HasSvgImage);
        Assert.True(Assert.IsType<SimpleButton>(form.CancelButton).ImageOptions.HasSvgImage);
    }
}
