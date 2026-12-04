using Clovent.Desktop.Forms.Shell;
using Clovent.Desktop.Navigation;
using Clovent.Desktop.Notifications;
using Clovent.Desktop.Sessions;
using Clovent.Desktop.Shell;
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
    public void DesignerConstructor_ProvidesFixedShellWithoutRuntimePages()
    {
        using var form = (MainForm)Activator.CreateInstance(typeof(MainForm), nonPublic: true)!;

        Assert.Equal("Clovent Business Operating System", form.Text);
        Assert.Equal(new Size(1366, 800), form.Size);
        Assert.Equal(new Size(1024, 640), form.MinimumSize);
        Assert.Same(form, form.Ribbon.Parent);
        Assert.Same(form, form.StatusBar.Parent);
        Assert.Empty(form.Ribbon.Pages);
        Assert.Equal(new[] { "Not signed in", "○ Not Punched In", "Ready" }, StatusCaptions(form));
    }

    [Fact]
    public void RuntimeConstructor_PopulatesNavigationAndAccountsForTheSession()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var session = new CurrentSession();
        session.SignIn(Guid.NewGuid(), Guid.NewGuid(), "QA Cashier");

        using var form = new MainForm(
            new TestThemeService(),
            new NavigationService(services, NullLogger<NavigationService>.Instance),
            services.GetRequiredService<IServiceScopeFactory>(),
            session,
            new NotificationService(),
            new RecentItemsService(),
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
        Assert.Equal(new[] { "Signed in as QA Cashier", "○ Not Punched In", "Ready" }, StatusCaptions(form));
    }

    private static IEnumerable<string> StatusCaptions(MainForm form) =>
        form.StatusBar.ItemLinks.Cast<BarItemLink>().Select(link => link.Item.Caption);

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
