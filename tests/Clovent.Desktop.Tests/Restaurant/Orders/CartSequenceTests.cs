using System.Reflection;
using Clovent.Restaurant.Application.QuickOrderTemplates.Dtos;
using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Tables;
using Clovent.Platform.Logging;
using Microsoft.Extensions.Logging;
using Clovent.Catalog.Application.Variants.Dtos;
using Clovent.Desktop.Restaurant.Orders;
using Clovent.Desktop.Restaurant.Services;
using Clovent.Desktop.Sessions;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.Application.Orders;
using Clovent.Restaurant.Application.Orders.Dtos;
using Clovent.Restaurant.Continuity;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Orders;

public class CartSequenceTests
{
    public class OfflineSession : DispatchProxy
    {
        public OperationalCacheSnapshot Cache = null!;
        protected override object? Invoke(MethodInfo? method, object?[]? args) => method?.Name switch
        {
            "get_IsContinuityModeActive" => true,
            "get_ActiveCache" => Cache,
            _ => null
        };
    }

    [Theory]
    [InlineData(OrderType.DineIn)]
    [InlineData(OrderType.TakeAway)]
    [InlineData(OrderType.Delivery)]
    public void TileActionsAndRebindingFollowLineIdentity(OrderType mode)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { RunCart(mode); }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }

    private static void RunCart(OrderType mode)
    {
        using var pos = new RestaurantPosForm();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        FieldInfo Field(string name) => typeof(RestaurantPosForm).GetField(name, flags)!;
        T Read<T>(string name) => (T)Field(name).GetValue(pos)!;
        Task Call(string name, params object[] args) =>
            (Task)typeof(RestaurantPosForm).GetMethod(name, flags)!.Invoke(pos, args)!;

        var confirmation = typeof(RestaurantPosForm).GetProperty("ConfirmRemoval", flags)!;
        confirmation.SetValue(pos, (Func<string, bool>)(summary => summary.Contains("Quantity:") && summary.Contains("Amount:")));
        var now = DateTimeOffset.UtcNow;
        var domain = Order.Create(mode, WarehouseId.New(), mode == OrderType.DineIn ? TableId.New() : null);
        var order = OrderDto.FromDomain(domain);
        Field("_currentOrder").SetValue(pos, order);
        Field("_currentSession").SetValue(pos, new CurrentSession());
        Read<Dictionary<string, bool>>("_permissions")["editline"] = true;
        Read<DevExpress.XtraEditors.SpinEdit>("_addQuantityEdit").Value = 1;
        string[] names = ["Chicken Karahi - Standard", "Naan - Standard", "Salad - Standard",
            "Chicken Biryani - Standard", "Chicken Haleem - Half", "Chicken Haleem - Full"];
        decimal[] prices = [1200, 25, 30, 450, 260, 420];
        var variants = Enumerable.Range(0, 32).Select(i => new CachedVariant(Guid.NewGuid(), Guid.NewGuid(),
            i < names.Length ? names[i] : $"QA item {i + 1}", $"QA{i}", i < prices.Length ? prices[i] : 10,
            Guid.NewGuid(), null, i, "Active", true, "Prepared", null)).ToArray();
        variants[5] = variants[5] with { ProductId = variants[4].ProductId };
        var session = DispatchProxy.Create<IContinuityCoordinator, OfflineSession>();
        ((OfflineSession)session).Cache = new OperationalCacheSnapshot(
            new OperationalCacheMetadata(1, "QA", now, now, Guid.NewGuid(), "QA", Guid.NewGuid(), "QA",
                Guid.NewGuid(), "QA", "QA", order.WarehouseId, "QA", "PKR", "Rs", 2, "QA", "QA", 0, 31, 32, 0, "", ""),
            new OperationalCachePayload
            {
                Variants = variants,
                Products = variants.DistinctBy(v => v.ProductId).Select(v => new CachedProduct(v.ProductId,
                    v.Name, v.Sku, null, "Prepared", 0, false, "Active")).ToArray()
            });
        Field("_continuityCoordinator").SetValue(pos, session);
        var catalog = Read<Dictionary<Guid, ProductVariantDto>>("_variantsById");
        foreach (var v in variants)
            catalog[v.ProductVariantId] = new(v.ProductVariantId, v.ProductId, v.Name, v.Sku, v.UnitOfMeasureId,
                "Active", v.SortOrder, now, ProductStatus: "Active");

        var grid = Read<GridControl>("_lineGrid");
        var view = (GridView)grid.MainView;
        var output = Environment.GetEnvironmentVariable("CLOVENT_CART_QA");
        using var provider = output == null ? null : new FileLoggerProvider(
            new FileLoggerOptions { Directory = Path.Combine(output, "qa-logs") });
        using var factory = LoggerFactory.Create(builder =>
        {
            if (provider != null) builder.AddProvider(provider);
        });
        var logger = factory.CreateLogger<RestaurantPosForm>();
        Field("_logger").SetValue(pos, logger);
        logger.LogInformation("Cart QA started for {Mode}", mode);
        using var host = new Form { Text = "Restaurant POS • Ordered Items • QA", ClientSize = new Size(920, 490) };
        host.Controls.Add(grid);
        using var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50 };
        host.Controls.Add(actions);
        var plus = Read<DevExpress.XtraEditors.SimpleButton>("_increaseQuantityButton");
        var minus = Read<DevExpress.XtraEditors.SimpleButton>("_decreaseQuantityButton");
        var delete = Read<DevExpress.XtraEditors.SimpleButton>("_removeLineButton");
        actions.Controls.AddRange([plus, minus, delete]);
        if (output != null) host.Show();
        else { _ = host.Handle; _ = grid.Handle; }
        grid.ForceInitialize();
        var cart = Read<List<OrderLineDto>>("_offlineOrderLines");
        void Capture(string file)
        {
            if (output == null || mode != OrderType.DineIn) return;
            grid.Refresh();
            using var bitmap = new Bitmap(grid.Width, grid.Height);
            grid.DrawToBitmap(bitmap, grid.ClientRectangle);
            bitmap.Save(Path.Combine(output, file + ".png"));
        }
        void Check(int i)
        {
            Assert.Equal(cart.Count, view.DataRowCount);
            Assert.Equal(variants[i].Name, view.GetFocusedRowCellValue("Name"));
            Assert.Equal(view.FocusedRowHandle, Assert.Single(view.GetSelectedRows()));
            for (int j = 0; j < cart.Count; j++)
                Assert.Equal(catalog[cart[j].ProductVariantId].Name, view.GetRowCellValue(j, "Name"));
            if (output != null)
                Assert.Equal(RowVisibleState.Visible, view.IsRowVisible(view.FocusedRowHandle));
        }
        void Tap(int i)
        {
            if (output == null)
                Call("ProductTileTappedAsync", variants[i].ProductVariantId).GetAwaiter().GetResult();
            else
            {
                using var button = new Button { Text = variants[i].Name, AutoSize = true };
                actions.Controls.Add(button);
                typeof(RestaurantPosForm).GetMethod("WireTileClick", flags)!.Invoke(pos, [button, variants[i].ProductVariantId]);
                button.PerformClick();
            }
            Check(i);
        }
        for (int i = 0; i < 4; i++)
        {
            Tap(i);
            Capture($"after-{i + 1}");
        }
        var totals = Read<OrderTotals>("_currentTotals");
        Assert.Equal(1705m, totals.Subtotal);
        Assert.Equal(0m, totals.TaxTotal);
        Assert.Equal(0m, totals.DiscountTotal);
        Assert.Equal(1705m, totals.GrandTotal);
        Assert.Equal(1705m, totals.Balance);
        Tap(1);
        Assert.Equal(4, cart.Count);
        Assert.Equal(2m, cart[1].Quantity);
        if (output != null) plus.PerformClick();
        else Call("BumpQuantityAsync", 1m).GetAwaiter().GetResult();
        Assert.Equal(3m, cart[1].Quantity);
        if (output != null) minus.PerformClick();
        else Call("BumpQuantityAsync", -1m).GetAwaiter().GetResult();
        Check(1);
        Assert.Equal(2m, cart[1].Quantity);
        Tap(4);
        Tap(5);
        Capture("variants");
        Task.WhenAll(Enumerable.Range(6, 26).Select(i => Call("ProductTileTappedAsync",
            variants[i].ProductVariantId))).GetAwaiter().GetResult();
        Assert.Equal(variants.Select(v => v.ProductVariantId), cart.Select(l => l.ProductVariantId));
        Check(31);
        if (output != null) Assert.True(view.TopRowIndex > 0);
        Capture("scroll");
        Tap(1);
        Capture("duplicate");
        if (output != null) delete.PerformClick();
        else Call("RemoveLineAsync").GetAwaiter().GetResult();
        Check(2);
        foreach (var line in cart) domain.AddOrderLine(new OrderLineId(line.Id));
        domain.Hold();
        var saved = OrderDto.FromDomain(domain);
        var snapshot = System.Text.Json.JsonSerializer.Serialize(cart);
        var loaded = System.Text.Json.JsonSerializer.Deserialize<List<OrderLineDto>>(snapshot)!;
        Assert.Equal(cart, RestaurantPosForm.OrderedCartLines(saved, loaded.AsEnumerable().Reverse()));
        Assert.Equal(saved.OrderLineIds, RestaurantPosForm.OrderedCartLines(saved,
            loaded.AsEnumerable().Reverse().Select(l => l with { CreatedAtUtc = now })).Select(l => l.Id));
        Field("_currentOrder").SetValue(pos, null);
        cart.Clear();
        Call("RefreshOrderAsync").GetAwaiter().GetResult();
        Assert.Empty(view.GetSelectedRows());
        Assert.Null(view.GetFocusedRow());
        Field("_currentOrder").SetValue(pos, saved);
        cart.AddRange(RestaurantPosForm.OrderedCartLines(saved, loaded.AsEnumerable().Reverse()));
        Call("RefreshOrderAsync").GetAwaiter().GetResult();
        Check(31);
        domain.Resume();
        Field("_currentOrder").SetValue(pos, OrderDto.FromDomain(domain));
        Call("RefreshOrderAsync").GetAwaiter().GetResult();
        Check(31);
        domain.Cancel("QA reopen");
        domain.Reopen();
        Field("_currentOrder").SetValue(pos, OrderDto.FromDomain(domain));
        Tap(1);
        Assert.Equal(variants[1].ProductVariantId, cart.Last().ProductVariantId);
        if (output != null) delete.PerformClick();
        else Call("RemoveLineAsync").GetAwaiter().GetResult();
        Check(31);
        var deal = new QuickOrderTemplateDto(Guid.NewGuid(), "QA", null, true, 1,
            [new(variants[1].ProductVariantId, names[1], "Standard", 1, 25),
             new(variants[2].ProductVariantId, names[2], "Standard", 1, 30)], 55);
        Call("HandleQuickOrderAddAsync", deal, StartOrderChoice.Cancel, null!).GetAwaiter().GetResult();
        Check(2);
        Assert.Equal(2m, cart.Single(l => l.ProductVariantId == variants[2].ProductVariantId).Quantity);
        Assert.Equal(variants[1].ProductVariantId, cart.Last().ProductVariantId);
        // Post the deal line through the real bound grid. Its row already contains
        // the edited value by the time CellValueChanged is dispatched.
        Read<Dictionary<string, bool>>("_permissions")["priceoverride"] = true;
        view.CellValueChanged += (DevExpress.XtraGrid.Views.Base.CellValueChangedEventHandler)
            typeof(RestaurantPosForm).GetMethod("LineGridView_CellValueChanged", flags)!
                .CreateDelegate(typeof(DevExpress.XtraGrid.Views.Base.CellValueChangedEventHandler), pos);
        var initial = Read<OrderTotals>("_currentTotals").GrandTotal;
        view.SetFocusedRowCellValue("UnitPrice", 125m);
        var edited = cart.Single(l => l.ProductVariantId == variants[2].ProductVariantId);
        Assert.Equal(125m, edited.UnitPrice);
        Assert.Equal(250m, edited.LineTotal);
        Assert.True(edited.IsPriceOverridden);
        Assert.Equal(30m, edited.OriginalUnitPrice);
        Assert.Equal(initial + 190m, Read<OrderTotals>("_currentTotals").GrandTotal);
        Assert.Equal(initial + 190m, Read<decimal>("_balance"));
        view.SetFocusedRowCellValue("Quantity", 3m);
        Assert.Equal(375m, view.GetFocusedRowCellValue("LineTotal"));
        Assert.Equal(initial + 315m, Read<decimal>("_balance"));
        // Exercise an exclusive rate on the same line and check payment and tax snapshots.
        var index = cart.FindIndex(l => l.Id == edited.Id);
        cart[index] = cart[index] with { TaxRatePercentage = 16m, TaxIsInclusive = false };
        Call("RefreshOrderAsync").GetAwaiter().GetResult();
        view.FocusedRowHandle = view.LocateByValue("OrderLineId", edited.Id);
        view.SetFocusedRowCellValue("UnitPrice", 100m);
        var taxed = Read<OrderTotals>("_currentTotals");
        Assert.Equal(48m, taxed.TaxTotal);
        Assert.Equal(48m, taxed.LineTaxSnapshots!.Single(t => t.OrderLineId == edited.Id).TaxAmount);
        Assert.Equal(initial + 240m + 48m, Read<decimal>("_balance"));

#if DEBUG
        Field("_canPerformRefund").SetValue(pos, true);
        Field("_canOpenCustomerCollections").SetValue(pos, true);
        Field("_qaDrafts").SetValue(pos, true);
        pos.BuildOperationsMenu();
        Assert.DoesNotContain(pos.OperationsMenu.Items.Cast<ToolStripItem>(),
            item => item.Text is "Customer Collections" or "Refund / Return");
        Assert.False(pos.ShiftMenuItem.Enabled);
#endif
        logger.LogInformation("Cart QA completed for {Mode}", mode);
    }
}

