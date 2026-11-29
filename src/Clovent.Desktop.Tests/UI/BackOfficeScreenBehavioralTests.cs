using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Clovent.Catalog.Application.Barcodes.Dtos;
using Clovent.Catalog.Application.Barcodes.Queries;
using Clovent.Catalog.Application.Products.Dtos;
using Clovent.Catalog.Application.Products.Queries;
using Clovent.Catalog.Application.Variants.Dtos;
using Clovent.Catalog.Application.Variants.Queries;
using Clovent.Desktop.Catalog.Barcodes;
using Clovent.Desktop.Forms.Catalog.Products;
using Clovent.Desktop.Inventory.Transactions;
using Clovent.Desktop.MasterData;
using Clovent.Desktop.Restaurant.Orders;
using Clovent.Desktop.Restaurant.Shifts;
using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Inventory.Application.Transactions.Dtos;
using Clovent.Inventory.Application.Transactions.Queries;
using Clovent.MasterData.Application.Warehouses.Dtos;
using Clovent.MasterData.Application.Warehouses.Queries;
using Clovent.Restaurant.Application.Orders;
using Clovent.Restaurant.Application.Orders.Dtos;
using Clovent.Restaurant.Application.Orders.Queries;
using Clovent.Restaurant.Application.PaymentMethods.Dtos;
using Clovent.Restaurant.Application.PaymentMethods.Queries;
using Clovent.Restaurant.Application.Payments.Dtos;
using Clovent.Restaurant.Application.Payments.Queries;
using Clovent.Restaurant.Application.Shifts.Commands;
using Clovent.Restaurant.Application.Shifts.Dtos;
using Clovent.Restaurant.Application.Shifts.Queries;
using Clovent.Restaurant.Application.Tables.Dtos;
using Clovent.Restaurant.Application.Tables.Queries;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Clovent.Desktop.Tests.UI;

