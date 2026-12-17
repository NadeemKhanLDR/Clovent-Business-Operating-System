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
using Clovent.Restaurant.Application.Orders.Dtos;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Orders;

[Collection("Workstation state overrides")]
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
                VerifyRuntimeLayout(width);
                VerifyDesignerLayout(width);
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

    private static void VerifyRuntimeLayout(int width)
    {
        var services = new ServiceCollection();
        services.AddScoped<IMediator>(provider => new Mediator(provider));
        services.AddSingleton<IFeatureAuthorizationPolicy>(new DenyFeaturePolicy());
        using var provider = services.BuildServiceProvider();
        var scopes = provider.GetRequiredService<IServiceScopeFactory>();
        using var form = new RestaurantPosForm(
            scopes, new CurrentSession(), new MenuItemsChangeNotifier(),
            new ManagerAuthorizationService(scopes), new SplashScreenService());
        VerifyLayout(form, width);
        VerifyFixedControls(form);
        VerifyMenuCards(form, BindingFlags.Instance | BindingFlags.NonPublic);
        VerifyScaledOrderActionsAndSelection(form);
        VerifyOrderHeaders(form);
        VerifyRestoredHeader(form);
    }

    private static void VerifyDesignerLayout(int width)
    {
        using var form = new RestaurantPosForm();
        VerifyLayout(form, width);
        VerifyFixedControls(form);

        var categories = Assert.IsType<FlowLayoutPanel>(Assert.Single(form.Controls.Find("_categoryButtonsPanel", true)));
        Assert.Empty(categories.Controls);
        using var category = (Control)typeof(RestaurantPosForm)
            .GetMethod("BuildCategoryCard", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(form, new object?[] { null, "All Menu", "", 12 })!;
        category.Scale(new SizeF(0.6f, 0.6f));
        Assert.True(category.Width >= 140 && category.Height >= 44);
        var cards = Assert.IsType<TableLayoutPanel>(Assert.Single(form.Controls.Find("_productTilesFlow", true)));
        Assert.Empty(cards.Controls);
        Assert.Null(Assert.IsType<DevExpress.XtraGrid.GridControl>(Assert.Single(form.Controls.Find("_lineGrid", true))).DataSource);
    }

    private static void VerifyFixedControls(RestaurantPosForm form)
    {
        var names = new[]
        {
            "_holdButton", "_recallButton", "_clearButton", "_recordButton", "_keypad0Button",
            "_keypad1Button", "_keypad2Button", "_keypad3Button", "_keypad4Button", "_keypad5Button",
            "_keypad6Button", "_keypad7Button", "_keypad8Button", "_keypad9Button",
            "_keypadDecimalButton", "_keypadBackspaceButton", "_keypadClearButton",
            "_lineGrid", "_customerPicker", "_newCustomerButton", "_newDeliveryButton"
        };
        foreach (var name in names)
        {
            var control = Assert.Single(form.Controls.Find(name, true));
            Assert.Same(control, typeof(RestaurantPosForm).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(form));
            Assert.NotNull(control.Parent);
            Assert.True(control.Width > 0 && control.Height > 0, name);
        }
    }

    private static void VerifyLayout(RestaurantPosForm form, int width)
    {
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
        VerifyOrderActionRow(form, rows);
    }

    private static void VerifyOrderActionRow(RestaurantPosForm form, TableLayoutPanel rows)
    {
        var cart = Assert.IsAssignableFrom<Control>(rows.GetControlFromPosition(0, 2));
        var actions = Assert.IsType<TableLayoutPanel>(Assert.Single(cart.Controls.Find("tlpCartActions", true)));
        var grid = Assert.Single(cart.Controls.Find("_lineGrid", false));
        var hold = Assert.Single(form.Controls.Find("_holdButton", true));
        var recall = Assert.Single(form.Controls.Find("_recallButton", true));
        var captions = new[] { "-", "+", "Qty", "Notes", "Price", "Void", "Delete" };
        var buttons = Enumerable.Range(0, captions.Length)
            .Select(column => Assert.IsType<DevExpress.XtraEditors.SimpleButton>(actions.GetControlFromPosition(column, 0)))
            .ToArray();

        Assert.Equal(captions, buttons.Select(button => button.Text));
        Assert.Equal(grid.Bottom, actions.Parent!.Top);
        Assert.Equal(cart.ClientSize.Height, actions.Parent.Bottom);
        Assert.True(cart.Height > actions.Parent.Height, $"Cart is {cart.Height}px and its actions row is {actions.Parent.Height}px on a {form.ClientSize} canvas.");
        Assert.All(buttons, button =>
        {
            Assert.True(button.Height >= Math.Max(hold.Height, recall.Height),
                $"{button.Text} is {button.Height}px in a {actions.Height}px row. Hold is {hold.Height}px and Recall is {recall.Height}px.");
            Assert.True(actions.ClientRectangle.Contains(button.Bounds), button.Text);
            Assert.Equal(buttons[0].Top, button.Top);
            Assert.Equal(buttons[0].Bottom, button.Bottom);
        });
        for (int i = 1; i < buttons.Length; i++)
        {
            Assert.Equal(buttons[0].Margin.Horizontal, buttons[i].Left - buttons[i - 1].Right);
        }
    }

    private static void VerifyScaledOrderActionsAndSelection(RestaurantPosForm form)
    {
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var formType = typeof(RestaurantPosForm);
        var rows = Assert.IsType<TableLayoutPanel>(formType.GetField("_tlpRightRows", fields)!.GetValue(form));
        var actions = Assert.IsType<TableLayoutPanel>(Assert.Single(form.Controls.Find("tlpCartActions", true)));
        var buttons = actions.Controls.Cast<Control>().ToArray();
        var scaleLayout = formType.GetMethod("ScaleLayoutMetrics", fields)!;

        form.TopLevel = false;
        form.WindowState = FormWindowState.Normal;
        VerifyAtScales(expectedEnabled: false);

        var orderId = Guid.NewGuid();
        var lineId = Guid.NewGuid();
        var order = new OrderDto(orderId, "Test order", null, "DineIn", "Open", null, Guid.NewGuid(),
            null, null, [lineId], [], [], [], DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null);
        formType.GetField("_currentOrder", fields)!.SetValue(form, order);
        var permissions = (Dictionary<string, bool>)formType.GetField("_permissions", fields)!.GetValue(form)!;
        permissions["editline"] = true;
        permissions["priceoverride"] = true;
        var refreshButtons = formType.GetMethod("UpdateButtonStates", fields)!;
        refreshButtons.Invoke(form, null);
        Assert.All(buttons, button => Assert.False(button.Enabled));

        var grid = Assert.IsType<DevExpress.XtraGrid.GridControl>(Assert.Single(form.Controls.Find("_lineGrid", true)));
        var view = Assert.IsType<DevExpress.XtraGrid.Views.Grid.GridView>(grid.MainView);
        var lineType = formType.GetNestedType("OrderLineRow", BindingFlags.NonPublic)!;
        var lines = Array.CreateInstance(lineType, 2);
        lines.SetValue(Activator.CreateInstance(lineType, lineId, "SKU", "Test item",
            1m, 10m, 10m, string.Empty, false, false), 0);
        lines.SetValue(Activator.CreateInstance(lineType, Guid.NewGuid(), "VOID", "Voided item",
            1m, 10m, 10m, string.Empty, true, false), 1);
        grid.DataSource = lines;
        grid.ForceInitialize();

        view.FocusedRowHandle = 1;
        Assert.All(buttons, button => Assert.False(button.Enabled));
        view.FocusedRowHandle = 0;
        VerifyAtScales(expectedEnabled: true);
        permissions["priceoverride"] = false;
        refreshButtons.Invoke(form, null);
        Assert.False(Assert.Single(buttons, button => button.Text == "Price").Enabled);
        Assert.All(buttons.Where(button => button.Text != "Price"), button => Assert.True(button.Enabled));

        void VerifyAtScales(bool expectedEnabled)
        {
            foreach (int dpi in new[] { 96, 240, 96 })
            {
                form.ClientSize = new Size(DesktopDpi.Scale(1100, dpi), DesktopDpi.Scale(760, dpi));
                scaleLayout.Invoke(form, [dpi]);
                form.PerformLayout();
                VerifyOrderActionRow(form, rows);
                Assert.Equal(DesktopDpi.Scale(40, dpi), actions.Parent!.Height);
                Assert.All(buttons, button => Assert.Equal(expectedEnabled, button.Enabled));
            }
        }
    }

    private static void VerifyRestoredHeader(RestaurantPosForm form)
    {
        var toolbar = Assert.IsType<TableLayoutPanel>(Assert.Single(form.Controls.Find("_headerTable", true)));
        var actions = Assert.IsType<TableLayoutPanel>(Assert.Single(toolbar.Controls.Find("_headerActions", false)));
        var scale = typeof(RestaurantPosForm).GetMethod("ScaleLayoutMetrics", BindingFlags.Instance | BindingFlags.NonPublic)!;
        form.MinimumSize = Size.Empty;
        foreach (int dpi in new[] { 96, 120, 144, 240 })
        {
            scale.Invoke(form, [dpi]);
            foreach (int width in new[] { 1536, 1050, 1536, 1050 })
            {
                form.ClientSize = new Size(DesktopDpi.Scale(width, dpi), DesktopDpi.Scale(705, dpi));
                form.PerformLayout();
                System.Windows.Forms.Application.DoEvents();
                if (width == 1050) Assert.Equal(1, toolbar.GetRow(actions));
                Assert.True(toolbar.ClientRectangle.Contains(actions.Bounds), $"{dpi} {width} {toolbar.ClientRectangle} {actions.Bounds} {toolbar.Parent!.Bounds} {((TableLayoutPanel)toolbar.Parent.Parent!).RowStyles[0].Height}");
                foreach (Control action in actions.Controls)
                {
                    Assert.True(action.Width > 0 && action.Height > 0 && actions.ClientRectangle.Contains(action.Bounds), $"{dpi} {width} {action.Name} {actions.ClientRectangle} {action.Bounds}");
                }
            }
        }
    }

    private static void VerifyOrderHeaders(RestaurantPosForm form)
    {
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(RestaurantPosForm);
        var toolbar = Assert.IsType<TableLayoutPanel>(Assert.Single(form.Controls.Find("_headerTable", true)));
        var main = Assert.IsType<TableLayoutPanel>(Assert.Single(form.Controls.Find("tlpMain", false)));
        var body = Assert.IsType<TableLayoutPanel>(main.GetControlFromPosition(0, 1));
        var search = Assert.Single(toolbar.Controls.Find("_productSearchEdit", false));
        var actions = Assert.IsType<TableLayoutPanel>(Assert.Single(toolbar.Controls.Find("_headerActions", false)));
        var cashier = Assert.IsType<DevExpress.XtraEditors.LabelControl>(Assert.Single(actions.Controls.Find("_cashierLabel", false)));
        var badge = Assert.IsType<DevExpress.XtraEditors.LabelControl>(Assert.Single(toolbar.Controls.Find("_orderStatusLabel", false)));
        var cancel = Assert.IsType<DevExpress.XtraEditors.SimpleButton>(Assert.Single(toolbar.Controls.Find("_cancelOrderButton", false)));
        var header = Assert.IsType<TableLayoutPanel>(Assert.Single(form.Controls.Find("pnlCartHeaderCombined", true)));
        var table = Assert.IsType<TablePickerEdit>(Assert.Single(header.Controls.Find("_tablePicker", false)));
        var number = Assert.IsType<DevExpress.XtraEditors.LabelControl>(Assert.Single(header.Controls.Find("_lblCartOrderNo", false)));
        var items = Assert.IsType<DevExpress.XtraEditors.LabelControl>(Assert.Single(header.Controls.Find("_lblOrderedItemsHeader", false)));
        var scale = type.GetMethod("ScaleLayoutMetrics", fields)!;
        var orderField = type.GetField("_currentOrder", fields)!;
        var refreshButtons = type.GetMethod("UpdateButtonStates", fields)!;
        var permissions = (Dictionary<string, bool>)type.GetField("_permissions", fields)!.GetValue(form)!;
        var tableId = Guid.NewGuid();
        table.LoadItems([(tableId, "T-03 (Occupied)")]);
        permissions["cancel"] = true;
        cashier.Text = "Cashier: Acceptance Admin | Shift #1014";
        const string orderNumber = "ORD-RPT-S2-HELD-2026-12-07-0123456789";
        var order = new OrderDto(Guid.NewGuid(), orderNumber, null, "DineIn", "Open", tableId, Guid.NewGuid(),
            null, null, [], [], [], [], DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null);

        foreach (int dpi in new[] { 96, 240 })
        {
            form.ClientSize = new Size(DesktopDpi.Scale(1100, dpi), DesktopDpi.Scale(760, dpi));
            scale.Invoke(form, [dpi]);
            orderField.SetValue(form, null);
            number.Text = "No active order";
            badge.Text = "No order selected.";
            table.SelectId(null);
            refreshButtons.Invoke(form, null);
            form.PerformLayout();
            Assert.False(cancel.Enabled);
            Assert.Equal(0, header.GetRow(number));
            Assert.Equal("Table: None", table.Text);
            AssertTextFits(badge, badge.Appearance.Font);
            AssertTextFits(number, number.Appearance.Font);

            // Layout can report a narrow intermediate width when the form opens or changes DPI.
            // The status wrapping must never reserve a large blank area above the POS body.
            toolbar.Dock = DockStyle.None;
            toolbar.Width = DesktopDpi.Scale(320, dpi);
            Assert.Equal(DesktopDpi.Scale(320, dpi), toolbar.Width);
            Assert.InRange(main.RowStyles[0].Height, 1, DesktopDpi.Scale(100, dpi));
            toolbar.Dock = DockStyle.Fill;
            main.PerformLayout();
            form.PerformLayout();
            Assert.Equal(main.GetControlFromPosition(0, 0)!.Bottom, body.Top);
            Assert.InRange(body.Top, 1, DesktopDpi.Scale(100, dpi));

            orderField.SetValue(form, order);
            badge.Text = $"{order.OrderNumber}  •  {order.OrderType}  •  {order.Status}";
            number.Text = $"Order #{order.OrderNumber}";
            table.SelectId(tableId);
            refreshButtons.Invoke(form, null);
            form.PerformLayout();

            Assert.True(cancel.Enabled);
            Assert.Equal("Cancel Order", cancel.Text);
            Assert.Equal($"Order #{orderNumber}", number.Text);
            Assert.Equal("Table: T-03", table.Text);
            Assert.Equal("Ordered Items", items.Text);
            Assert.Equal(0, toolbar.GetRow(badge));
            Assert.Equal(toolbar.GetRow(search), toolbar.GetRow(badge));
            Assert.Equal(toolbar.GetRow(badge), toolbar.GetRow(cancel));
            Assert.Equal(toolbar.GetColumn(search) + 1, toolbar.GetColumn(badge));
            Assert.Equal(toolbar.GetColumn(badge) + 1, toolbar.GetColumn(cancel));
            Assert.True(search.Right <= badge.Left);
            Assert.True(search.Width > 0);
            Assert.True(toolbar.ClientRectangle.Contains(search.Bounds));
            if (dpi == 96)
            {
                Assert.Equal(1, toolbar.GetRow(actions));
            }
            Assert.True(toolbar.ClientRectangle.Contains(badge.Bounds));
            Assert.True(toolbar.ClientRectangle.Contains(cancel.Bounds));
            Assert.True(badge.Right < cancel.Left);
            AssertTextFits(badge, badge.Appearance.Font);
            AssertTextFits(cancel, cancel.Appearance.Font);
            AssertTextFits(number, number.Appearance.Font);
            AssertTextFits(items, items.Appearance.Font);
            Assert.False(table.Bounds.IntersectsWith(number.Bounds));
            Assert.False(items.Bounds.IntersectsWith(number.Bounds));
            Assert.True(table.Right <= items.Left);
            if (dpi == 96)
            {
                Assert.Equal(1, header.GetRow(number));
                Assert.Equal(3, header.GetColumnSpan(number));
            }
        }

        static void AssertTextFits(Control control, Font font)
        {
            var text = TextRenderer.MeasureText(control.Text, font, Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            Assert.True(control.Width >= text.Width + control.Padding.Horizontal, control.Text);
            Assert.True(control.Height >= text.Height + control.Padding.Vertical, control.Text);
        }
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
