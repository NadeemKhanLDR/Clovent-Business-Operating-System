using System.Drawing;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Clovent.Catalog.Application.Variants.Dtos;
using Clovent.Desktop.Authorization;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Forms.Restaurant.MenuItems;
using Clovent.Desktop.Restaurant.Orders;
using Clovent.Desktop.Sessions;
using Clovent.Desktop.Startup;
using Clovent.Identity.Application.Authorization;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Orders;

public sealed class PosCustomerAndTenderLayoutTests
{
    [Theory]
    [InlineData(1100)]
    [InlineData(1536)]
    public void PosLayoutKeepsMenuCustomerAndTenderControlsInTheirRows(int width)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            PosSettingsStore.SetTestingOverrides(Path.Combine(Path.GetTempPath(), $"cbos-pos-layout-{Guid.NewGuid():N}.json"));
            try
            {
                VerifyLayout(width);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                PosSettingsStore.ResetTestingOverrides();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private static void VerifyLayout(int width)
    {
        var services = new ServiceCollection();
        services.AddScoped<IMediator>(provider => new Mediator(provider));
        services.AddSingleton<IFeatureAuthorizationPolicy>(new DenyFeaturePolicy());
        using var provider = services.BuildServiceProvider();
        var scopes = provider.GetRequiredService<IServiceScopeFactory>();
        using var form = new RestaurantPosForm(
            scopes, new CurrentSession(), new MenuItemsChangeNotifier(),
            new ManagerAuthorizationService(scopes), new SplashScreenService());
        form.ClientSize = new Size(width, 900);
        const BindingFlags instanceFields = BindingFlags.Instance | BindingFlags.NonPublic;
        form.PerformLayout();

        var rows = (TableLayoutPanel)typeof(RestaurantPosForm).GetField("_tlpRightRows", instanceFields)!.GetValue(form)!;
        var context = Assert.IsAssignableFrom<Control>(rows.GetControlFromPosition(0, 0));
        var contextTable = Assert.IsType<TableLayoutPanel>(Assert.Single(context.Controls));
        var customerRow = Assert.IsType<TableLayoutPanel>(contextTable.GetControlFromPosition(0, 0));
        var picker = Assert.IsAssignableFrom<Control>(customerRow.GetControlFromPosition(0, 0));
        var newCustomer = Assert.IsAssignableFrom<Control>(customerRow.GetControlFromPosition(1, 0));
        Assert.Equal(context.ClientRectangle, contextTable.Bounds);
        Assert.True(contextTable.ClientRectangle.Contains(customerRow.Bounds));
        Assert.True(customerRow.DisplayRectangle.Contains(picker.Bounds));
        Assert.True(customerRow.DisplayRectangle.Contains(newCustomer.Bounds));
        Assert.Equal(picker.Top, newCustomer.Top);
        Assert.Equal(picker.Bottom, newCustomer.Bottom);
        Assert.True(picker.Right < newCustomer.Left);

        var methodRow = Assert.IsType<TableLayoutPanel>(rows.GetControlFromPosition(0, 4));
        var tenderRow = Assert.IsType<TableLayoutPanel>(rows.GetControlFromPosition(0, 5));
        var keypadRow = Assert.IsAssignableFrom<Control>(rows.GetControlFromPosition(0, 6));
        var amount = Assert.IsAssignableFrom<Control>(tenderRow.GetControlFromPosition(1, 0));
        var exact = Assert.IsAssignableFrom<Control>(tenderRow.GetControlFromPosition(2, 0));
        var change = Assert.IsAssignableFrom<Control>(tenderRow.GetControlFromPosition(4, 0));
        Assert.True(tenderRow.Top + amount.Top > methodRow.Bottom);
        Assert.True(tenderRow.Top + amount.Bottom < keypadRow.Top);
        Assert.True(tenderRow.DisplayRectangle.Contains(amount.Bounds));
        Assert.True(amount.Right < exact.Left);
        Assert.True(exact.Right < change.Left);
        Assert.True(amount.Width > change.Width);
        VerifyMenuCards(form, instanceFields);
    }

    private static void VerifyMenuCards(RestaurantPosForm form, BindingFlags instanceFields)
    {
        var formType = typeof(RestaurantPosForm);
        var buildTile = formType.GetMethod("BuildProductTile", instanceFields)!;
        var productId = Guid.NewGuid();
        var variant = new ProductVariantDto(Guid.NewGuid(), productId, "Meal", "MEAL", Guid.NewGuid(),
            "Active", 0, DateTimeOffset.UtcNow);

        using var placeholderTile = Assert.IsAssignableFrom<Control>(buildTile.Invoke(form, new object[] { new[] { variant } }));
        var placeholderLayout = ArrangeCard(placeholderTile);
        var initial = Assert.IsType<Label>(placeholderLayout.GetControlFromPosition(0, 0));
        Assert.Equal(ContentAlignment.MiddleCenter, initial.TextAlign);
        Assert.Equal("M", initial.Text);

        using var image = new Bitmap(100, 100);
        var tileImages = (Dictionary<Guid, Image>)formType.GetField("_tileImagesByProductId", instanceFields)!.GetValue(form)!;
        tileImages.Add(productId, image);
        try
        {
            var full = variant with { ProductVariantId = Guid.NewGuid(), Name = "Meal | Full" };
            using var photoTile = Assert.IsAssignableFrom<Control>(buildTile.Invoke(form, new object[] { new[] { variant, full } }));
            var photoLayout = ArrangeCard(photoTile);
            var photo = Assert.IsType<PictureBox>(photoLayout.GetControlFromPosition(0, 0));
            var portions = Assert.IsType<TableLayoutPanel>(photoLayout.GetControlFromPosition(0, 2));
            Assert.Equal(PictureBoxSizeMode.Zoom, photo.SizeMode);
            Assert.Equal(initial.BackColor, photo.BackColor);
            Assert.Equal(2, portions.Controls.Count);
            Assert.True(photo.Height > portions.Height);
        }
        finally
        {
            tileImages.Remove(productId);
        }

        var quickOrders = Assert.IsType<DevExpress.XtraEditors.SimpleButton>(
            formType.GetField("_quickOrdersToggle", instanceFields)!.GetValue(form));
        Assert.Equal("Quick Orders ▸", quickOrders.Text);
        Assert.True(quickOrders.ImageOptions.HasSvgImage || quickOrders.ImageOptions.Image is not null);
        Assert.Equal(DevExpress.XtraEditors.ImageAlignToText.LeftCenter, quickOrders.ImageOptions.ImageToTextAlignment);
    }

    private static TableLayoutPanel ArrangeCard(Control tile)
    {
        tile.Size = new Size(240, 210);
        tile.PerformLayout();
        var layout = Assert.IsType<TableLayoutPanel>(Assert.Single(tile.Controls));
        layout.PerformLayout();
        Assert.Equal(SizeType.AutoSize, layout.RowStyles[1].SizeType);
        return layout;
    }

    private sealed class DenyFeaturePolicy : IFeatureAuthorizationPolicy
    {
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken)
            => Task.FromResult(false);
    }
}