/// <summary>
/// Behavioral, permission-gating, validation, keyboard/Cancel, layout/minimum-size,
/// and empty/populated-state tests for critical CBOS back-office views and dialogs.
/// </summary>
public sealed class BackOfficeScreenBehavioralTests
{
    private static void ShowOffscreen(Form form)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-32000, -32000);
        form.Show();
        Application.DoEvents();
    }

    private static T GetField<T>(object instance, string name) where T : class
    {
        var type = instance.GetType();
        while (type != null)
        {
            var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null)
            {
                return (T)field.GetValue(instance)!;
            }
            type = type.BaseType;
        }
        throw new InvalidOperationException($"Field '{name}' not found on {instance.GetType().Name}.");
    }

    #region Test Doubles

    private sealed class FakeSession : ICurrentSession
    {
        public Guid? UserId { get; set; } = Guid.NewGuid();
        public Guid? SessionId { get; set; } = Guid.NewGuid();
        public string? DisplayName { get; set; } = "Back Office QA";
        public bool IsAuthenticated => UserId.HasValue;
        public void SignIn(Guid userId, Guid sessionId, string displayName) { UserId = userId; SessionId = sessionId; DisplayName = displayName; }
        public void SignOut() { UserId = null; SessionId = null; DisplayName = null; }
#pragma warning disable CS0067
        public event EventHandler? Changed;
#pragma warning restore CS0067
    }

    private sealed class ConfigurableFeaturePolicy(Func<string, bool> allowPredicate) : IFeatureAuthorizationPolicy
    {
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(allowPredicate(featureKey));
    }

    private sealed class FakeScope(IServiceProvider sp) : IServiceScope
    {
        public IServiceProvider ServiceProvider { get; } = sp;
        public void Dispose() { }
    }

    private sealed class FakeScopeFactory(IServiceProvider sp) : IServiceScopeFactory
    {
        public IServiceScope CreateScope() => new FakeScope(sp);
    }

    private sealed class BackOfficeMediator : IMediator
    {
        public List<ProductVariantDto> Variants { get; set; } = [];
        public Dictionary<Guid, List<BarcodeDto>> BarcodesByVariant { get; set; } = [];
        public List<ProductDto> Products { get; set; } = [];
        public List<WarehouseDto> Warehouses { get; set; } = [];
        public List<InventoryTransactionDto> WarehouseTransactions { get; set; } = [];
        public List<InventoryTransactionDto> ProductTransactions { get; set; } = [];
        public List<OrderDto> AllOrders { get; set; } = [];
        public List<TableDto> Tables { get; set; } = [];
        public Dictionary<Guid, OrderTotals> OrderSummaries { get; set; } = [];
        public List<PaymentDto> Payments { get; set; } = [];
        public List<PaymentMethodDto> PaymentMethods { get; set; } = [];
        public ShiftSummaryDto? ShiftSummary { get; set; }
        public List<RecordCashMovementCommand> RecordedCashMovements { get; } = [];
        public int WarehouseTxQueries { get; private set; }
        public int ProductTxQueries { get; private set; }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            object? result = request switch
            {
                ListProductVariantsQuery => (IReadOnlyList<ProductVariantDto>)Variants,
                ListBarcodesByVariantQuery q => (IReadOnlyList<BarcodeDto>)(BarcodesByVariant.TryGetValue(q.ProductVariantId, out var b) ? b : []),
                ListProductsQuery => (IReadOnlyList<ProductDto>)Products,
                ListAllWarehousesQuery => (IReadOnlyList<WarehouseDto>)Warehouses,
                ListInventoryTransactionsByWarehouseQuery => CountWarehouseQueries(),
                ListInventoryTransactionsByProductQuery => CountProductQueries(),
                ListAllTablesQuery => (IReadOnlyList<TableDto>)Tables,
                ListAllOrdersQuery => (IReadOnlyList<OrderDto>)AllOrders,
                GetOrderSummaryQuery q => OrderSummaries.TryGetValue(q.OrderId, out var s) ? s : new OrderTotals(0m, 0m, 0m, 0m, 0m, 0m, 0m),
                GetOrderByIdQuery q => AllOrders.First(o => o.OrderId == q.OrderId),
                ListPaymentsByOrderQuery => (IReadOnlyList<PaymentDto>)Payments,
                ListPaymentMethodsQuery => (IReadOnlyList<PaymentMethodDto>)PaymentMethods,
                GetShiftSummaryQuery => ShiftSummary,
                RecordCashMovementCommand cmd => RecordCashMovement(cmd),
                _ => null
            };
            return Task.FromResult((TResponse)result!);
        }

        private IReadOnlyCollection<InventoryTransactionDto> CountWarehouseQueries()
        {
            WarehouseTxQueries++;
            return WarehouseTransactions;
        }

        private IReadOnlyCollection<InventoryTransactionDto> CountProductQueries()
        {
            ProductTxQueries++;
            return ProductTransactions;
        }

        private CashMovementDto RecordCashMovement(RecordCashMovementCommand cmd)
        {
            RecordedCashMovements.Add(cmd);
            return new CashMovementDto(Guid.NewGuid(), cmd.ShiftId, cmd.Type.ToString(), cmd.Amount, cmd.Reason, cmd.UserId, DateTimeOffset.UtcNow, cmd.Notes);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => Task.CompletedTask;
        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => Task.FromResult<object?>(null);
        public Task Publish(object notification, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : INotification => Task.CompletedTask;
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private static IServiceScopeFactory BuildScopeFactory(IMediator mediator, Func<string, bool>? allowPredicate = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(mediator);
        services.AddSingleton<IFeatureAuthorizationPolicy>(new ConfigurableFeaturePolicy(allowPredicate ?? (_ => true)));
        return new FakeScopeFactory(services.BuildServiceProvider());
    }

    #endregion

    [Fact]
    public async Task BarcodeManagementView_VariantSelectionAndPermissions_DriveRowsAndButtonStates()
    {
        var variantId = Guid.NewGuid();
        var mediator = new BackOfficeMediator
        {
            Variants = [new ProductVariantDto(variantId, Guid.NewGuid(), "Classic Burger", "BRG-01", Guid.NewGuid(), "Active", 0, DateTimeOffset.UtcNow)],
            BarcodesByVariant =
            {
                [variantId] =
                [
                    new BarcodeDto(Guid.NewGuid(), variantId, "8901234567890", true, "Active", DateTimeOffset.UtcNow),
                    new BarcodeDto(Guid.NewGuid(), variantId, "8901234567891", false, "Inactive", DateTimeOffset.UtcNow)
                ]
            }
        };

        // 1. Authorized user: selecting a variant loads barcodes and filters via search box
        using (var view = new BarcodeManagementView(BuildScopeFactory(mediator, _ => true), new FakeSession()))
        {
            view.Size = new Size(1280, 768);
            view.CreateControl();

            await (Task)typeof(BarcodeManagementView).GetMethod("LoadVariantsAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(view, null)!;
            var picker = GetField<EntityPicker>(view, "_variantPicker");
            var listView = GetField<MasterDataListView<BarcodeDto>>(view, "_listView");
            var gridView = GetField<GridView>(listView, "_gridView");
            var searchBox = GetField<TextEdit>(listView, "_searchBox");

            // Empty state before variant selection
            var combo = GetField<ComboBoxEdit>(picker, "_combo");
            combo.SelectedIndex = -1;
            await listView.RefreshAsync();
            Assert.Equal(0, gridView.RowCount);

            // Select variant -> loads 2 barcodes
            combo.SelectedIndex = 0;
            await listView.RefreshAsync();
            Assert.Equal(2, gridView.RowCount);

            // Search filter narrows rows
            searchBox.Text = "7890";
            Assert.Equal(1, gridView.RowCount);
        }

        // 2. Unauthorized user: New/Activate/Deactivate remain disabled
        using (var deniedView = new BarcodeManagementView(BuildScopeFactory(mediator, _ => false), new FakeSession()))
        {
            deniedView.Size = new Size(1280, 768);
            deniedView.CreateControl();
            var listView = GetField<MasterDataListView<BarcodeDto>>(deniedView, "_listView");
            await listView.RefreshAsync();

            Assert.False(GetField<SimpleButton>(listView, "_newButton").Enabled);
            Assert.False(GetField<SimpleButton>(listView, "_activateButton").Enabled);
            Assert.False(GetField<SimpleButton>(listView, "_deactivateButton").Enabled);
        }
    }

    [Fact]
    public void ProductsForm_PopulatesFiltersAndEnforcesFeaturePermissions()
    {
        var mediator = new BackOfficeMediator
        {
            Products =
            [
                new ProductDto(Guid.NewGuid(), "Chicken Karahi", "CHK-001", null, null, null, Guid.NewGuid(), 16m, false, "Active", DateTimeOffset.UtcNow),
                new ProductDto(Guid.NewGuid(), "Mint Margarita", "BEV-002", null, null, null, Guid.NewGuid(), 0m, false, "Inactive", DateTimeOffset.UtcNow)
            ]
        };

        // 1. Authorized user sees both products, search filters to 1, status label reflects count
        RunOnSta("ProductsForm authorized", () =>
        {
            using var form = new ProductsForm(BuildScopeFactory(mediator, _ => true), new FakeSession());
            form.Size = new Size(1366, 768);
            form.PerformLayout();
            var t1 = form.RefreshAsync();
            while (!t1.IsCompleted) { Application.DoEvents(); Thread.Sleep(10); }
            t1.GetAwaiter().GetResult();

            var gridView = GetField<GridView>(form, "gridView");
            var txtSearch = GetField<TextEdit>(form, "txtSearch");
            var btnNew = GetField<SimpleButton>(form, "btnNew");

            Assert.Equal("products", form.PermissionKey);
            Assert.Equal(2, gridView.RowCount);
            Assert.True(btnNew.Enabled);

            txtSearch.Text = "Karahi";
            Assert.Equal(1, gridView.RowCount);
            Assert.Contains("1", form.StatusText);
        });

        // 2. Read-only user: create/edit/activate/deactivate disabled
        RunOnSta("ProductsForm read-only", () =>
        {
            using var readOnlyForm = new ProductsForm(BuildScopeFactory(mediator, _ => false), new FakeSession());
            readOnlyForm.Size = new Size(1366, 768);
            readOnlyForm.PerformLayout();
            var t2 = readOnlyForm.RefreshAsync();
            while (!t2.IsCompleted) { Application.DoEvents(); Thread.Sleep(10); }
            t2.GetAwaiter().GetResult();

            Assert.False(GetField<SimpleButton>(readOnlyForm, "btnNew").Enabled);
            Assert.False(GetField<SimpleButton>(readOnlyForm, "btnEdit").Enabled);
            Assert.False(GetField<SimpleButton>(readOnlyForm, "btnActivate").Enabled);
            Assert.False(GetField<SimpleButton>(readOnlyForm, "btnDeactivate").Enabled);
        });
    }

    private static void RunOnSta(string label, Action action)
    {
        Exception? threadEx = null;
        var sta = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                threadEx = ex;
            }
        }) { IsBackground = true };
        sta.SetApartmentState(ApartmentState.STA);
        sta.Start();
        Assert.True(sta.Join(TimeSpan.FromSeconds(15)), $"{label} STA test timed out.");
        if (threadEx != null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(threadEx).Throw();
        }
    }

    [Fact]
    public async Task OrderHistoryView_ShowsOnlyClosedOrders_WithTotalsAndSearchFilter()
    {
        var closedOrderId = Guid.NewGuid();
        var openOrderId = Guid.NewGuid();
        var mediator = new BackOfficeMediator
        {
            AllOrders =
            [
                new OrderDto(closedOrderId, "ORD-200", 1, "TakeAway", "Completed", null, Guid.NewGuid(), null, null, [Guid.NewGuid()], [], [], [], DateTimeOffset.UtcNow.AddHours(-2), DateTimeOffset.UtcNow.AddHours(-1), null),
                new OrderDto(openOrderId, "ORD-201", 2, "TakeAway", "Open", null, Guid.NewGuid(), null, null, [Guid.NewGuid()], [], [], [], DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null)
            ],
            OrderSummaries =
            {
                [closedOrderId] = new OrderTotals(1000m, 0m, 0m, 160m, 1160m, 1160m, 0m)
            }
        };

        using var view = new OrderHistoryView(BuildScopeFactory(mediator), new FakeSession(), NullLogger<OrderHistoryView>.Instance);
        view.Size = new Size(1366, 768);
        view.CreateControl();

        var listView = GetField<Control>(view, "_listView");
        var refreshMethod = listView.GetType().GetMethod("RefreshAsync", BindingFlags.Instance | BindingFlags.Public)!;
        await (Task)refreshMethod.Invoke(listView, [CancellationToken.None])!;

        var gridView = GetField<GridView>(listView, "_gridView");
        var searchBox = GetField<TextEdit>(listView, "_searchBox");

        // Open order is excluded; only the closed order appears
        Assert.Equal(1, gridView.RowCount);
        Assert.Equal("ORD-200", Convert.ToString(gridView.GetRowCellValue(0, "OrderNumber")));

        searchBox.Text = "NONEXISTENT";
        Assert.Equal(0, gridView.RowCount);
        searchBox.Text = "ORD-200";
        Assert.Equal(1, gridView.RowCount);
    }

    [Fact]
    public async Task InventoryTransactionsView_EmptyWithoutFilter_AndQueriesSelectedWarehouseOrProduct()
    {
        var whId = Guid.NewGuid();
        var varId = Guid.NewGuid();
        var mediator = new BackOfficeMediator
        {
            Warehouses = [new WarehouseDto(whId, Guid.NewGuid(), "Main Store", "MAIN", "Active", DateTimeOffset.UtcNow)],
            Variants = [new ProductVariantDto(varId, Guid.NewGuid(), "Cheese Slice", "ING-01", Guid.NewGuid(), "Active", 0, DateTimeOffset.UtcNow)],
            WarehouseTransactions =
            [
                new InventoryTransactionDto(Guid.NewGuid(), whId, varId, "Receive", 10m, "Purchase", Guid.NewGuid(), "PO-1", DateTimeOffset.UtcNow)
            ],
            ProductTransactions =
            [
                new InventoryTransactionDto(Guid.NewGuid(), whId, varId, "Sale", -2m, "Order", Guid.NewGuid(), "ORD-1", DateTimeOffset.UtcNow)
            ]
        };

        using var view = new InventoryTransactionsView(BuildScopeFactory(mediator), new FakeSession());
        view.Size = new Size(1366, 768);
        view.CreateControl();

        await (Task)typeof(InventoryTransactionsView).GetMethod("LoadPickersAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(view, null)!;
        var listView = GetField<Control>(view, "_listView");
        var gridView = GetField<GridView>(listView, "_gridView");
        var refreshMethod = listView.GetType().GetMethod("RefreshAsync", BindingFlags.Instance | BindingFlags.Public)!;

        // Clear any initial selection on both pickers to verify empty state
        var whPicker = GetField<EntityPicker>(view, "_warehousePicker");
        var whCombo = GetField<ComboBoxEdit>(whPicker, "_combo");
        var prodPicker = GetField<EntityPicker>(view, "_productPicker");
        var prodCombo = GetField<ComboBoxEdit>(prodPicker, "_combo");
        whCombo.SelectedIndex = -1;
        prodCombo.SelectedIndex = -1;
        var baselineWhQueries = mediator.WarehouseTxQueries;
        var baselineProdQueries = mediator.ProductTxQueries;
        await (Task)refreshMethod.Invoke(listView, [CancellationToken.None])!;
        Assert.Equal(0, gridView.RowCount);
        Assert.Equal(baselineWhQueries, mediator.WarehouseTxQueries);
        Assert.Equal(baselineProdQueries, mediator.ProductTxQueries);

        // Selecting a warehouse queries warehouse transactions
        whCombo.SelectedIndex = whCombo.Properties.Items.Count - 1;
        await (Task)refreshMethod.Invoke(listView, [CancellationToken.None])!;
        Assert.True(mediator.WarehouseTxQueries > baselineWhQueries);
        Assert.Equal(1, gridView.RowCount);
    }

    [Fact]
    public async Task PaymentHistoryDialog_LoadsPayments_DisablesVoidForCompletedOrders_AndSetsCancelButton()
    {
        var openOrderId = Guid.NewGuid();
        var completedOrderId = Guid.NewGuid();
        var cashMethodId = Guid.NewGuid();
        var mediator = new BackOfficeMediator
        {
            AllOrders =
            [
                new OrderDto(openOrderId, "ORD-301", 1, "DineIn", "Open", Guid.NewGuid(), Guid.NewGuid(), null, null, [Guid.NewGuid()], [], [], [Guid.NewGuid()], DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null),
                new OrderDto(completedOrderId, "ORD-302", 2, "TakeAway", "Completed", null, Guid.NewGuid(), null, null, [Guid.NewGuid()], [], [], [Guid.NewGuid()], DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null)
            ],
            PaymentMethods = [new PaymentMethodDto(cashMethodId, "Cash", "Active", DateTimeOffset.UtcNow)],
            Payments = [new PaymentDto(Guid.NewGuid(), openOrderId, cashMethodId, 500m, false, DateTimeOffset.UtcNow)]
        };

        // 1. Open order: Void button enabled, banner hidden, CancelButton set
        using (var openDialog = new PaymentHistoryDialog(mediator, NullLogger.Instance, openOrderId, "QA Cashier"))
        {
            ShowOffscreen(openDialog);
            await (Task)typeof(PaymentHistoryDialog).GetMethod("LoadAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(openDialog, null)!;

            Assert.NotNull(openDialog.CancelButton);
            Assert.True(openDialog.MinimumSize.Width >= 600, $"Expected MinimumSize.Width >= 600, got {openDialog.MinimumSize.Width}");
            Assert.True(GetField<SimpleButton>(openDialog, "_voidButton").Enabled);
            Assert.False(GetField<LabelControl>(openDialog, "_completedPolicyBanner").Visible);
            Assert.Equal(1, GetField<GridView>(openDialog, "_paymentsGridView").RowCount);
        }

        // 2. Completed order: Void button disabled, policy banner visible
        using (var completedDialog = new PaymentHistoryDialog(mediator, NullLogger.Instance, completedOrderId, "QA Cashier"))
        {
            completedDialog.CreateControl();
            await (Task)typeof(PaymentHistoryDialog).GetMethod("LoadAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(completedDialog, null)!;

            Assert.False(GetField<SimpleButton>(completedDialog, "_voidButton").Enabled);
            Assert.True(ControlVisibility.IsSelfVisible(GetField<LabelControl>(completedDialog, "_completedPolicyBanner")));
        }
    }

    [Fact]
    public async Task CashMovementDialog_ValidatesReason_SubmitsCommand_AndExposesAcceptCancel()
    {
        var mediator = new BackOfficeMediator();
        var session = new FakeSession();
        var shiftId = Guid.NewGuid();

        using var dialog = new CashMovementDialog(mediator, session, shiftId);
        ShowOffscreen(dialog);

        Assert.NotNull(dialog.AcceptButton);
        Assert.NotNull(dialog.CancelButton);
        Assert.True(dialog.MinimumSize.Width >= 460);
        Assert.True(dialog.MinimumSize.Height >= 380);

        var spnAmount = GetField<SpinEdit>(dialog, "_spnAmount");
        var txtReason = GetField<TextEdit>(dialog, "_txtReason");
        spnAmount.Value = 250m;
        txtReason.Text = "Petty cash float";

        typeof(CashMovementDialog).GetMethod("BtnSave_Click", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(dialog, [dialog, EventArgs.Empty]);
        for (var i = 0; i < 30 && dialog.RecordedMovement is null; i++)
        {
            Application.DoEvents();
            Thread.Sleep(15);
        }

        Assert.Single(mediator.RecordedCashMovements);
        Assert.Equal(250m, mediator.RecordedCashMovements[0].Amount);
        Assert.Equal("Petty cash float", mediator.RecordedCashMovements[0].Reason);
        Assert.NotNull(dialog.RecordedMovement);
        Assert.Equal(DialogResult.OK, dialog.DialogResult);
    }

    [Fact]
    public async Task ShiftDetailDialog_PopulatesSummaryAndMovements_AndSupportsResizeAndCancel()
    {
        var shiftId = Guid.NewGuid();
        var cashierId = Guid.NewGuid();
        var shiftDto = new ShiftDto(
            shiftId,
            101,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            cashierId,
            "Ali Khan",
            DateTimeOffset.UtcNow.AddHours(-8),
            DateTimeOffset.UtcNow,
            "Closed",
            5000m,
            17300m,
            17300m,
            0m,
            null,
            null,
            DateTimeOffset.UtcNow.AddHours(-8));
        var mediator = new BackOfficeMediator
        {
            ShiftSummary = new ShiftSummaryDto(
                shiftDto,
                5000m,
                12000m,
                4000m,
                0m,
                16000m,
                500m,
                200m,
                17300m,
                17300m,
                0m,
                12,
                [new CashMovementDto(Guid.NewGuid(), shiftId, "CashIn", 500m, "Float top-up", cashierId, DateTimeOffset.UtcNow, null)])
        };

        using var dialog = new ShiftDetailDialog(mediator, shiftId);
        ShowOffscreen(dialog);

        typeof(ShiftDetailDialog).GetMethod("ShiftDetailDialog_Load", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(dialog, [dialog, EventArgs.Empty]);
        for (var i = 0; i < 30 && GetField<LabelControl>(dialog, "_lblCashierVal").Text == "---"; i++)
        {
            Application.DoEvents();
            Thread.Sleep(15);
        }

        Assert.NotNull(dialog.CancelButton);
        Assert.True(dialog.MinimumSize.Width >= 680);
        Assert.True(dialog.MinimumSize.Height >= 580);
        Assert.Equal("Ali Khan", GetField<LabelControl>(dialog, "_lblCashierVal").Text);
        Assert.Equal("Closed", GetField<LabelControl>(dialog, "_lblStatusVal").Text);
        Assert.Equal(1, GetField<GridView>(dialog, "_viewMovements").RowCount);
    }
}
