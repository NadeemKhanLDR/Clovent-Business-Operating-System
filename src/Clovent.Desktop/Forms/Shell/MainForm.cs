using System.Runtime.CompilerServices;
using Clovent.Authentication.Application.Credentials.Commands;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Forms.Base.Localization;
using Clovent.Desktop.Forms.Dashboard;
using Clovent.Desktop.Forms.Identity;
using Clovent.Desktop.Identity.Users;
using Clovent.Desktop.Navigation;
using Clovent.Desktop.Notifications;
using Clovent.Desktop.Sessions;
using Clovent.Desktop.Shared.Shell;
using Clovent.Desktop.Startup;
using Clovent.Desktop.Theming;
using Clovent.Restaurant.Application.ActivityLogs.Commands;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Docking2010.Views;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Clovent.Desktop.Forms.Shell;

/// <summary>
/// The application's main window: a professional DevExpress
/// <see cref="RibbonControl"/> + non-MDI <see cref="DevExpress.XtraBars.Docking2010.DocumentManager"/>/
/// <see cref="DevExpress.XtraBars.Docking2010.Views.Tabbed.TabbedView"/>
/// shell. The layout and ribbon controls are in <c>MainForm.Designer.cs</c>.
/// Runtime ribbon bindings are in <c>MainForm.Ribbon.cs</c>. Every screen opens as a
/// document tab - multiple can stay open at once, and re-navigating to an
/// already-open key activates its existing tab instead of rebuilding it (see
/// <see cref="ShowDocument"/>). Every navigation command routes through one
/// handler, <see cref="NavigationButtonItem_ItemClick"/>, which reads its
/// destination key off <see cref="BarItem.Tag"/> and calls
/// <see cref="INavigationService.NavigateTo"/> - the Control -> Event ->
/// Handler -> Service chain documented in
/// <c>docs/architecture/DesktopShellArchitecture.md</c>. Authorization is
/// unchanged from before this rebuild: <see cref="NavigationMenuBuilder"/>
/// still filters <see cref="INavigationService.RegisteredKeys"/> through
/// <c>IMenuAuthorizationPolicy</c>; this class only decides how to *display*
/// the result (show/hide Ribbon buttons and collapse empty groups/pages).
/// </summary>
public sealed partial class MainForm : RibbonForm, IWorkspaceHost
{
    private readonly INavigationService _navigationService;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ICurrentSession _currentSession;
    private readonly INotificationService _notificationService;
    private readonly IRecentItemsService _recentItemsService;
    private readonly IThemeService _themeService;
    private readonly IApplicationModeNavigator? _applicationModeNavigator;
    private readonly Microsoft.Extensions.Logging.ILogger<MainForm>? _logger;

    private readonly ConditionalWeakTable<Form, object> _iconReadyDialogs = new();
    private readonly Dictionary<string, BaseDocument> _openDocumentsByKey = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The active document's <see cref="BaseForm"/>, if any - subscribed to <see cref="BaseForm.StatusTextChanged"/> so the status bar tracks whichever tab is active.</summary>
    private BaseForm? _activeStatusSource;
    private readonly ISplashScreenService _splashScreenService;
    private bool _isOpeningPos;

    /// <summary>Design-time-only constructor for the Visual Studio WinForms Designer - never used at runtime.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [Obsolete("Designer only", true)]
    public MainForm()
    {
        _navigationService = null!;
        _scopeFactory = null!;
        _currentSession = null!;
        _notificationService = null!;
        _recentItemsService = null!;
        _themeService = null!;
        _splashScreenService = null!;
        _applicationModeNavigator = null;
        _logger = null;

        InitializeComponent();
    }

    /// <summary>Builds the Shell window.</summary>
    public MainForm(
        IThemeService themeService,
        INavigationService navigationService,
        IServiceScopeFactory scopeFactory,
        ICurrentSession currentSession,
        INotificationService notificationService,
        IRecentItemsService recentItemsService,
        ISplashScreenService splashScreenService,
        IApplicationModeNavigator? applicationModeNavigator = null,
        Microsoft.Extensions.Logging.ILogger<MainForm>? logger = null)
    {
        _navigationService = navigationService;
        _scopeFactory = scopeFactory;
        _currentSession = currentSession;
        _notificationService = notificationService;
        _recentItemsService = recentItemsService;
        _themeService = themeService;
        _splashScreenService = splashScreenService;
        _applicationModeNavigator = applicationModeNavigator;
        _logger = logger;

        InitializeComponent();

        if (DesignModeHelper.IsInDesignMode)
            return;

        InitializeRuntime();
    }

