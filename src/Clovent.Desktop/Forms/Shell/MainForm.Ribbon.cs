using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Navigation;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;

namespace Clovent.Desktop.Forms.Shell;

public sealed partial class MainForm
{
    private readonly Dictionary<string, RibbonPage> _pagesByName = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(string Key, BarButtonItem Button)> _allNavigationButtons = [];
    private readonly HashSet<RibbonPageGroup> _navigationGroups = [];

    private void InitializeRibbon()
    {
        DesktopStyle.ApplyRibbonTypography(_ribbon, _statusBar);
        BindNavigation();
        BindShellCommands();

        _userStatusItem.Caption = _currentSession.DisplayName is { } name ? $"Signed in as {name}" : "Not signed in";
        _attendanceStatusItem.ItemClick += AttendanceStatusItem_ItemClick;
        _dashboardRefreshItem.ImageOptions.SvgImage = DevExpress.Images.ImageResourceCache.Default.GetSvgImage(DesktopIcons.Refresh);
        _dashboardRefreshItem.Visibility = BarItemVisibility.Never;
        _dashboardRefreshItem.ItemClick += DashboardRefreshItem_ItemClick;
        _ribbon.SelectedPage = _mastersRibbonPage;
    }

    private void BindNavigation()
    {
        _pagesByName.Add(NavigationPage.Masters, _mastersRibbonPage);
        _pagesByName.Add(NavigationPage.Inventory, _inventoryRibbonPage);
        _pagesByName.Add(NavigationPage.Pos, _posRibbonPage);
        _pagesByName.Add(NavigationPage.ManagerPanel, _managerPanelRibbonPage);
        _pagesByName.Add(NavigationPage.Users, _usersRibbonPage);
        _pagesByName.Add(NavigationPage.Reports, _reportsRibbonPage);
        _pagesByName.Add(NavigationPage.Settings, _settingsRibbonPage);

        var registeredKeys = NavigationRegistry.AllItems.Select(item => item.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (pageKey, page) in _pagesByName)
        {
            foreach (RibbonPageGroup group in page.Groups)
            {
                foreach (BarItemLink link in group.ItemLinks)
                {
                    if (link.Item is not BarButtonItem { Tag: string key } button)
                        continue;

                    _navigationGroups.Add(group);
                    button.Visibility = BarItemVisibility.Never;
                    if (!registeredKeys.Contains(key))
                        continue;

                    button.ItemClick += NavigationButtonItem_ItemClick;
                    _allNavigationButtons.Add((key, button));
                }

                if (_navigationGroups.Contains(group))
                    group.Visible = false;
            }

            if (NavigationPage.PermissionGatedPages.Contains(pageKey))
                page.Visible = false;
        }
    }

    private void BindShellCommands()
    {
        _profileMenu.Caption = _currentSession.DisplayName ?? _profileMenu.Caption;
        _changePasswordItem.ItemClick += ChangePasswordItem_ItemClick;
        _signOutItem.ItemClick += SignOutItem_ItemClick;
        _punchInOutButton.ItemClick += PunchInOutButton_ItemClick;
        _notificationsButton.ItemClick += NotificationsButtonItem_ItemClick;
        _databaseSettingsButton.ItemClick += DatabaseSettingsButton_ItemClick;
        _licenseButton.ItemClick += LicenseButton_ItemClick;
        _diagnosticsButton.ItemClick += DiagnosticsButton_ItemClick;
        _backupRestoreButton.ItemClick += BackupRestoreButton_ItemClick;
        _themeEditItem.EditValueChanged += ThemeEditItem_EditValueChanged;
    }
}
