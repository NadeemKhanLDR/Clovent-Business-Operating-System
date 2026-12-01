using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Clovent.Desktop.Commissioning.Database;
using Clovent.Desktop.Commissioning.UI;
using Clovent.Desktop.Configuration;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Forms.Identity;
using Clovent.Desktop.Inventory.Recipes;
using Clovent.Desktop.Login;
using Clovent.Desktop.MasterData;
using Clovent.Desktop.Navigation;
using Clovent.Desktop.Restaurant.Orders;
using Clovent.Desktop.Restaurant.Shifts;
using Clovent.Desktop.Sessions;
using Clovent.Desktop.Startup;
using Clovent.Desktop.Theming;
using Clovent.Identity.Application.Authorization;
using Clovent.Inventory.Application.Recipes.Dtos;
using Clovent.MasterData.Application.Languages.Dtos;
using Clovent.MasterData.Application.Languages.Queries;
using Clovent.Restaurant.Application.Orders.Dtos;
using Clovent.Restaurant.Application.Orders.Queries;
using Clovent.Restaurant.Application.Tables.Dtos;
using Clovent.Restaurant.Application.Tables.Queries;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.ServiceCharges;
using DevExpress.XtraEditors;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Clovent.Desktop.Tests.UI;

/// <summary>
/// Automated UI regression, keyboard-navigation, layout/DPI, permission-gating,
/// and accessibility tests for critical CBOS desktop screens.
/// </summary>
public sealed class CriticalScreenRegressionAndAccessibilityTests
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

    private static IEnumerable<Control> GetAllControls(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var grandChild in GetAllControls(child))
            {
                yield return grandChild;
            }
        }
    }

    private static void AssertNoZeroSizeVisibleControls(Form form)
    {
        var zeroSized = GetAllControls(form)
            .Where(c => ControlVisibility.IsSelfVisible(c) && (c.Width <= 0 || c.Height <= 0))
            .Select(c => $"{c.GetType().Name}:{c.Name} ({c.Width}x{c.Height})")
            .ToList();

        Assert.True(
            zeroSized.Count == 0,
            $"{form.GetType().Name} has visible zero-size controls: {string.Join(", ", zeroSized)}");
    }

    #region Test Doubles

    private sealed class FakeLoginService : ILoginService
    {
        public Func<LoginRequest, LoginResult>? OnLogin { get; set; }
        public List<LoginRequest> Requests { get; } = [];

        public Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            var result = OnLogin?.Invoke(request) ?? LoginResult.Failure("Not configured");
            return Task.FromResult(result);
        }

        public Task LogoutAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeThemeService : IThemeService
    {
        public string CurrentSkin => "WXI";
        public IReadOnlyList<string> AvailableSkins => ["WXI", "Office 2019 Colorful", "Basic"];
        public void ApplySkin(string skinName) { }
#pragma warning disable CS0067
        public event EventHandler? SkinChanged;
#pragma warning restore CS0067
    }

    private sealed class FakeSplashScreenService : ISplashScreenService
    {
        public void Show(string caption, string description) { }
        public void SetDescription(string description) { }
        public void Close() { }
    }

    private sealed class FakeSession : ICurrentSession
    {
        public Guid? UserId { get; set; } = Guid.NewGuid();
        public Guid? SessionId { get; set; } = Guid.NewGuid();
        public string? DisplayName { get; set; } = "QA User";
        public bool IsAuthenticated => UserId.HasValue;
        public void SignIn(Guid userId, Guid sessionId, string displayName)
        {
            UserId = userId;
            SessionId = sessionId;
            DisplayName = displayName;
        }
        public void SignOut()
        {
            UserId = null;
            SessionId = null;
            DisplayName = null;
        }
#pragma warning disable CS0067
        public event EventHandler? Changed;
#pragma warning restore CS0067
    }

    private sealed class FakeNavigationService : INavigationService
    {
        public string? CurrentKey => null;
        public IReadOnlyCollection<string> RegisteredKeys => ["pos", "dashboard"];
        public void Register(string key, Func<Control> factory) { }
        public void Unregister(string key) { }
        public void NavigateTo(string key, string? caption = null) { }
#pragma warning disable CS0067
        public event EventHandler<string>? Navigated;
#pragma warning restore CS0067
    }

    private sealed class FakeMenuAuthPolicy(HashSet<string> allowedKeys) : IMenuAuthorizationPolicy
    {
        public Task<IReadOnlySet<string>> GetAllowedMenuKeysAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlySet<string>>(allowedKeys);

        public Task<bool> CanViewMenuItemAsync(Guid userId, string menuKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(allowedKeys.Contains(menuKey));
    }

    private sealed class FakeFeatureAuthPolicy(bool allowAll) : IFeatureAuthorizationPolicy
    {
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(allowAll);
    }

    private sealed class FakeUiMediator : IMediator
    {
        public List<OrderDto> HeldOrders { get; set; } = [];
        public List<OrderDto> AllOrders { get; set; } = [];
        public List<TableDto> Tables { get; set; } = [];

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            object? res = request switch
            {
                ListLanguagesQuery => (IReadOnlyList<LanguageDto>)[new LanguageDto(Guid.NewGuid(), "en", "English", "English", "Active", DateTimeOffset.UtcNow)],
                ListAllTablesQuery => (IReadOnlyList<TableDto>)Tables,
                ListHeldOrdersQuery => (IReadOnlyList<OrderDto>)HeldOrders,
                ListAllOrdersQuery => (IReadOnlyList<OrderDto>)AllOrders,
                _ => null
            };
            return Task.FromResult((TResponse)res!);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => Task.CompletedTask;
        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => Task.FromResult<object?>(null);
        public Task Publish(object notification, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : INotification => Task.CompletedTask;
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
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

    private static (LoginForm Form, FakeLoginService LoginSvc, FakeSession Session) CreateLoginForm(HashSet<string> allowedMenuKeys)
    {
        var session = new FakeSession();
        session.SignOut();

        var loginSvc = new FakeLoginService
        {
            OnLogin = req =>
            {
                session.SignIn(Guid.NewGuid(), Guid.NewGuid(), req.Username);
                return LoginResult.Success();
            }
        };

        var services = new ServiceCollection();
        services.AddSingleton<IMediator>(new FakeUiMediator());
        services.AddSingleton<INavigationService>(new FakeNavigationService());
        services.AddSingleton<IMenuAuthorizationPolicy>(new FakeMenuAuthPolicy(allowedMenuKeys));
        services.AddSingleton<NavigationMenuBuilder>();
        var sp = services.BuildServiceProvider();

        var form = new LoginForm(
            loginSvc,
            new FakeThemeService(),
            new FakeScopeFactory(sp),
            session,
            new FakeSplashScreenService());

        return (form, loginSvc, session);
    }

    #endregion

    [Fact]
    public void LoginForm_AccessibilityAndKeyboardTabOrder_AreConfigured()
    {
        var (form, _, _) = CreateLoginForm(["pos", "dashboard"]);
        using (form)
        {
            ShowOffscreen(form);

            var txtUsername = GetField<TextEdit>(form, "txtUsername");
            var txtPassword = GetField<TextEdit>(form, "txtPassword");
            var txtPin = GetField<TextEdit>(form, "txtPin");
            var chkRememberMe = GetField<CheckEdit>(form, "chkRememberMe");
            var cmbLanguage = GetField<ComboBoxEdit>(form, "cmbLanguage");
            var cmbTheme = GetField<ComboBoxEdit>(form, "cmbTheme");
            var cardPos = GetField<PanelControl>(form, "cardPos");
            var cardBackOffice = GetField<PanelControl>(form, "cardBackOffice");

            Assert.Equal("Username", txtUsername.Properties.AccessibleName);
            Assert.Equal("Password", txtPassword.Properties.AccessibleName);
            Assert.Equal("PIN", txtPin.Properties.AccessibleName);
            Assert.False(string.IsNullOrWhiteSpace(chkRememberMe.AccessibleName));
            Assert.Equal("Language", cmbLanguage.Properties.AccessibleName);
            Assert.Equal("Theme", cmbTheme.Properties.AccessibleName);
            Assert.False(string.IsNullOrWhiteSpace(cardPos.AccessibleName));
            Assert.Equal(AccessibleRole.PushButton, cardPos.AccessibleRole);
            Assert.False(string.IsNullOrWhiteSpace(cardBackOffice.AccessibleName));
            Assert.Equal(AccessibleRole.PushButton, cardBackOffice.AccessibleRole);

            Assert.True(cardPos.TabStop);
            Assert.True(cardBackOffice.TabStop);
            Assert.NotNull(form.CancelButton);
            AssertNoZeroSizeVisibleControls(form);
        }
    }

    [Fact]
    public void LoginForm_EnterKey_RespectsFocusedCard_AndPermissionDenialSignsOut()
    {
        // Regression test: pressing Enter when cardBackOffice is focused must select Back Office, not POS.
        var (form, _, session) = CreateLoginForm(["dashboard"]); // allowed backoffice, denied pos
        using (form)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-32000, -32000);
            form.Show();
            Application.DoEvents();

            var txtUsername = GetField<TextEdit>(form, "txtUsername");
            var txtPassword = GetField<TextEdit>(form, "txtPassword");
            var cardBackOffice = GetField<PanelControl>(form, "cardBackOffice");
            var lblError = GetField<LabelControl>(form, "lblError");

            txtUsername.Text = "manager";
            txtPassword.Text = "Secret123!";

            var succeededFired = false;
            form.LoginSucceeded += (_, _) => succeededFired = true;

            // 1. Focus cardBackOffice and press Enter -> should authenticate and select "backoffice".
            form.ActiveControl = cardBackOffice;
            cardBackOffice.Focus();
            Application.DoEvents();

            var processCmdKey = typeof(LoginForm).GetMethod("ProcessCmdKey", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var msg = new Message();
            var handled = (bool)processCmdKey.Invoke(form, [msg, Keys.Enter])!;

            for (var i = 0; i < 40 && !succeededFired; i++)
            {
                Application.DoEvents();
                Thread.Sleep(15);
            }

            Assert.True(handled);
            Assert.True(succeededFired);
            Assert.Equal("backoffice", form.SelectedModuleKey);
            Assert.True(session.IsAuthenticated);
            Assert.False(lblError.Visible);
        }

        // 2. Permission denial test: user without 'pos' key clicking POS must be signed out.
        var (deniedForm, _, deniedSession) = CreateLoginForm(["dashboard"]);
        using (deniedForm)
        {
            deniedForm.StartPosition = FormStartPosition.Manual;
            deniedForm.Location = new Point(-32000, -32000);
            deniedForm.Show();
            Application.DoEvents();

            var txtUsername = GetField<TextEdit>(deniedForm, "txtUsername");
            var txtPassword = GetField<TextEdit>(deniedForm, "txtPassword");
            var lblError = GetField<LabelControl>(deniedForm, "lblError");

            txtUsername.Text = "backoffice_only";
            txtPassword.Text = "Secret123!";

            var succeededFired = false;
            deniedForm.LoginSucceeded += (_, _) => succeededFired = true;

            var processCmdKey = typeof(LoginForm).GetMethod("ProcessCmdKey", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var msg = new Message();
            processCmdKey.Invoke(deniedForm, [msg, Keys.Enter]);

            for (var i = 0; i < 10 && !lblError.Visible; i++)
            {
                Application.DoEvents();
                Thread.Sleep(15);
            }

            Assert.False(succeededFired);
            Assert.Null(deniedForm.SelectedModuleKey);
            Assert.False(deniedSession.IsAuthenticated);
            Assert.True(lblError.Visible);
            Assert.Contains("permission", lblError.Text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void DatabaseConnectionDialog_HasAcceptCancelButtons_UniqueTabOrder_AndValidLayout()
    {
        using var dialog = new DatabaseConnectionDialog();
        ShowOffscreen(dialog);

        Assert.NotNull(dialog.AcceptButton);
        Assert.NotNull(dialog.CancelButton);
        Assert.True(dialog.MinimumSize.Width >= 540, $"Expected MinimumSize.Width >= 540, got {dialog.MinimumSize.Width}");
        Assert.True(dialog.MinimumSize.Height >= 480, $"Expected MinimumSize.Height >= 480, got {dialog.MinimumSize.Height}");
        Assert.Equal(AutoScaleMode.Dpi, dialog.AutoScaleMode);

        var txtServer = GetField<TextEdit>(dialog, "txtServer");
        var btnCancel = GetField<SimpleButton>(dialog, "btnCancel");
        var btnElevate = GetField<SimpleButton>(dialog, "btnElevate");

        Assert.False(string.IsNullOrWhiteSpace(txtServer.AccessibleName));
        Assert.False(string.IsNullOrWhiteSpace(btnCancel.AccessibleName));
        Assert.NotEqual(btnElevate.TabIndex, btnCancel.TabIndex);
        AssertNoZeroSizeVisibleControls(dialog);
    }

    [Fact]
    public void DatabaseConnectionDialog_MinimumSizeTracksDpiAcrossGlobalFontChanges()
    {
        var originalFont = DevExpress.XtraEditors.WindowsFormsSettings.DefaultFont;
        using var smallerFont = new Font("Segoe UI", 8F);
        using var largerFont = new Font("Segoe UI", 11F);
        try
        {
            foreach (var font in new[] { smallerFont, largerFont, smallerFont })
            {
                DevExpress.XtraEditors.WindowsFormsSettings.DefaultFont = font;
                using var dialog = new DatabaseConnectionDialog();
                ShowOffscreen(dialog);
                dialog.PerformLayout();

                var expected = new Size(DesktopDpi.Scale(540, dialog), DesktopDpi.Scale(480, dialog));
                Assert.Equal(expected, dialog.MinimumSize);
                Assert.True(dialog.Width >= expected.Width);
                Assert.True(dialog.Height >= expected.Height);
                var server = GetField<TextEdit>(dialog, "txtServer");
                var cancel = GetField<SimpleButton>(dialog, "btnCancel");
                Assert.True(server.Visible && cancel.Visible);
                Assert.True(dialog.ClientRectangle.Contains(dialog.RectangleToClient(server.RectangleToScreen(server.ClientRectangle))));
                Assert.True(dialog.ClientRectangle.Contains(dialog.RectangleToClient(cancel.RectangleToScreen(cancel.ClientRectangle))));
                AssertNoZeroSizeVisibleControls(dialog);
            }
        }
        finally
        {
            DevExpress.XtraEditors.WindowsFormsSettings.DefaultFont = originalFont;
        }
    }

    [Fact]
    public void PosAndCatalogDialogs_ValidateInputs_SetAccessibleNames_AndHaveAcceptCancel()
    {
        // 1. BarcodeCreateForm
        using (var barcodeForm = new Clovent.Desktop.Catalog.Barcodes.BarcodeCreateForm())
        {
            typeof(Form).GetMethod("OnLoad", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(barcodeForm, [EventArgs.Empty]);
            Assert.NotNull(barcodeForm.AcceptButton);
            Assert.NotNull(barcodeForm.CancelButton);

            var valueEdit = GetField<TextEdit>(barcodeForm, "_valueEdit");
            Assert.False(string.IsNullOrWhiteSpace(valueEdit.AccessibleName));

            var validate = typeof(Clovent.Desktop.Catalog.Barcodes.BarcodeCreateForm)
                .GetMethod("ValidateFields", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var args = new object[] { string.Empty };
            Assert.False((bool)validate.Invoke(barcodeForm, args)!);
            valueEdit.Text = "1234567890123";
            Assert.True((bool)validate.Invoke(barcodeForm, args)!);
        }

        // 2. DiscountDialog
        using (var discountDialog = new DiscountDialog())
        {
            typeof(Form).GetMethod("OnLoad", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(discountDialog, [EventArgs.Empty]);
            var valueEdit = GetField<SpinEdit>(discountDialog, "_valueEdit");
            var reasonEdit = GetField<MemoEdit>(discountDialog, "_reasonEdit");
            Assert.False(string.IsNullOrWhiteSpace(valueEdit.AccessibleName));
            Assert.False(string.IsNullOrWhiteSpace(reasonEdit.AccessibleName));

            var validate = typeof(DiscountDialog).GetMethod("ValidateFields", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var args = new object[] { string.Empty };
            valueEdit.Value = 150m; // > 100%
            reasonEdit.Text = "VIP";
            Assert.False((bool)validate.Invoke(discountDialog, args)!);
            valueEdit.Value = 10m;
            Assert.True((bool)validate.Invoke(discountDialog, args)!);
        }

        // 3. ServiceChargeDialog
        using (var svcDialog = new ServiceChargeDialog())
        {
            typeof(Form).GetMethod("OnLoad", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(svcDialog, [EventArgs.Empty]);
            var valueEdit = GetField<SpinEdit>(svcDialog, "_valueEdit");
            var reasonEdit = GetField<MemoEdit>(svcDialog, "_reasonEdit");
            var validate = typeof(ServiceChargeDialog).GetMethod("ValidateFields", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var args = new object[] { string.Empty };
            valueEdit.Value = 0m;
            Assert.False((bool)validate.Invoke(svcDialog, args)!);
            valueEdit.Value = 5m;
            reasonEdit.Text = "Table service";
            Assert.True((bool)validate.Invoke(svcDialog, args)!);
        }

        // 4. PriceOverrideDialog
        using (var priceDialog = new PriceOverrideDialog("Chicken Karahi", 1200m))
        {
            typeof(Form).GetMethod("OnLoad", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(priceDialog, [EventArgs.Empty]);
            var newPriceEdit = GetField<SpinEdit>(priceDialog, "_newPriceEdit");
            Assert.Equal(1200m, priceDialog.NewPrice);
            Assert.False(string.IsNullOrWhiteSpace(newPriceEdit.AccessibleName));
        }

        // 5. TableTransferDialog & MergeTablesDialog
        var t1 = Guid.NewGuid();
        var t2 = Guid.NewGuid();
        using (var transferDialog = new TableTransferDialog([(t1, "T1"), (t2, "T2")]))
        {
            transferDialog.CreateControl();
            Assert.NotNull(transferDialog.AcceptButton);
            Assert.NotNull(transferDialog.CancelButton);
        }

        using (var mergeDialog = new MergeTablesDialog([(t1, "T1"), (t2, "T2")], t1))
        {
            mergeDialog.CreateControl();
            var validate = typeof(MergeTablesDialog).GetMethod("ValidateFields", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var args = new object[] { string.Empty };
            // Source == Target should fail validation
            var targetCombo = GetField<ComboBoxEdit>(mergeDialog, "_targetCombo");
            targetCombo.SelectedIndex = 0;
            Assert.False((bool)validate.Invoke(mergeDialog, args)!);
            targetCombo.SelectedIndex = 1;
            Assert.True((bool)validate.Invoke(mergeDialog, args)!);
        }

        // 6. BillSplitDialog
        using (var splitBill = new BillSplitDialog([(Guid.NewGuid(), "2x Burger")], [(t2, "T2")]))
        {
            splitBill.CreateControl();
            var validate = typeof(BillSplitDialog).GetMethod("ValidateFields", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var args = new object[] { string.Empty };
            Assert.False((bool)validate.Invoke(splitBill, args)!);
        }
    }

    [Fact]
    public void SplitPaymentDialog_DynamicMethods_RenderWithoutClipping_AndExposeAcceptCancel()
    {
        using var dialog = new SplitPaymentDialog(
            1500m,
            [(Guid.NewGuid(), "Cash"), (Guid.NewGuid(), "Card"), (Guid.NewGuid(), "JazzCash")]);
        ShowOffscreen(dialog);

        Assert.NotNull(dialog.AcceptButton);
        Assert.NotNull(dialog.CancelButton);
        Assert.True(dialog.MinimumSize.Width >= 480);
        Assert.True(dialog.MinimumSize.Height >= 360);
        AssertNoZeroSizeVisibleControls(dialog);
    }

    [Fact]
    public void RecipeCostDialog_DisplaysAlertBadgeForHighFoodCost_AndHasCancelButton()
    {
        var highCost = new RecipeCostDto(
            Guid.NewGuid(),
            "Signature Burger",
            1m,
            "Portion",
            450m,
            450m,
            1000m,
            45m,
            550m,
            55m,
            [new IngredientCostBreakdownDto(Guid.NewGuid(), "Beef Patty", 0.25m, 0.25m, "kg", "kg", 1800m, 1800m, 0m, 450m)]);

        using var dialog = new RecipeCostDialog(highCost, "Signature Burger", "Classic");
        ShowOffscreen(dialog);

        Assert.NotNull(dialog.AcceptButton);
        Assert.NotNull(dialog.CancelButton);

        var alertBadge = GetField<LabelControl>(dialog, "_alertBadge");
        Assert.True(ControlVisibility.IsSelfVisible(alertBadge));
        AssertNoZeroSizeVisibleControls(dialog);
    }

    [Fact]
    public void ShiftDialogs_RenderWithValidMinimumSizes_AndAcceptCancelButtons()
    {
        var mediator = new FakeUiMediator();
        var session = new FakeSession();

        using (var openShift = new OpenShiftDialog(mediator, session, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "POS-01", "Main"))
        {
            ShowOffscreen(openShift);
            Assert.NotNull(openShift.AcceptButton);
            Assert.NotNull(openShift.CancelButton);
            Assert.True(openShift.MinimumSize.Width >= 480);
            AssertNoZeroSizeVisibleControls(openShift);
        }

        using (var closeShift = new CloseShiftDialog(mediator, Guid.NewGuid()))
        {
            ShowOffscreen(closeShift);
            Assert.NotNull(closeShift.AcceptButton);
            Assert.NotNull(closeShift.CancelButton);
            Assert.True(closeShift.MinimumSize.Width >= 600);
            AssertNoZeroSizeVisibleControls(closeShift);
        }
    }

    [Fact]
    public void BackupAndDiagnosticsForms_SupportEscapeKey_AccessibleNames_AndValidLayout()
    {
        using (var diagForm = new SupportDiagnosticsForm())
        {
            diagForm.PerformLayout();

            Assert.NotNull(diagForm.CancelButton);
            Assert.True(diagForm.MinimumSize.Width >= 700);

            var memo = GetField<MemoEdit>(diagForm, "memoDiagnostics");
            var btnCopy = GetField<SimpleButton>(diagForm, "btnCopy");
            Assert.False(string.IsNullOrWhiteSpace(memo.AccessibleName));
            Assert.False(string.IsNullOrWhiteSpace(btnCopy.AccessibleName));
            AssertNoZeroSizeVisibleControls(diagForm);
        }

        var tempDir = Path.Combine(Path.GetTempPath(), $"cbos_backup_ui_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var historyStore = new BackupHistoryStore(Path.Combine(tempDir, "history.json"));
            var configStore = new BackupConfigurationStore(Path.Combine(tempDir, "config.json"));
            using var backupForm = new DatabaseBackupRestoreForm(
                new DatabaseBackupService(NullLogger<DatabaseBackupService>.Instance, historyStore),
                historyStore,
                configStore,
                "Server=(localdb)\\MSSQLLocalDB;Database=CBOS_QA_UiTest;Trusted_Connection=True;");

            ShowOffscreen(backupForm);
            Assert.True(backupForm.KeyPreview);
            Assert.True(backupForm.MinimumSize.Width >= 760);
            AssertNoZeroSizeVisibleControls(backupForm);
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SupportDiagnosticsForm_RefreshCompletesOnUiThreadOrSkipsDisposedControls(bool disposeWhileRefreshing)
    {
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        var sta = new Thread(() =>
        {
            try
            {
                ExerciseDiagnosticsRefresh(disposeWhileRefreshing);
            }
            catch (Exception ex)
            {
                failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex);
            }
        }) { IsBackground = true };

        sta.SetApartmentState(ApartmentState.STA);
        sta.Start();
        Assert.True(sta.Join(TimeSpan.FromSeconds(15)), "Diagnostics refresh test timed out.");
        failure?.Throw();
    }

    private static void ExerciseDiagnosticsRefresh(bool disposeWhileRefreshing)
    {
        var report = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var ownerThread = Environment.CurrentManagedThreadId;
        var collectionThread = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var form = new SupportDiagnosticsForm((_, _) =>
        {
            collectionThread.SetResult(Environment.CurrentManagedThreadId);
            return report.Task;
        });
        var memo = GetField<MemoEdit>(form, "memoDiagnostics");
        var refreshButton = GetField<SimpleButton>(form, "btnRefresh");
        _ = form.Handle;
        _ = memo.Handle;
        var updateThread = (int?)null;
        memo.TextChanged += (_, _) => updateThread = Environment.CurrentManagedThreadId;

        var refresh = Task.Run(form.RefreshDiagnosticsAsync);
        PumpMessagesUntilCompleted(collectionThread.Task);
        Assert.Equal(ownerThread, collectionThread.Task.GetAwaiter().GetResult());
        Assert.False(refreshButton.Enabled);

        if (disposeWhileRefreshing)
        {
            form.Dispose();
        }

        report.SetResult("Synthetic diagnostics report");
        PumpMessagesUntilCompleted(refresh);
        refresh.GetAwaiter().GetResult();

        if (disposeWhileRefreshing)
        {
            Assert.Null(updateThread);
            return;
        }

        Assert.Equal(ownerThread, updateThread);
        Assert.Equal("Synthetic diagnostics report", memo.Text);
        Assert.True(refreshButton.Enabled);
    }

    private static void PumpMessagesUntilCompleted(Task task)
    {
        var timeout = System.Diagnostics.Stopwatch.StartNew();
        while (!task.IsCompleted && timeout.Elapsed < TimeSpan.FromSeconds(5))
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }

        Assert.True(task.IsCompleted, "Timed out while waiting for the diagnostics refresh.");
    }

    [Fact]
    public async Task HoldOrdersView_PermissionGating_DisablesActionsWhenUnauthorized()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IMediator>(new FakeUiMediator
        {
            HeldOrders =
            [
                new OrderDto(Guid.NewGuid(), "ORD-101", null, "DineIn", "Held", Guid.NewGuid(), Guid.NewGuid(), null, null, [Guid.NewGuid()], [], [], [], DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null)
            ]
        });
        services.AddSingleton<IFeatureAuthorizationPolicy>(new FakeFeatureAuthPolicy(allowAll: false));
        var sp = services.BuildServiceProvider();

        using var view = new HoldOrdersView(new FakeScopeFactory(sp), new FakeSession());
        view.Size = new Size(1366, 768);
        view.CreateControl();

        var listView = GetField<Control>(view, "_listView");
        var refreshMethod = listView.GetType().GetMethod("RefreshAsync", BindingFlags.Instance | BindingFlags.Public)!;
        await (Task)refreshMethod.Invoke(listView, [CancellationToken.None])!;

        var editBtn = GetField<SimpleButton>(listView, "_editButton");
        var deactivateBtn = GetField<SimpleButton>(listView, "_deactivateButton");
        Assert.False(editBtn.Enabled);
        Assert.False(deactivateBtn.Enabled);
    }

    [Fact]
    public void FirstRunWizardForm_HasNoZeroSizeVisibleControls()
    {
        using var wizard = new Clovent.Desktop.Commissioning.UI.FirstRunWizardForm();
        wizard.Size = new Size(1280, 800);
        ShowOffscreen(wizard);
        AssertNoZeroSizeVisibleControls(wizard);
    }
}
