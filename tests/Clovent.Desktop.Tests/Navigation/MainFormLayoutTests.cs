using Clovent.Desktop.Forms.Shell;
using Clovent.Desktop.Navigation;
using Clovent.Desktop.Notifications;
using Clovent.Desktop.Sessions;
using Clovent.Desktop.Shared.Shell;
using Clovent.Desktop.Startup;
using Clovent.Desktop.Theming;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Clovent.Desktop.Tests.Navigation;

public sealed class MainFormLayoutTests
{
    [Fact]
    public void DesignerConstructor_ShowsAllPagesAndRegisteredNavigationActions()
    {
        using var form = (MainForm)Activator.CreateInstance(typeof(MainForm), nonPublic: true)!;

        Assert.Equal("Clovent Business Operating System", form.Text);
        Assert.True(form.ClientSize.Width >= form.MinimumSize.Width);
        Assert.True(form.ClientSize.Height >= form.MinimumSize.Height);
        Assert.Equal(new Size(1024, 640), form.MinimumSize);
        Assert.Same(form, form.Ribbon.Parent);
        Assert.Same(form, form.StatusBar.Parent);
        var pages = form.Ribbon.Pages.Cast<RibbonPage>().ToArray();
        Assert.Equal(
            NavigationPage.OrderedPages.Where(page => page != NavigationPage.Purchases),
            pages.Select(page => page.Text));

        Assert.All(pages, page => Assert.True(page.ImageOptions.HasSvgImage, page.Text));
        Assert.All(form.Ribbon.Items.Cast<BarItem>().Where(item => item.Tag is string),
            item => Assert.True(item.ImageOptions.HasSvgImage, item.Caption));
        string[] shellActions =
        [
            "Administrator", "Change Password", "Sign Out", "Punch In", "Recent Companies", "Recent Branches",
            "Notifications (0)", "Database Settings", "Registration & License", "System Diagnostics", "Backup & Restore",
            "Theme", "Language"
        ];
        Assert.All(shellActions, caption =>
        {
            var item = Assert.Single(form.Ribbon.Items.Cast<BarItem>(), item => item.Caption == caption);
            Assert.True(item.ImageOptions.HasSvgImage, caption);
        });
        var themeEdit = Assert.IsType<BarEditItem>(Assert.Single(form.Ribbon.Items.Cast<BarItem>(), item => item.Name == "_themeEditItem"));
        var languageEdit = Assert.IsType<BarEditItem>(Assert.Single(form.Ribbon.Items.Cast<BarItem>(), item => item.Name == "_languageEditItem"));
        Assert.True(themeEdit.EditWidth >= 150, $"Theme EditWidth ({themeEdit.EditWidth}) is too narrow for skin names.");
        Assert.True(languageEdit.EditWidth >= 170, $"Language EditWidth ({languageEdit.EditWidth}) is too narrow for 'English (United States)'.");

        var navigationButtons = (
            from page in pages
            from ribbonGroup in page.Groups.Cast<RibbonPageGroup>()
            from link in ribbonGroup.ItemLinks.Cast<BarItemLink>()
            where link.Item.Tag is string
            select (page.Text, ribbonGroup.Text, (string)link.Item.Tag, link.Item.Caption)).ToArray();
        Assert.Equal(
            NavigationRegistry.AllItems.Select(item => (item.RibbonPage, item.RibbonGroup, item.Key, item.Caption)),
            navigationButtons);
        Assert.Equal(new[] { "Recent Companies", "Recent Branches", "Not signed in", "○ Not Punched In", "Refresh", "Ready" }, StatusCaptions(form));
    }

    [Fact]
    public void RuntimeConstructor_PopulatesNavigationAndAccountsForTheSession()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var session = new CurrentSession();
        session.SignIn(Guid.NewGuid(), Guid.NewGuid(), "QA Cashier");
        var recentItems = new RecentItemsService();
        recentItems.RecordCompanySelected("QA Company");
        recentItems.RecordBranchSelected("QA Branch");

        using var form = new MainForm(
            new TestThemeService(),
            new NavigationService(services, NullLogger<NavigationService>.Instance),
            services.GetRequiredService<IServiceScopeFactory>(),
            session,
            new NotificationService(),
            recentItems,
            new SplashScreenService());

        var pages = form.Ribbon.Pages.Cast<RibbonPage>().ToArray();
        Assert.Equal(
            NavigationPage.OrderedPages.Where(page => page != NavigationPage.Purchases),
            pages.Select(page => page.Text));
        Assert.All(pages, page =>
        {
            Assert.True(page.ImageOptions.HasSvgImage, $"Ribbon page '{page.Text}' has no SVG image.");
            Assert.NotNull(page.ImageOptions.SvgImage);
            Assert.Equal(NavigationPage.PageIconSize, page.ImageOptions.SvgImageSize);
            Assert.Equal(4, page.ImageOptions.ImageToTextIndent);
        });
        Assert.Equal(NavigationPage.Masters, form.Ribbon.SelectedPage.Text);
        Assert.True(Assert.Single(form.Ribbon.Items.Cast<BarItem>(), item => item.Caption == "QA Company").ImageOptions.HasSvgImage);
        Assert.True(Assert.Single(form.Ribbon.Items.Cast<BarItem>(), item => item.Caption == "QA Branch").ImageOptions.HasSvgImage);
        Assert.All(form.Ribbon.Items.Cast<BarItem>().Where(item => item.Tag is string),
            item => Assert.Equal(BarItemVisibility.Never, item.Visibility));
        Assert.Equal(new[] { "Recent Companies", "Recent Branches", "Signed in as QA Cashier", "○ Not Punched In", "Ready" }, StatusCaptions(form));
        var refresh = Assert.Single(form.StatusBar.ItemLinks.Cast<BarItemLink>(), link => link.Item.Caption == "Refresh");
        Assert.Equal(BarItemVisibility.Never, refresh.Item.Visibility);

        using var document = new Panel();
        var print = new DevExpress.XtraEditors.SimpleButton { Text = "Print" };
        document.Controls.Add(print);
        form.ShowDocument("icon-check", "Icon check", () => document);
        Assert.True(print.ImageOptions.HasSvgImage);
    }

    private static IEnumerable<string> StatusCaptions(MainForm form) =>
        form.StatusBar.ItemLinks.Cast<BarItemLink>()
            .Where(link => link.Item.Visibility != BarItemVisibility.Never)
            .Select(link => link.Item.Caption);

    private sealed class TestThemeService : IThemeService
    {
        public string CurrentSkin { get; private set; } = "The Bezier";
        public IReadOnlyList<string> AvailableSkins { get; } = ["The Bezier"];
        public event EventHandler? SkinChanged;

        public void ApplySkin(string skinName)
        {
            CurrentSkin = skinName;
            SkinChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