    private void ApplyRuntimeIcon()
    {
        try
        {
            var iconPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Resources", "cbos.ico");
            if (System.IO.File.Exists(iconPath))
            {
                Icon = new Icon(iconPath);
            }
            else
            {
                var exePath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exePath) && System.IO.File.Exists(exePath))
                {
                    Icon = Icon.ExtractAssociatedIcon(exePath);
                }
            }
        }
        catch
        {
            // Gracefully ignore icon loading errors
        }
    }

    private void InitializeRuntime()
    {
        ApplyRuntimeIcon();
        InitializeRibbon();

        LocalizationHelper.LocalizeControl(this);

        _tabbedView.DocumentClosing += TabbedView_DocumentClosing;
        _tabbedView.DocumentClosed += TabbedView_DocumentClosed;
        _tabbedView.DocumentActivated += TabbedView_DocumentActivated;

        _notificationService.Changed += NotificationService_Changed;
        RefreshNotificationsButton();
        RefreshRecentMenus();

        if (_themeService is not null)
        {
            themeCombo.Items.Clear();
            foreach (var skin in _themeService.AvailableSkins)
            {
                themeCombo.Items.Add(skin);
            }
            _themeEditItem.EditValue = _themeService.CurrentSkin;
        }

        Shown += ShellForm_Shown;
        Application.Idle += ApplyIconsToBackOfficeDialogs;
    }

    private void ApplyIconsToBackOfficeDialogs(object? sender, EventArgs e)
    {
        if (!Visible || Disposing || IsDisposed)
            return;

        // WinForms also opens app dialogs that have no managed owner. The Back Office shell
        // owns this subscription and the navigator disposes it on switching to Restaurant POS.
        foreach (Form dialog in Application.OpenForms)
        {
            if (ReferenceEquals(dialog, this) || !dialog.Visible || dialog.InvokeRequired ||
                dialog.GetType().Assembly != typeof(MainForm).Assembly)
                continue;

            _iconReadyDialogs.GetValue(dialog, static form =>
            {
                DesktopIcons.ApplyMissingToTree(form);
                return new object();
            });
        }
    }

    private async void ShellForm_Shown(object? sender, EventArgs e)
    {
        if (DesignModeHelper.IsInDesignMode)
            return;

        try
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                await DateTimeDisplayLoader.ConfigureAsync(mediator, scope.ServiceProvider);
            }

            await RefreshNavigationAsync();
            await RefreshAttendanceStatusAsync();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _logger?.LogError(ex, "Failed to initialize Back Office.");
            if (!IsDisposed && !Disposing)
            {
                XtraMessageBox.Show(this, ex.Message, "Back Office", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        finally
        {
            _splashScreenService.Close();
        }
    }

    /// <summary>
    /// Gets the DevExpress SVG image gallery URI for each navigation button key.
    /// Every URI maps to a verified SVG resource in DevExpress ImageResourceCache.
    /// </summary>
    public static string GetNavigationIconUri(string key) => NavigationRegistry.GetIconUri(key);

    /// <summary>
    /// Returns all navigation key-to-icon URI mappings for test verification.
    /// </summary>
    public static IReadOnlyDictionary<string, string> GetNavigationIconMap()
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in NavigationRegistry.AllItems)
        {
            dict[item.Key] = item.IconUri;
        }
        return dict;
    }

    private void NotificationService_Changed(object? sender, EventArgs e) => RefreshNotificationsButton();

    /// <summary>
    /// Shared handler for every navigation <see cref="BarButtonItem"/> built
    /// from <see cref="NavigationRegistry"/>. The
    /// destination key travels on <see cref="BarItem.Tag"/>, the tab caption
    /// travels on the clicked item's own <see cref="BarItem.Caption"/> (set
    /// from the same table row). Unlike the old single-panel Shell, clicking
    /// the page already open is not a no-op here - <see cref="ShowDocument"/>
    /// itself decides "activate the existing tab" vs. "build a new one" per
    /// key, so there is nothing left for this handler to guard against.
    /// </summary>
    private void NavigationButtonItem_ItemClick(object? sender, ItemClickEventArgs e)
    {
        if (e.Item.Tag is not string key)
        {
            return;
        }

        if (string.Equals(key, "pos", StringComparison.OrdinalIgnoreCase))
        {
            _ = OpenRestaurantPosWithGateAsync();
            return;
        }

        _navigationService.NavigateTo(key, e.Item.Caption);
    }

    private void NotificationsButtonItem_ItemClick(object? sender, ItemClickEventArgs e)
    {
        using var form = new NotificationsForm(_notificationService.Notifications);
        form.ShowDialog(this);
    }

    private async void DatabaseSettingsButton_ItemClick(object? sender, ItemClickEventArgs e)
    {
        if (_currentSession.IsAuthenticated && _currentSession.UserId.HasValue)
        {
            var hasPrivileges = await Clovent.Desktop.Authorization.AdministrativePrivilegeChecker.HasAdministrativePrivilegesAsync();
            if (!hasPrivileges)
            {
                DevExpress.XtraEditors.XtraMessageBox.Show(
                    this,
                    "Access Denied: Administrative privileges are required to configure database connection settings.",
                    "Access Denied",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }
        }

        using var dlg = new Clovent.Desktop.Configuration.DatabaseConnectionDialog();
        dlg.ShowDialog(this);
    }

    private void LicenseButton_ItemClick(object? sender, ItemClickEventArgs e)
    {
        using var dlg = new Clovent.Desktop.Licensing.SoftwareRegistrationForm();
        dlg.ShowDialog(this);
    }

    private void DiagnosticsButton_ItemClick(object? sender, ItemClickEventArgs e)
    {
        using var dlg = new Clovent.Desktop.Commissioning.UI.SupportDiagnosticsForm();
        dlg.ShowDialog(this);
    }

    private async void BackupRestoreButton_ItemClick(object? sender, ItemClickEventArgs e)
    {
        if (_currentSession.IsAuthenticated && _currentSession.UserId.HasValue)
        {
            var hasPrivileges = await Clovent.Desktop.Authorization.AdministrativePrivilegeChecker.HasAdministrativePrivilegesAsync();
            if (!hasPrivileges)
            {
                DevExpress.XtraEditors.XtraMessageBox.Show(
                    this,
                    "Access Denied: Administrative privileges are required to manage database backups and restores.",
                    "Access Denied",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }
        }

        using var dlg = new Clovent.Desktop.Commissioning.UI.DatabaseBackupRestoreForm();
        dlg.ShowDialog(this);
    }

    private async void ChangePasswordItem_ItemClick(object? sender, ItemClickEventArgs e) => await ChangePasswordAsync();

    private async void SignOutItem_ItemClick(object? sender, ItemClickEventArgs e) => await SignOutAsync();

    private async void PunchInOutButton_ItemClick(object? sender, ItemClickEventArgs e) => await ToggleOrPromptAttendanceAsync();

    private async void AttendanceStatusItem_ItemClick(object? sender, ItemClickEventArgs e) => await ToggleOrPromptAttendanceAsync();

    private async Task ToggleOrPromptAttendanceAsync()
    {
        if (_currentSession.UserId is not { } userId) return;

        using var scope = _scopeFactory.CreateScope();
        var attendanceService = scope.ServiceProvider.GetRequiredService<Clovent.Restaurant.Application.Attendance.Services.IAttendanceAccessService>();
        var session = await attendanceService.GetOpenSessionAsync(userId);
        if (session != null)
        {
            await OpenPunchOutDialogAsync();
        }
        else
        {
            await OpenPunchInDialogAsync();
        }
    }

    private async Task OpenPunchInDialogAsync()
    {
        if (_currentSession.UserId is not { } userId) return;

        using var scope = _scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var terminalService = scope.ServiceProvider.GetRequiredService<Clovent.Desktop.Restaurant.Services.ITerminalResolutionService>();

        var terminalRes = await terminalService.ResolveCurrentTerminalAsync();
        using var dialog = new Clovent.Desktop.Restaurant.Attendance.PunchInDialog(
            mediator,
            _currentSession,
            terminalRes.BranchId ?? Guid.Empty,
            terminalRes.BranchName,
            terminalRes.TerminalId, terminalRes.WarehouseId);

        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.PunchedIn)
        {
            await RefreshAttendanceStatusAsync();
        }
    }

    private async Task OpenPunchOutDialogAsync()
    {
        if (_currentSession.UserId is not { } userId) return;

        using var scope = _scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var attendanceService = scope.ServiceProvider.GetRequiredService<Clovent.Restaurant.Application.Attendance.Services.IAttendanceAccessService>();
        var terminalService = scope.ServiceProvider.GetRequiredService<Clovent.Desktop.Restaurant.Services.ITerminalResolutionService>();

        var session = await attendanceService.GetOpenSessionAsync(userId);
        if (session == null)
        {
            XtraMessageBox.Show(this, "No active attendance session found.", "Not Punched In", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await RefreshAttendanceStatusAsync();
            return;
        }

        var terminalRes = await terminalService.ResolveCurrentTerminalAsync();
        using var dialog = new Clovent.Desktop.Restaurant.Attendance.PunchOutDialog(
            mediator,
            _currentSession,
            attendanceService,
            session,
            terminalRes.TerminalId);

        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.PunchedOut)
        {
            await RefreshAttendanceStatusAsync();
        }
    }

    /// <summary>
    /// Refreshes the status bar attendance indicator and Punch In/Out button caption for the currently signed-in user.
    /// </summary>
    public async Task RefreshAttendanceStatusAsync()
    {
        if (IsDisposed || Disposing) return;

        if (_currentSession.UserId is not { } userId)
        {
            _attendanceStatusItem.Caption = "○ Not Punched In";
            _punchInOutButton.Caption = "Punch In";
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var attendanceService = scope.ServiceProvider.GetRequiredService<Clovent.Restaurant.Application.Attendance.Services.IAttendanceAccessService>();
            var session = await attendanceService.GetOpenSessionAsync(userId);
            if (IsDisposed || Disposing || _currentSession.UserId != userId) return;

            if (session != null)
            {
                var localTime = Clovent.Desktop.Forms.Base.DateTimeDisplay.FormatTime(session.PunchInAtUtc);
                _attendanceStatusItem.Caption = $"● Punched In · {localTime}";
                _punchInOutButton.Caption = "Punch Out";
                _punchInOutButton.Hint = "Punch out from employee attendance session";
            }
            else
            {
                _attendanceStatusItem.Caption = "○ Not Punched In";
                _punchInOutButton.Caption = "Punch In";
                _punchInOutButton.Hint = "Punch in for employee attendance session";
            }
        }
        catch
        {
            // Best effort status refresh
        }
    }

    private void ThemeEditItem_EditValueChanged(object? sender, EventArgs e)
    {
        if (sender is DevExpress.XtraBars.BarEditItem { EditValue: string skinName })
        {
            _themeService.ApplySkin(skinName);
        }
    }

    /// <summary>
    /// Rebuilds the Ribbon's navigation visibility for the signed-in user:
    /// every <see cref="BarButtonItem"/> in <c>_allNavigationButtons</c>
    /// is shown if <see cref="NavigationMenuBuilder"/> says the user can
    /// view that key, hidden otherwise; a business-area page in
    /// <c>PermissionGatedPages</c> collapses itself once none of its groups
    /// have a visible button left, so a user with zero Catalog permissions
    /// never sees an empty "Catalog" ribbon tab.
    /// </summary>
    private async Task RefreshNavigationAsync()
    {
        if (IsDisposed || Disposing || _currentSession.UserId is not { } userId)
        {
            return;
        }

        // NavigationMenuBuilder depends on IMenuAuthorizationPolicy, which is
        // Scoped (it ultimately needs a Scoped repository/DbContext) - this
        // long-lived Singleton form cannot hold one directly, so it creates
        // a fresh scope each time navigation is (re)built, the same pattern
        // Login/LoginService uses for its own per-call scope.
        using var scope = _scopeFactory.CreateScope();
        var navigationMenuBuilder = scope.ServiceProvider.GetRequiredService<NavigationMenuBuilder>();

        var visibleKeys = new HashSet<string>(await navigationMenuBuilder.GetVisibleMenuKeysAsync(userId), StringComparer.OrdinalIgnoreCase);
        if (!visibleKeys.Contains("backgroundjobs"))
        {
            var featurePolicy = scope.ServiceProvider.GetService<Clovent.Identity.Application.Authorization.IFeatureAuthorizationPolicy>();
            if (featurePolicy != null)
            {
                try
                {
                    if (await featurePolicy.CanUseFeatureAsync(userId, Clovent.Desktop.Sync.SyncAdminFeatureCodes.View))
                    {
                        visibleKeys.Add("backgroundjobs");
                    }
                }
                catch
                {
                    // Fail closed if feature authorization check fails.
                }
            }
        }
        if (IsDisposed || Disposing || _currentSession.UserId != userId) return;

        foreach (var (key, button) in _allNavigationButtons)
        {
            button.Visibility = visibleKeys.Contains(key) ? BarItemVisibility.Always : BarItemVisibility.Never;
        }

        foreach (var group in _navigationGroups)
        {
            group.Visible = group.ItemLinks.Cast<BarItemLink>().Any(link => link.Item.Visibility == BarItemVisibility.Always);
        }

        foreach (var pageName in NavigationPage.PermissionGatedPages)
        {
            if (_pagesByName.TryGetValue(pageName, out var page))
            {
                page.Visible = page.Groups.Cast<RibbonPageGroup>().Any(g => g.Visible);
            }
        }

        LocalizationHelper.LocalizeRibbon(_ribbon);
        this.RightToLeft = LocalizationHelper.IsRtl ? RightToLeft.Yes : RightToLeft.No;
    }

    private void RefreshNotificationsButton() =>
        _notificationsButton.Caption = $"Notifications ({_notificationService.Notifications.Count})";

    private void RefreshRecentMenus()
    {
        PopulateRecentMenu(_recentCompaniesMenu, _recentItemsService.RecentCompanies,
            _recentItemsService.RecordCompanySelected, "No recent companies");
        PopulateRecentMenu(_recentBranchesMenu, _recentItemsService.RecentBranches,
            _recentItemsService.RecordBranchSelected, "No recent branches");
    }

    private void PopulateRecentMenu(BarSubItem menu, IReadOnlyList<string> names,
        Action<string> recordSelection, string emptyCaption)
    {
        var previousItems = menu.ItemLinks.Cast<BarItemLink>().Select(link => link.Item).ToArray();
        menu.ItemLinks.Clear();
        foreach (var previousItem in previousItems)
        {
            previousItem.Dispose();
        }

        if (names.Count == 0)
        {
            var emptyItem = new BarButtonItem { Caption = emptyCaption, Enabled = false };
            _ribbon.Items.Add(emptyItem);
            menu.AddItem(emptyItem);
            return;
        }

        foreach (var name in names)
        {
            var item = new BarButtonItem { Caption = name };
            item.ImageOptions.SvgImage = menu.ImageOptions.SvgImage;
            item.ItemClick += (_, _) => recordSelection(name);
            _ribbon.Items.Add(item);
            menu.AddItem(item);
        }
    }

    /// <summary>
    /// Signs out and returns to the login screen for a different user to
    /// sign in, without exiting the process. <see cref="MainForm"/> is a
    /// DI singleton (required - <c>NavigationService</c> resolves
    /// <see cref="IWorkspaceHost"/>, which maps to this same instance, on
    /// every navigation, not just once), and <c>Program.cs</c>'s startup
    /// sequence only ever calls <c>Application.Run</c> on it once. Calling
    /// <see cref="Form.Close"/> here would therefore end the whole
    /// application's message loop and exit the process instead of returning
    /// to login. Hiding instead of closing, then showing a fresh
    /// <see cref="LoginForm"/> as an owned modal dialog (ordinary modal
    /// dialog usage, unrelated to MDI), keeps this same Shell instance alive
    /// for the next session; only a genuinely cancelled re-login (closing
    /// that dialog without signing in) closes the Shell for real. Open
    /// document tabs are deliberately left as they are across a sign-out -
    /// re-signing in returns to the same tabs rather than losing them.
    /// </summary>
    private async Task SignOutAsync()
    {
        var outgoingUserDisplayName = _currentSession.DisplayName ?? "Unknown";
        var outgoingUserId = _currentSession.UserId;
        var outgoingSessionId = _currentSession.SessionId;

        using (var logScope = _scopeFactory.CreateScope())
        {
            try
            {
                var mediator = logScope.ServiceProvider.GetRequiredService<IMediator>();
                if (outgoingSessionId is { } activeSessionId)
                {
                    await mediator.Send(new Clovent.Authentication.Application.Sessions.Commands.LogOutSessionCommand(activeSessionId));
                }

                await mediator.Send(new RecordActivityCommand("Logout", null, outgoingUserDisplayName, Environment.MachineName));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // Best-effort - see RestaurantPosView.LogActivityAsync's
                // identical reasoning; a logging hiccup shouldn't block
                // signing out.
            }

            if (outgoingUserId is { } prevUserId)
            {
                var cache = logScope.ServiceProvider.GetService<Clovent.Identity.Application.Authorization.IPermissionCache>();
                if (cache is not null)
                {
                    await cache.InvalidateAsync(prevUserId);
                }
            }
        }

        foreach (var doc in _tabbedView.Documents.ToArray())
        {
            _tabbedView.Controller.Close(doc);
        }
        _openDocumentsByKey.Clear();

        _currentSession.SignOut();
        Hide();

        using var scope = _scopeFactory.CreateScope();
        var loginForm = scope.ServiceProvider.GetRequiredService<LoginForm>();
        var signedIn = false;
        loginForm.LoginSucceeded += (_, _) => signedIn = true;
        loginForm.ShowDialog(this);

        if (!signedIn)
        {
            Close();
            return;
        }

        await DateTimeDisplayLoader.ConfigureAsync(scope.ServiceProvider.GetRequiredService<IMediator>(), scope.ServiceProvider);
        if (string.Equals(loginForm.SelectedModuleKey, "pos", StringComparison.OrdinalIgnoreCase))
        {
            var opened = await OpenRestaurantPosWithGateAsync();
            if (opened) return;
        }

        _profileMenu.Caption = _currentSession.DisplayName ?? "Account";
        _userStatusItem.Caption = _currentSession.DisplayName is { } name ? $"Signed in as {name}" : "Not signed in";
        await RefreshNavigationAsync();
        await RefreshAttendanceStatusAsync();
        RefreshRecentMenus();
        RefreshNotificationsButton();
        var lic = Clovent.Desktop.Licensing.LicenseService.CurrentResult;
        if (lic.IsEvaluation)
        {
            Text = $"Clovent Business Operating System [Evaluation Mode - {lic.DaysRemaining} days remaining]";
        }

        if (_currentSession.UserId is { } newUserId)
        {
            var navBuilder = scope.ServiceProvider.GetRequiredService<NavigationMenuBuilder>();
            var visibleKeys = await navBuilder.GetVisibleMenuKeysAsync(newUserId);
            if (visibleKeys.Contains("dashboard", StringComparer.OrdinalIgnoreCase))
            {
                _navigationService.NavigateTo("dashboard", "Dashboard");
            }
        }
        Show();
    }

    /// <summary>
    /// Self-service password change, reachable from the profile menu -
    /// distinct from the admin Reset Password action on
    /// <see cref="Identity.Users.UsersForm"/>, which skips the
    /// current-password check this dialog requires.
    /// </summary>
    private async Task ChangePasswordAsync()
    {
        if (_currentSession.UserId is not { } userId)
        {
            return;
        }

        using var form = new PasswordPromptForm("Change Password", requireCurrentPassword: true);
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        try
        {
            await mediator.Send(new ChangePasswordCommand(userId, form.CurrentPassword, form.NewPassword));
            XtraMessageBox.Show(this, "Password changed.", "Change Password", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(this, ex.Message, "Change Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Updates the status bar's message text.</summary>
    public void SetStatus(string text) => _statusLabel.Caption = text;

    /// <summary>
    /// Opens a document tab for <paramref name="contentFactory"/>'s control,
    /// captioned <paramref name="caption"/>. <paramref name="key"/> identifies
    /// the document for de-duplication: unless
    /// <paramref name="allowMultipleInstances"/> is <see langword="true"/>, an
    /// already-open tab with the same key is activated instead of building a
    /// new one (see <see cref="_openDocumentsByKey"/>). As a special case, a
    /// <paramref name="key"/> of <c>"pos"</c> whose content is a
    /// <see cref="Clovent.Desktop.Restaurant.Orders.RestaurantPosForm"/> is
    /// hosted in its own top-level <see cref="Clovent.Desktop.Restaurant.Orders.RestaurantPosForm"/>
    /// instead of a Shell tab.
    /// </summary>
    public void ShowDocument(string key, string caption, Func<Control> contentFactory, bool allowMultipleInstances = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(contentFactory);

        if (string.Equals(key, "pos", StringComparison.OrdinalIgnoreCase))
        {
            _ = OpenRestaurantPosWithGateAsync();
            return;
        }

        if (!allowMultipleInstances && _openDocumentsByKey.TryGetValue(key, out var existing))
        {
            _tabbedView.ActivateDocument(existing.Control);
            return;
        }

        var content = contentFactory();
        if (content is Form form)
        {
            throw new InvalidOperationException(
                $"Cannot host '{form.GetType().Name}' as a DocumentManager document. " +
                $"In non-MDI mode, documents must inherit from UserControl/XtraUserControl or BaseForm, not Form/XtraForm. " +
                $"Alternatively, open '{form.GetType().Name}' via Show() or ShowDialog().");
        }

        content.Dock = DockStyle.Fill;
        DesktopIcons.ApplyMissingToTree(content);
        LocalizationHelper.LocalizeControl(content);
        BusinessDateFormatter.ApplyDateEditors(content);
        var document = _tabbedView.AddDocument(content, PosStrings.Get(caption));

        if (!allowMultipleInstances)
        {
            _openDocumentsByKey[key] = document;
        }

        _tabbedView.ActivateDocument(document.Control);

        if (content is BaseForm baseForm)
        {
            _ = RunInitialRefreshAsync(baseForm);
        }
    }

    /// <summary>
    /// Closes the document containing the specified control, if currently open.
    /// </summary>
    public void CloseDocument(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);

        var doc = _tabbedView.Documents.FirstOrDefault(d => ReferenceEquals(d.Control, control) || (d.Control is Control c && c.Contains(control)));
        if (doc != null)
        {
            _tabbedView.Controller.Close(doc);
        }
    }

    private static async Task RunInitialRefreshAsync(BaseForm baseForm)
    {
        try
        {
            await baseForm.RefreshAsync();
        }
        catch (Exception ex)
        {
            if (baseForm.IsDisposed || baseForm.Disposing)
            {
                return;
            }
            XtraMessageBox.Show(baseForm, ex.Message, "Refresh", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private readonly HashSet<BaseDocument> _pendingDocumentCloses = [];
    private BaseDocument? _approvedDocumentClose;

    private async void TabbedView_DocumentClosing(object? sender, DocumentCancelEventArgs e)
    {
        var document = e.Document;
        if (ReferenceEquals(_approvedDocumentClose, document) ||
            document.Control is not BaseForm { IsDirty: true } form)
        {
            return;
        }

        e.Cancel = true;
        if (!_pendingDocumentCloses.Add(document))
        {
            return;
        }

        try
        {
            // Let DevExpress finish canceling the original close before requesting another one.
            await Task.Yield();
            if (IsDisposed || Disposing || form.IsDisposed || !await form.ConfirmCloseAsync())
            {
                return;
            }

            if (!IsDisposed && !Disposing && !form.IsDisposed && _tabbedView.Documents.Contains(document))
            {
                _approvedDocumentClose = document;
                try
                {
                    _tabbedView.Controller.Close(document);
                }
                finally
                {
                    _approvedDocumentClose = null;
                }
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _logger?.LogError(ex, "Failed to save a Back Office document before closing.");
            if (!IsDisposed && !Disposing && !form.IsDisposed)
            {
                XtraMessageBox.Show(form, ex.Message, "Save", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        finally
        {
            _pendingDocumentCloses.Remove(document);
        }
    }

    /// <summary>Drops the closed document from <see cref="_openDocumentsByKey"/> so its key can be reopened fresh.</summary>
    private void TabbedView_DocumentClosed(object? sender, DocumentEventArgs e)
    {
        var key = _openDocumentsByKey.FirstOrDefault(pair => ReferenceEquals(pair.Value, e.Document)).Key;
        if (key is not null)
        {
            _openDocumentsByKey.Remove(key);
        }

        if (_tabbedView.Documents.Count == 0 || _tabbedView.ActiveDocument == null)
        {
            if (_activeStatusSource is not null)
            {
                _activeStatusSource.StatusTextChanged -= ActiveDocument_StatusTextChanged;
                _activeStatusSource = null;
            }
            _dashboardRefreshItem.Visibility = BarItemVisibility.Never;
            SetStatus("Ready");
        }
    }

    /// <summary>
    /// Tracks the active tab's status text: <see cref="BaseForm"/> documents
    /// push their own <see cref="BaseForm.StatusText"/> (subscribed here,
    /// unsubscribed from whichever document was active before); anything
    /// else (a not-yet-converted screen) falls back to its tab caption.
    /// Also synchronizes the active RibbonPage to the canonical category of the active document.
    /// </summary>
    private void TabbedView_DocumentActivated(object? sender, DocumentEventArgs e)
    {
        _dashboardRefreshItem.Visibility = e.Document.Control is DashboardView
            ? BarItemVisibility.Always : BarItemVisibility.Never;
        if (_activeStatusSource is not null)
        {
            _activeStatusSource.StatusTextChanged -= ActiveDocument_StatusTextChanged;
            _activeStatusSource = null;
        }

        if (e.Document.Control is BaseForm baseForm)
        {
            _activeStatusSource = baseForm;
            baseForm.StatusTextChanged += ActiveDocument_StatusTextChanged;
            SetStatus(baseForm.StatusText);
        }
        else
        {
            SetStatus($"Viewing: {e.Document.Caption}");
        }

        var activeKey = _openDocumentsByKey.FirstOrDefault(pair => ReferenceEquals(pair.Value, e.Document)).Key;
        if (!string.IsNullOrEmpty(activeKey))
        {
            var targetPageName = NavigationRegistry.GetCanonicalPageForKey(activeKey);
            if (!string.IsNullOrEmpty(targetPageName) && _pagesByName.TryGetValue(targetPageName, out var targetPage))
            {
                if (targetPage.Visible && _ribbon.SelectedPage != targetPage)
                {
                    _ribbon.SelectedPage = targetPage;
                }
            }
        }
    }

    internal async Task RefreshBusinessClockAsync()
    {
        await RefreshAttendanceStatusAsync();
        if (IsDisposed || Disposing) return;
        // Refresh read-only views without disturbing unsaved edits in other documents.
        foreach (var document in _tabbedView.Documents.ToArray())
        {
            if (document.Control is not { IsDisposed: false } view) continue;
            BusinessDateFormatter.ApplyDateEditors(view);
            view.Invalidate(true);
            if (view is DashboardView dashboard)
                await RunInitialRefreshAsync(dashboard);
            else if (view is Clovent.Desktop.Restaurant.Customers.CustomerReceivablesReportView report)
                await report.RefreshBusinessClockAsync();
        }
    }

    private async void DashboardRefreshItem_ItemClick(object? sender, ItemClickEventArgs e)
    {
        if (_tabbedView.ActiveDocument?.Control is DashboardView dashboard)
        {
            await RunInitialRefreshAsync(dashboard);
        }
    }

    private void ActiveDocument_StatusTextChanged(object? sender, EventArgs e)
    {
        if (sender is BaseForm baseForm)
        {
            SetStatus(baseForm.StatusText);
        }
    }

    /// <summary>
    /// Ctrl+S/F5 are handled here, not by each document, because a hosted
    /// <see cref="Control"/> (every <see cref="BaseForm"/> is a
    /// <c>UserControl</c>, never a <c>Form</c> - see that class's doc
    /// comment) does not get its own command-key routing the way a
    /// top-level <see cref="Form"/> does; this Shell is the only place that
    /// can intercept them application-wide and forward to whichever
    /// document is active.
    /// </summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_tabbedView.ActiveDocument?.Control is BaseForm activeForm)
        {
            if (keyData == (Keys.Control | Keys.S))
            {
                _ = RunSaveShortcutAsync(activeForm);
                return true;
            }

            if (keyData == Keys.F5)
            {
                _ = RunInitialRefreshAsync(activeForm);
                return true;
            }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private static async Task RunSaveShortcutAsync(BaseForm baseForm)
    {
        try
        {
            await baseForm.SaveAsync();
        }
        catch (Exception ex)
        {
            if (baseForm.IsDisposed || baseForm.Disposing)
            {
                return;
            }
            XtraMessageBox.Show(baseForm, ex.Message, "Save", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task<bool> OpenRestaurantPosWithGateAsync()
    {
        if (_isOpeningPos || IsDisposed || Disposing)
        {
            return false;
        }

        _isOpeningPos = true;
        try
        {
            if (_scopeFactory is not null)
            {
                using var scope = _scopeFactory.CreateScope();
#if DEBUG && CBOS_QA_DEBUG
                if (_applicationModeNavigator is ApplicationModeNavigator { QaLogin: { Available: true } })
                {
                    if (_currentSession.UserId is not Guid id) return false;
                    var keys = await scope.ServiceProvider.GetRequiredService<NavigationMenuBuilder>().GetVisibleMenuKeysAsync(id);
                    if (!keys.Contains("pos", StringComparer.OrdinalIgnoreCase)) return false;
                }
#endif
                var gate = scope.ServiceProvider.GetService<Clovent.Desktop.Restaurant.Services.IPosEntryGateCoordinator>();
                if (gate is not null)
                {
                    return await gate.EnsureShiftAndOpenPosAsync(this);
                }
            }

            if (_applicationModeNavigator is not null)
            {
                await _applicationModeNavigator.OpenPosAsync();
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Exception occurred during OpenRestaurantPosWithGateAsync.");
            return false;
        }
        finally
        {
            _isOpeningPos = false;
            await RefreshAttendanceStatusAsync();
        }
    }

    /// <inheritdoc/>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _logger?.LogInformation("MAINFORM_HANDLE_CREATED: Thread={ThreadId}, Handle={Handle}", Environment.CurrentManagedThreadId, Handle);
    }

    /// <inheritdoc/>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        _logger?.LogInformation("MAINFORM_CLOSING: Thread={ThreadId}, Reason={Reason}", Environment.CurrentManagedThreadId, e.CloseReason);
    }

    /// <inheritdoc/>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        _logger?.LogInformation("MAINFORM_CLOSED: Thread={ThreadId}, Reason={Reason}", Environment.CurrentManagedThreadId, e.CloseReason);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_activeStatusSource is not null)
            {
                _activeStatusSource.StatusTextChanged -= ActiveDocument_StatusTextChanged;
                _activeStatusSource = null;
            }

            if (_notificationService is not null)
            {
                _notificationService.Changed -= NotificationService_Changed;
            }

            if (_tabbedView is not null)
            {
                _tabbedView.DocumentClosing -= TabbedView_DocumentClosing;
                _tabbedView.DocumentClosed -= TabbedView_DocumentClosed;
                _tabbedView.DocumentActivated -= TabbedView_DocumentActivated;
            }
            Application.Idle -= ApplyIconsToBackOfficeDialogs;
            _openDocumentsByKey.Clear();
            components?.Dispose();
        }

        base.Dispose(disposing);
    }
}
