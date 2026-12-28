using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Docking2010;
using DevExpress.XtraBars.Docking2010.Views;
using DevExpress.XtraBars.Docking2010.Views.Tabbed;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors.Repository;

namespace Clovent.Desktop.Forms.Shell;

partial class MainForm
{
    private IContainer components = null!;
    private RibbonControl _ribbon = null!;
    private RibbonStatusBar _statusBar = null!;
    private DocumentManager _documentManager = null!;
    private TabbedView _tabbedView = null!;
    private BarStaticItem _userStatusItem = null!;
    private BarStaticItem _attendanceStatusItem = null!;
    private BarButtonItem _dashboardRefreshItem = null!;
    private BarStaticItem _statusLabel = null!;

    private RibbonPage _mastersRibbonPage = null!;
    private RibbonPage _inventoryRibbonPage = null!;
    private RibbonPage _posRibbonPage = null!;
    private RibbonPage _managerPanelRibbonPage = null!;
    private RibbonPage _usersRibbonPage = null!;
    private RibbonPage _reportsRibbonPage = null!;
    private RibbonPage _settingsRibbonPage = null!;
    private RibbonPageGroup _mastersWorkspaceGroup = null!;
    private RibbonPageGroup _mastersSessionGroup = null!;
    private RibbonPageGroup _mastersRecentGroup = null!;
    private RibbonPageGroup _mastersNotificationsGroup = null!;
    private RibbonPageGroup _mastersCustomerMastersGroup = null!;
    private RibbonPageGroup _mastersMenuMastersGroup = null!;
    private RibbonPageGroup _mastersProductCatalogGroup = null!;
    private RibbonPageGroup _mastersDiningMastersGroup = null!;
    private RibbonPageGroup _mastersOrganizationMastersGroup = null!;
    private RibbonPageGroup _inventoryWarehousingGroup = null!;
    private RibbonPageGroup _inventoryStockGroup = null!;
    private RibbonPageGroup _inventoryMovementsGroup = null!;
    private RibbonPageGroup _posOperationsGroup = null!;
    private RibbonPageGroup _posOrdersGroup = null!;
    private RibbonPageGroup _posKitchenGroup = null!;
    private RibbonPageGroup _managerPanelFinancialARGroup = null!;
    private RibbonPageGroup _managerPanelOperationsControlsGroup = null!;
    private RibbonPageGroup _usersSecurityGroup = null!;
    private RibbonPageGroup _usersAuditGroup = null!;
    private RibbonPageGroup _reportsSalesGroup = null!;
    private RibbonPageGroup _reportsOperationsGroup = null!;
    private RibbonPageGroup _reportsAnalyticsGroup = null!;
    private RibbonPageGroup _reportsTaxationGroup = null!;
    private RibbonPageGroup _reportsAuditGroup = null!;
    private RibbonPageGroup _settingsBusinessGroup = null!;
    private RibbonPageGroup _settingsFinancialGroup = null!;
    private RibbonPageGroup _settingsPosConfigurationGroup = null!;
    private RibbonPageGroup _settingsTerminalsGroup = null!;
    private RibbonPageGroup _settingsHardwareGroup = null!;
    private RibbonPageGroup _settingsDisplayGroup = null!;
    private RibbonPageGroup _settingsAppearanceGroup = null!;
    private RibbonPageGroup _settingsSystemRegistrationGroup = null!;
    private BarButtonItem _navDashboard = null!;
    private BarButtonItem _navCustomers = null!;
    private BarButtonItem _navCategories = null!;
    private BarButtonItem _navMenuitems = null!;
    private BarButtonItem _navProducts = null!;
    private BarButtonItem _navVariants = null!;
    private BarButtonItem _navBrands = null!;
    private BarButtonItem _navUnits = null!;
    private BarButtonItem _navBarcodes = null!;
    private BarButtonItem _navPrices = null!;
    private BarButtonItem _navDiningareas = null!;
    private BarButtonItem _navTables = null!;
    private BarButtonItem _navOrganizations = null!;
    private BarButtonItem _navCompanies = null!;
    private BarButtonItem _navBranches = null!;
    private BarButtonItem _navDepartments = null!;
    private BarButtonItem _navWarehouses = null!;
    private BarButtonItem _navWarehousestocks = null!;
    private BarButtonItem _navStockadjustments = null!;
    private BarButtonItem _navStocktransfers = null!;
    private BarButtonItem _navInventorytransactions = null!;
    private BarButtonItem _navInventoryreconciliation = null!;
    private BarButtonItem _navPos = null!;
    private BarButtonItem _navRunningorders = null!;
    private BarButtonItem _navHoldorders = null!;
    private BarButtonItem _navOrderhistory = null!;
    private BarButtonItem _navKitchentickets = null!;
    private BarButtonItem _navCustomerreceivables = null!;
    private BarButtonItem _navQuickordertemplates = null!;
    private BarButtonItem _navSmartcombos = null!;
    private BarButtonItem _navRecommendationrules = null!;
    private BarButtonItem _navBranchsync = null!;
    private BarButtonItem _navBackgroundjobs = null!;
    private BarButtonItem _navQuickbooks = null!;
    private BarButtonItem _navPrinterhealth = null!;
    private BarButtonItem _navAuditanalytics = null!;
    private BarButtonItem _navUsers = null!;
    private BarButtonItem _navRoles = null!;
    private BarButtonItem _navActivitylog = null!;
    private BarButtonItem _navEndofday = null!;
    private BarButtonItem _navShifts = null!;
    private BarButtonItem _navUpsellperformance = null!;
    private BarButtonItem _navTaxsummary = null!;
    private BarButtonItem _navRefundreports = null!;
    private BarButtonItem _navBusinesssettings = null!;
    private BarButtonItem _navFiscalyears = null!;
    private BarButtonItem _navCurrencies = null!;
    private BarButtonItem _navTaxprofiles = null!;
    private BarButtonItem _navRestaurantsetup = null!;
    private BarButtonItem _navPaymentmethods = null!;
    private BarButtonItem _navTerminals = null!;
    private BarButtonItem _navPrinters = null!;
    private BarButtonItem _navAppearance = null!;
    private BarSubItem _profileMenu = null!;
    private BarButtonItem _changePasswordItem = null!;
    private BarButtonItem _signOutItem = null!;
    private BarButtonItem _punchInOutButton = null!;
    private BarSubItem _recentCompaniesMenu = null!;
    private BarSubItem _recentBranchesMenu = null!;
    private BarButtonItem _notificationsButton = null!;
    private BarEditItem _themeEditItem = null!;
    private BarEditItem _languageEditItem = null!;
    private BarButtonItem _databaseSettingsButton = null!;
    private BarButtonItem _licenseButton = null!;
    private BarButtonItem _diagnosticsButton = null!;
    private BarButtonItem _backupRestoreButton = null!;
    private RepositoryItemComboBox themeCombo = null!;
    private RepositoryItemComboBox _languageCombo = null!;

    private void InitializeComponent()
    {
        ComponentResourceManager resources = new ComponentResourceManager(typeof(MainForm));
        components = new Container();
        _ribbon = new RibbonControl();
        _userStatusItem = new BarStaticItem();
        _attendanceStatusItem = new BarStaticItem();
        _dashboardRefreshItem = new BarButtonItem();
        _statusLabel = new BarStaticItem();
        _statusBar = new RibbonStatusBar();
        _documentManager = new DocumentManager(components);
        _tabbedView = new TabbedView(components);
        _mastersRibbonPage = new RibbonPage();
        _inventoryRibbonPage = new RibbonPage();
        _posRibbonPage = new RibbonPage();
        _managerPanelRibbonPage = new RibbonPage();
        _usersRibbonPage = new RibbonPage();
        _reportsRibbonPage = new RibbonPage();
        _settingsRibbonPage = new RibbonPage();
        _mastersWorkspaceGroup = new RibbonPageGroup();
        _mastersSessionGroup = new RibbonPageGroup();
        _mastersRecentGroup = new RibbonPageGroup();
        _mastersNotificationsGroup = new RibbonPageGroup();
        _mastersCustomerMastersGroup = new RibbonPageGroup();
        _mastersMenuMastersGroup = new RibbonPageGroup();
        _mastersProductCatalogGroup = new RibbonPageGroup();
        _mastersDiningMastersGroup = new RibbonPageGroup();
        _mastersOrganizationMastersGroup = new RibbonPageGroup();
        _inventoryWarehousingGroup = new RibbonPageGroup();
        _inventoryStockGroup = new RibbonPageGroup();
        _inventoryMovementsGroup = new RibbonPageGroup();
        _posOperationsGroup = new RibbonPageGroup();
        _posOrdersGroup = new RibbonPageGroup();
        _posKitchenGroup = new RibbonPageGroup();
        _managerPanelFinancialARGroup = new RibbonPageGroup();
        _managerPanelOperationsControlsGroup = new RibbonPageGroup();
        _usersSecurityGroup = new RibbonPageGroup();
        _usersAuditGroup = new RibbonPageGroup();
        _reportsSalesGroup = new RibbonPageGroup();
        _reportsOperationsGroup = new RibbonPageGroup();
        _reportsAnalyticsGroup = new RibbonPageGroup();
        _reportsTaxationGroup = new RibbonPageGroup();
        _reportsAuditGroup = new RibbonPageGroup();
        _settingsBusinessGroup = new RibbonPageGroup();
        _settingsFinancialGroup = new RibbonPageGroup();
        _settingsPosConfigurationGroup = new RibbonPageGroup();
        _settingsTerminalsGroup = new RibbonPageGroup();
        _settingsHardwareGroup = new RibbonPageGroup();
        _settingsDisplayGroup = new RibbonPageGroup();
        _settingsAppearanceGroup = new RibbonPageGroup();
        _settingsSystemRegistrationGroup = new RibbonPageGroup();
        _navDashboard = new BarButtonItem();
        _navCustomers = new BarButtonItem();
        _navCategories = new BarButtonItem();
        _navMenuitems = new BarButtonItem();
        _navProducts = new BarButtonItem();
        _navVariants = new BarButtonItem();
        _navBrands = new BarButtonItem();
        _navUnits = new BarButtonItem();
        _navBarcodes = new BarButtonItem();
        _navPrices = new BarButtonItem();
        _navDiningareas = new BarButtonItem();
        _navTables = new BarButtonItem();
        _navOrganizations = new BarButtonItem();
        _navCompanies = new BarButtonItem();
        _navBranches = new BarButtonItem();
        _navDepartments = new BarButtonItem();
        _navWarehouses = new BarButtonItem();
        _navWarehousestocks = new BarButtonItem();
        _navStockadjustments = new BarButtonItem();
        _navStocktransfers = new BarButtonItem();
        _navInventorytransactions = new BarButtonItem();
        _navInventoryreconciliation = new BarButtonItem();
        _navPos = new BarButtonItem();
        _navRunningorders = new BarButtonItem();
        _navHoldorders = new BarButtonItem();
        _navOrderhistory = new BarButtonItem();
        _navKitchentickets = new BarButtonItem();
        _navCustomerreceivables = new BarButtonItem();
        _navQuickordertemplates = new BarButtonItem();
        _navSmartcombos = new BarButtonItem();
        _navRecommendationrules = new BarButtonItem();
        _navBranchsync = new BarButtonItem();
        _navBackgroundjobs = new BarButtonItem();
        _navQuickbooks = new BarButtonItem();
        _navPrinterhealth = new BarButtonItem();
        _navAuditanalytics = new BarButtonItem();
        _navUsers = new BarButtonItem();
        _navRoles = new BarButtonItem();
        _navActivitylog = new BarButtonItem();
        _navEndofday = new BarButtonItem();
        _navShifts = new BarButtonItem();
        _navUpsellperformance = new BarButtonItem();
        _navTaxsummary = new BarButtonItem();
        _navRefundreports = new BarButtonItem();
        _navBusinesssettings = new BarButtonItem();
        _navFiscalyears = new BarButtonItem();
        _navCurrencies = new BarButtonItem();
        _navTaxprofiles = new BarButtonItem();
        _navRestaurantsetup = new BarButtonItem();
        _navPaymentmethods = new BarButtonItem();
        _navTerminals = new BarButtonItem();
        _navPrinters = new BarButtonItem();
        _navAppearance = new BarButtonItem();
        _profileMenu = new BarSubItem();
        _changePasswordItem = new BarButtonItem();
        _signOutItem = new BarButtonItem();
        _punchInOutButton = new BarButtonItem();
        _recentCompaniesMenu = new BarSubItem();
        _recentBranchesMenu = new BarSubItem();
        _notificationsButton = new BarButtonItem();
        _themeEditItem = new BarEditItem();
        _languageEditItem = new BarEditItem();
        _databaseSettingsButton = new BarButtonItem();
        _licenseButton = new BarButtonItem();
        _diagnosticsButton = new BarButtonItem();
        _backupRestoreButton = new BarButtonItem();
        themeCombo = new RepositoryItemComboBox();
        _languageCombo = new RepositoryItemComboBox();
        ((ISupportInitialize)_ribbon).BeginInit();
        ((ISupportInitialize)themeCombo).BeginInit();
        ((ISupportInitialize)_languageCombo).BeginInit();
        ((ISupportInitialize)_documentManager).BeginInit();
        ((ISupportInitialize)_tabbedView).BeginInit();
        SuspendLayout();
        //
        // _ribbon
        //
        _ribbon.ExpandCollapseItem.Id = 4;
        _ribbon.Items.AddRange(new BarItem[] { _userStatusItem, _attendanceStatusItem, _dashboardRefreshItem, _statusLabel, _ribbon.ExpandCollapseItem,
            _navDashboard, _navCustomers, _navCategories, _navMenuitems, _navProducts,
            _navVariants, _navBrands, _navUnits, _navBarcodes, _navPrices,
            _navDiningareas, _navTables, _navOrganizations, _navCompanies, _navBranches,
            _navDepartments, _navWarehouses, _navWarehousestocks, _navStockadjustments, _navStocktransfers,
            _navInventorytransactions, _navInventoryreconciliation, _navPos, _navRunningorders, _navHoldorders, _navOrderhistory,
            _navKitchentickets, _navCustomerreceivables, _navQuickordertemplates, _navSmartcombos, _navRecommendationrules,
            _navBranchsync, _navBackgroundjobs, _navQuickbooks, _navPrinterhealth, _navAuditanalytics, _navUsers,
            _navRoles, _navActivitylog, _navEndofday, _navShifts, _navUpsellperformance,
            _navTaxsummary, _navRefundreports, _navBusinesssettings, _navFiscalyears, _navCurrencies,
            _navTaxprofiles, _navRestaurantsetup, _navPaymentmethods, _navTerminals, _navPrinters,
            _navAppearance, _profileMenu, _changePasswordItem, _signOutItem, _punchInOutButton,
            _recentCompaniesMenu, _recentBranchesMenu, _notificationsButton, _themeEditItem, _languageEditItem,
            _databaseSettingsButton, _licenseButton, _diagnosticsButton, _backupRestoreButton });
        _ribbon.Location = new Point(0, 0);
        _ribbon.MaxItemId = 70;
        _ribbon.Pages.AddRange(new RibbonPage[] { _mastersRibbonPage, _inventoryRibbonPage, _posRibbonPage, _managerPanelRibbonPage, _usersRibbonPage, _reportsRibbonPage, _settingsRibbonPage });
        _ribbon.RepositoryItems.AddRange(new RepositoryItem[] { themeCombo, _languageCombo });
        _ribbon.Name = "_ribbon";
        _ribbon.ShowApplicationButton = DefaultBoolean.False;
        _ribbon.Size = new Size(1364, 58);
        _ribbon.StatusBar = _statusBar;
        //
        // _userStatusItem
        //
        _userStatusItem.Caption = "Not signed in";
        _userStatusItem.Id = 1;
        _userStatusItem.Name = "_userStatusItem";
        //
        // _attendanceStatusItem
        //
        _attendanceStatusItem.Caption = "○ Not Punched In";
        _attendanceStatusItem.Id = 2;
        _attendanceStatusItem.Name = "_attendanceStatusItem";
        //
        // _dashboardRefreshItem
        //
        _dashboardRefreshItem.Caption = "Refresh";
        _dashboardRefreshItem.Id = 69;
        _dashboardRefreshItem.Name = "_dashboardRefreshItem";
        _dashboardRefreshItem.PaintStyle = BarItemPaintStyle.CaptionGlyph;
        //
        // _statusLabel
        //
        _statusLabel.Caption = "Ready";
        _statusLabel.Id = 3;
        _statusLabel.Name = "_statusLabel";
        //
        // _mastersRibbonPage
        _mastersRibbonPage.Name = "_mastersRibbonPage";
        _mastersRibbonPage.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.actions_database")));
        _mastersRibbonPage.ImageOptions.SvgImageSize = new Size(14, 14);
        _mastersRibbonPage.ImageOptions.ImageToTextIndent = 4;
        _mastersRibbonPage.Text = "Masters";
        _mastersRibbonPage.Groups.AddRange(new RibbonPageGroup[] { _mastersWorkspaceGroup, _mastersSessionGroup, _mastersRecentGroup, _mastersNotificationsGroup, _mastersCustomerMastersGroup, _mastersMenuMastersGroup, _mastersProductCatalogGroup, _mastersDiningMastersGroup, _mastersOrganizationMastersGroup });
        // _inventoryRibbonPage
        _inventoryRibbonPage.Name = "_inventoryRibbonPage";
        _inventoryRibbonPage.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.shopping_box")));
        _inventoryRibbonPage.ImageOptions.SvgImageSize = new Size(14, 14);
        _inventoryRibbonPage.ImageOptions.ImageToTextIndent = 4;
        _inventoryRibbonPage.Text = "Inventory";
        _inventoryRibbonPage.Groups.AddRange(new RibbonPageGroup[] { _inventoryWarehousingGroup, _inventoryStockGroup, _inventoryMovementsGroup });
        // _posRibbonPage
        _posRibbonPage.Name = "_posRibbonPage";
        _posRibbonPage.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.shopping_shoppingcart")));
        _posRibbonPage.ImageOptions.SvgImageSize = new Size(14, 14);
        _posRibbonPage.ImageOptions.ImageToTextIndent = 4;
        _posRibbonPage.Text = "POS";
        _posRibbonPage.Groups.AddRange(new RibbonPageGroup[] { _posOperationsGroup, _posOrdersGroup, _posKitchenGroup });
        // _managerPanelRibbonPage
        _managerPanelRibbonPage.Name = "_managerPanelRibbonPage";
        _managerPanelRibbonPage.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.business_briefcase")));
        _managerPanelRibbonPage.ImageOptions.SvgImageSize = new Size(14, 14);
        _managerPanelRibbonPage.ImageOptions.ImageToTextIndent = 4;
        _managerPanelRibbonPage.Text = "Manager Panel";
        _managerPanelRibbonPage.Groups.AddRange(new RibbonPageGroup[] { _managerPanelFinancialARGroup, _managerPanelOperationsControlsGroup });
        // _usersRibbonPage
        _usersRibbonPage.Name = "_usersRibbonPage";
        _usersRibbonPage.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_user")));
        _usersRibbonPage.ImageOptions.SvgImageSize = new Size(14, 14);
        _usersRibbonPage.ImageOptions.ImageToTextIndent = 4;
        _usersRibbonPage.Text = "Users";
        _usersRibbonPage.Groups.AddRange(new RibbonPageGroup[] { _usersSecurityGroup, _usersAuditGroup });
        // _reportsRibbonPage
        _reportsRibbonPage.Name = "_reportsRibbonPage";
        _reportsRibbonPage.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_report")));
        _reportsRibbonPage.ImageOptions.SvgImageSize = new Size(14, 14);
        _reportsRibbonPage.ImageOptions.ImageToTextIndent = 4;
        _reportsRibbonPage.Text = "Reports";
        _reportsRibbonPage.Groups.AddRange(new RibbonPageGroup[] { _reportsSalesGroup, _reportsOperationsGroup, _reportsAnalyticsGroup, _reportsTaxationGroup, _reportsAuditGroup });
        // _settingsRibbonPage
        _settingsRibbonPage.Name = "_settingsRibbonPage";
        _settingsRibbonPage.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.actions_settings")));
        _settingsRibbonPage.ImageOptions.SvgImageSize = new Size(14, 14);
        _settingsRibbonPage.ImageOptions.ImageToTextIndent = 4;
        _settingsRibbonPage.Text = "Settings";
        _settingsRibbonPage.Groups.AddRange(new RibbonPageGroup[] { _settingsBusinessGroup, _settingsFinancialGroup, _settingsPosConfigurationGroup, _settingsTerminalsGroup, _settingsHardwareGroup, _settingsDisplayGroup, _settingsAppearanceGroup, _settingsSystemRegistrationGroup });
        // _mastersWorkspaceGroup
        _mastersWorkspaceGroup.Name = "_mastersWorkspaceGroup";
        _mastersWorkspaceGroup.Text = "Workspace";
        _mastersWorkspaceGroup.AllowTextClipping = false;
        _mastersWorkspaceGroup.ItemLinks.Add(_navDashboard);
        // _mastersSessionGroup
        _mastersSessionGroup.Name = "_mastersSessionGroup";
        _mastersSessionGroup.Text = "Session";
        _mastersSessionGroup.ItemLinks.Add(_profileMenu);
        _mastersSessionGroup.ItemLinks.Add(_punchInOutButton);
        // _mastersRecentGroup
        _mastersRecentGroup.Name = "_mastersRecentGroup";
        _mastersRecentGroup.Text = "Recent";
        _mastersRecentGroup.ItemLinks.Add(_recentCompaniesMenu);
        _mastersRecentGroup.ItemLinks.Add(_recentBranchesMenu);
        // _mastersNotificationsGroup
        _mastersNotificationsGroup.Name = "_mastersNotificationsGroup";
        _mastersNotificationsGroup.Text = "Notifications";
        _mastersNotificationsGroup.ItemLinks.Add(_notificationsButton);
        // _mastersCustomerMastersGroup
        _mastersCustomerMastersGroup.Name = "_mastersCustomerMastersGroup";
        _mastersCustomerMastersGroup.Text = "Customer Masters";
        _mastersCustomerMastersGroup.AllowTextClipping = false;
        _mastersCustomerMastersGroup.ItemLinks.Add(_navCustomers);
        // _mastersMenuMastersGroup
        _mastersMenuMastersGroup.Name = "_mastersMenuMastersGroup";
        _mastersMenuMastersGroup.Text = "Menu Masters";
        _mastersMenuMastersGroup.AllowTextClipping = false;
        _mastersMenuMastersGroup.ItemLinks.Add(_navCategories);
        _mastersMenuMastersGroup.ItemLinks.Add(_navMenuitems);
        // _mastersProductCatalogGroup
        _mastersProductCatalogGroup.Name = "_mastersProductCatalogGroup";
        _mastersProductCatalogGroup.Text = "Product Catalog";
        _mastersProductCatalogGroup.AllowTextClipping = false;
        _mastersProductCatalogGroup.ItemLinks.Add(_navProducts);
        _mastersProductCatalogGroup.ItemLinks.Add(_navVariants);
        _mastersProductCatalogGroup.ItemLinks.Add(_navBrands);
        _mastersProductCatalogGroup.ItemLinks.Add(_navUnits);
        _mastersProductCatalogGroup.ItemLinks.Add(_navBarcodes);
        _mastersProductCatalogGroup.ItemLinks.Add(_navPrices);
        // _mastersDiningMastersGroup
        _mastersDiningMastersGroup.Name = "_mastersDiningMastersGroup";
        _mastersDiningMastersGroup.Text = "Dining Masters";
        _mastersDiningMastersGroup.AllowTextClipping = false;
        _mastersDiningMastersGroup.ItemLinks.Add(_navDiningareas);
        _mastersDiningMastersGroup.ItemLinks.Add(_navTables);
        // _mastersOrganizationMastersGroup
        _mastersOrganizationMastersGroup.Name = "_mastersOrganizationMastersGroup";
        _mastersOrganizationMastersGroup.Text = "Organization Masters";
        _mastersOrganizationMastersGroup.AllowTextClipping = false;
        _mastersOrganizationMastersGroup.ItemLinks.Add(_navOrganizations);
        _mastersOrganizationMastersGroup.ItemLinks.Add(_navCompanies);
        _mastersOrganizationMastersGroup.ItemLinks.Add(_navBranches);
        _mastersOrganizationMastersGroup.ItemLinks.Add(_navDepartments);
        // _inventoryWarehousingGroup
        _inventoryWarehousingGroup.Name = "_inventoryWarehousingGroup";
        _inventoryWarehousingGroup.Text = "Warehousing";
        _inventoryWarehousingGroup.AllowTextClipping = false;
        _inventoryWarehousingGroup.ItemLinks.Add(_navWarehouses);
        // _inventoryStockGroup
        _inventoryStockGroup.Name = "_inventoryStockGroup";
        _inventoryStockGroup.Text = "Stock";
        _inventoryStockGroup.AllowTextClipping = false;
        _inventoryStockGroup.ItemLinks.Add(_navWarehousestocks);
        // _inventoryMovementsGroup
        _inventoryMovementsGroup.Name = "_inventoryMovementsGroup";
        _inventoryMovementsGroup.Text = "Movements";
        _inventoryMovementsGroup.AllowTextClipping = false;
        _inventoryMovementsGroup.ItemLinks.Add(_navStockadjustments);
        _inventoryMovementsGroup.ItemLinks.Add(_navStocktransfers);
        _inventoryMovementsGroup.ItemLinks.Add(_navInventorytransactions);
        _inventoryMovementsGroup.ItemLinks.Add(_navInventoryreconciliation);
        // _posOperationsGroup
        _posOperationsGroup.Name = "_posOperationsGroup";
        _posOperationsGroup.Text = "Operations";
        _posOperationsGroup.AllowTextClipping = false;
        _posOperationsGroup.ItemLinks.Add(_navPos);
        // _posOrdersGroup
        _posOrdersGroup.Name = "_posOrdersGroup";
        _posOrdersGroup.Text = "Orders";
        _posOrdersGroup.AllowTextClipping = false;
        _posOrdersGroup.ItemLinks.Add(_navRunningorders);
        _posOrdersGroup.ItemLinks.Add(_navHoldorders);
        _posOrdersGroup.ItemLinks.Add(_navOrderhistory);
        // _posKitchenGroup
        _posKitchenGroup.Name = "_posKitchenGroup";
        _posKitchenGroup.Text = "Kitchen";
        _posKitchenGroup.AllowTextClipping = false;
        _posKitchenGroup.ItemLinks.Add(_navKitchentickets);
        // _managerPanelFinancialARGroup
        _managerPanelFinancialARGroup.Name = "_managerPanelFinancialARGroup";
        _managerPanelFinancialARGroup.Text = "Financial / A/R";
        _managerPanelFinancialARGroup.AllowTextClipping = false;
        _managerPanelFinancialARGroup.ItemLinks.Add(_navCustomerreceivables);
        // _managerPanelOperationsControlsGroup
        _managerPanelOperationsControlsGroup.Name = "_managerPanelOperationsControlsGroup";
        _managerPanelOperationsControlsGroup.Text = "Operations / Controls";
        _managerPanelOperationsControlsGroup.AllowTextClipping = false;
        _managerPanelOperationsControlsGroup.ItemLinks.Add(_navQuickordertemplates);
        _managerPanelOperationsControlsGroup.ItemLinks.Add(_navSmartcombos);
        _managerPanelOperationsControlsGroup.ItemLinks.Add(_navRecommendationrules);
        _managerPanelOperationsControlsGroup.ItemLinks.Add(_navBranchsync);
        _managerPanelOperationsControlsGroup.ItemLinks.Add(_navBackgroundjobs);
        _managerPanelOperationsControlsGroup.ItemLinks.Add(_navQuickbooks);
        _managerPanelOperationsControlsGroup.ItemLinks.Add(_navPrinterhealth);
        _managerPanelOperationsControlsGroup.ItemLinks.Add(_navAuditanalytics);
        // _usersSecurityGroup
        _usersSecurityGroup.Name = "_usersSecurityGroup";
        _usersSecurityGroup.Text = "Security";
        _usersSecurityGroup.AllowTextClipping = false;
        _usersSecurityGroup.ItemLinks.Add(_navUsers);
        _usersSecurityGroup.ItemLinks.Add(_navRoles);
        // _usersAuditGroup
        _usersAuditGroup.Name = "_usersAuditGroup";
        _usersAuditGroup.Text = "Audit";
        _usersAuditGroup.AllowTextClipping = false;
        _usersAuditGroup.ItemLinks.Add(_navActivitylog);
        // _reportsSalesGroup
        _reportsSalesGroup.Name = "_reportsSalesGroup";
        _reportsSalesGroup.Text = "Sales";
        _reportsSalesGroup.AllowTextClipping = false;
        _reportsSalesGroup.ItemLinks.Add(_navEndofday);
        // _reportsOperationsGroup
        _reportsOperationsGroup.Name = "_reportsOperationsGroup";
        _reportsOperationsGroup.Text = "Operations";
        _reportsOperationsGroup.AllowTextClipping = false;
        _reportsOperationsGroup.ItemLinks.Add(_navShifts);
        // _reportsAnalyticsGroup
        _reportsAnalyticsGroup.Name = "_reportsAnalyticsGroup";
        _reportsAnalyticsGroup.Text = "Analytics";
        _reportsAnalyticsGroup.AllowTextClipping = false;
        _reportsAnalyticsGroup.ItemLinks.Add(_navUpsellperformance);
        // _reportsTaxationGroup
        _reportsTaxationGroup.Name = "_reportsTaxationGroup";
        _reportsTaxationGroup.Text = "Taxation";
        _reportsTaxationGroup.AllowTextClipping = false;
        _reportsTaxationGroup.ItemLinks.Add(_navTaxsummary);
        // _reportsAuditGroup
        _reportsAuditGroup.Name = "_reportsAuditGroup";
        _reportsAuditGroup.Text = "Audit";
        _reportsAuditGroup.AllowTextClipping = false;
        _reportsAuditGroup.ItemLinks.Add(_navRefundreports);
        // _settingsBusinessGroup
        _settingsBusinessGroup.Name = "_settingsBusinessGroup";
        _settingsBusinessGroup.Text = "Business";
        _settingsBusinessGroup.AllowTextClipping = false;
        _settingsBusinessGroup.ItemLinks.Add(_navBusinesssettings);
        // _settingsFinancialGroup
        _settingsFinancialGroup.Name = "_settingsFinancialGroup";
        _settingsFinancialGroup.Text = "Financial";
        _settingsFinancialGroup.AllowTextClipping = false;
        _settingsFinancialGroup.ItemLinks.Add(_navFiscalyears);
        _settingsFinancialGroup.ItemLinks.Add(_navCurrencies);
        _settingsFinancialGroup.ItemLinks.Add(_navTaxprofiles);
        // _settingsPosConfigurationGroup
        _settingsPosConfigurationGroup.Name = "_settingsPosConfigurationGroup";
        _settingsPosConfigurationGroup.Text = "POS Configuration";
        _settingsPosConfigurationGroup.AllowTextClipping = false;
        _settingsPosConfigurationGroup.ItemLinks.Add(_navRestaurantsetup);
        _settingsPosConfigurationGroup.ItemLinks.Add(_navPaymentmethods);
        // _settingsTerminalsGroup
        _settingsTerminalsGroup.Name = "_settingsTerminalsGroup";
        _settingsTerminalsGroup.Text = "Terminals";
        _settingsTerminalsGroup.AllowTextClipping = false;
        _settingsTerminalsGroup.ItemLinks.Add(_navTerminals);
        // _settingsHardwareGroup
        _settingsHardwareGroup.Name = "_settingsHardwareGroup";
        _settingsHardwareGroup.Text = "Hardware";
        _settingsHardwareGroup.AllowTextClipping = false;
        _settingsHardwareGroup.ItemLinks.Add(_navPrinters);
        // _settingsDisplayGroup
        _settingsDisplayGroup.Name = "_settingsDisplayGroup";
        _settingsDisplayGroup.Text = "Display";
        _settingsDisplayGroup.AllowTextClipping = false;
        _settingsDisplayGroup.ItemLinks.Add(_navAppearance);
        // _settingsAppearanceGroup
        _settingsAppearanceGroup.Name = "_settingsAppearanceGroup";
        _settingsAppearanceGroup.Text = "Appearance";
        _settingsAppearanceGroup.ItemLinks.Add(_themeEditItem);
        _settingsAppearanceGroup.ItemLinks.Add(_languageEditItem);
        // _settingsSystemRegistrationGroup
        _settingsSystemRegistrationGroup.Name = "_settingsSystemRegistrationGroup";
        _settingsSystemRegistrationGroup.Text = "System & Registration";
        _settingsSystemRegistrationGroup.ItemLinks.Add(_databaseSettingsButton);
        _settingsSystemRegistrationGroup.ItemLinks.Add(_licenseButton);
        _settingsSystemRegistrationGroup.ItemLinks.Add(_diagnosticsButton);
        _settingsSystemRegistrationGroup.ItemLinks.Add(_backupRestoreButton);
        // _navDashboard
        _navDashboard.Name = "_navDashboard";
        _navDashboard.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.chart")));
        _navDashboard.Caption = "Dashboard";
        _navDashboard.Id = 5;
        _navDashboard.RibbonStyle = RibbonItemStyles.Large;
        _navDashboard.Tag = "dashboard";
        // _navCustomers
        _navCustomers.Name = "_navCustomers";
        _navCustomers.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_customer")));
        _navCustomers.Caption = "Customers";
        _navCustomers.Id = 6;
        _navCustomers.RibbonStyle = RibbonItemStyles.Large;
        _navCustomers.Tag = "customers";
        // _navCategories
        _navCategories.Name = "_navCategories";
        _navCategories.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_category")));
        _navCategories.Caption = "Categories";
        _navCategories.Id = 7;
        _navCategories.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navCategories.Tag = "categories";
        // _navMenuitems
        _navMenuitems.Name = "_navMenuitems";
        _navMenuitems.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_product")));
        _navMenuitems.Caption = "Menu Items";
        _navMenuitems.Id = 8;
        _navMenuitems.RibbonStyle = RibbonItemStyles.Large;
        _navMenuitems.Tag = "menuitems";
        // _navProducts
        _navProducts.Name = "_navProducts";
        _navProducts.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_product")));
        _navProducts.Caption = "Products";
        _navProducts.Id = 9;
        _navProducts.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navProducts.Tag = "products";
        // _navVariants
        _navVariants.Name = "_navVariants";
        _navVariants.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_product_group")));
        _navVariants.Caption = "Product Variants";
        _navVariants.Id = 10;
        _navVariants.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navVariants.Tag = "variants";
        // _navBrands
        _navBrands.Name = "_navBrands";
        _navBrands.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.business_idea")));
        _navBrands.Caption = "Brands";
        _navBrands.Id = 11;
        _navBrands.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navBrands.Tag = "brands";
        // _navUnits
        _navUnits.Name = "_navUnits";
        _navUnits.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.properties")));
        _navUnits.Caption = "Units of Measure";
        _navUnits.Id = 12;
        _navUnits.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navUnits.Tag = "units";
        // _navBarcodes
        _navBarcodes.Name = "_navBarcodes";
        _navBarcodes.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_order")));
        _navBarcodes.Caption = "Barcodes";
        _navBarcodes.Id = 13;
        _navBarcodes.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navBarcodes.Tag = "barcodes";
        // _navPrices
        _navPrices.Name = "_navPrices";
        _navPrices.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_sale")));
        _navPrices.Caption = "Prices";
        _navPrices.Id = 14;
        _navPrices.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navPrices.Tag = "prices";
        // _navDiningareas
        _navDiningareas.Name = "_navDiningareas";
        _navDiningareas.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_organization")));
        _navDiningareas.Caption = "Dining Areas";
        _navDiningareas.Id = 15;
        _navDiningareas.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navDiningareas.Tag = "diningareas";
        // _navTables
        _navTables.Name = "_navTables";
        _navTables.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_department")));
        _navTables.Caption = "Tables";
        _navTables.Id = 16;
        _navTables.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navTables.Tag = "tables";
        // _navOrganizations
        _navOrganizations.Name = "_navOrganizations";
        _navOrganizations.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_organization")));
        _navOrganizations.Caption = "Organizations";
        _navOrganizations.Id = 17;
        _navOrganizations.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navOrganizations.Tag = "organizations";
        // _navCompanies
        _navCompanies.Name = "_navCompanies";
        _navCompanies.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_organization")));
        _navCompanies.Caption = "Companies";
        _navCompanies.Id = 18;
        _navCompanies.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navCompanies.Tag = "companies";
        // _navBranches
        _navBranches.Name = "_navBranches";
        _navBranches.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_department")));
        _navBranches.Caption = "Branches";
        _navBranches.Id = 19;
        _navBranches.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navBranches.Tag = "branches";
        // _navDepartments
        _navDepartments.Name = "_navDepartments";
        _navDepartments.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_department")));
        _navDepartments.Caption = "Departments";
        _navDepartments.Id = 20;
        _navDepartments.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navDepartments.Tag = "departments";
        // _navWarehouses
        _navWarehouses.Name = "_navWarehouses";
        _navWarehouses.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_order")));
        _navWarehouses.Caption = "Warehouses";
        _navWarehouses.Id = 21;
        _navWarehouses.RibbonStyle = RibbonItemStyles.Large;
        _navWarehouses.Tag = "warehouses";
        // _navWarehousestocks
        _navWarehousestocks.Name = "_navWarehousestocks";
        _navWarehousestocks.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_order")));
        _navWarehousestocks.Caption = "Stock On Hand";
        _navWarehousestocks.Id = 22;
        _navWarehousestocks.RibbonStyle = RibbonItemStyles.Large;
        _navWarehousestocks.Tag = "warehousestocks";
        // _navStockadjustments
        _navStockadjustments.Name = "_navStockadjustments";
        _navStockadjustments.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.edit")));
        _navStockadjustments.Caption = "Stock Adjustments";
        _navStockadjustments.Id = 23;
        _navStockadjustments.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navStockadjustments.Tag = "stockadjustments";
        // _navStocktransfers
        _navStocktransfers.Name = "_navStocktransfers";
        _navStocktransfers.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_order")));
        _navStocktransfers.Caption = "Stock Transfers";
        _navStocktransfers.Id = 24;
        _navStocktransfers.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navStocktransfers.Tag = "stocktransfers";
        // _navInventorytransactions
        _navInventorytransactions.Name = "_navInventorytransactions";
        _navInventorytransactions.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_order")));
        _navInventorytransactions.Caption = "Inventory Movements";
        _navInventorytransactions.Id = 25;
        _navInventorytransactions.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navInventorytransactions.Tag = "inventorytransactions";
        // _navInventoryreconciliation
        _navInventoryreconciliation.Name = "_navInventoryreconciliation";
        _navInventoryreconciliation.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_order")));
        _navInventoryreconciliation.Caption = "Inventory Reconciliation";
        _navInventoryreconciliation.Id = 90;
        _navInventoryreconciliation.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navInventoryreconciliation.Tag = "inventoryreconciliation";
        // _navPos
        _navPos.Name = "_navPos";
        _navPos.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_sale")));
        _navPos.Caption = "Restaurant POS";
        _navPos.Id = 26;
        _navPos.RibbonStyle = RibbonItemStyles.Large;
        _navPos.Tag = "pos";
        // _navRunningorders
        _navRunningorders.Name = "_navRunningorders";
        _navRunningorders.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.time")));
        _navRunningorders.Caption = "Running Orders";
        _navRunningorders.Id = 27;
        _navRunningorders.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navRunningorders.Tag = "runningorders";
        // _navHoldorders
        _navHoldorders.Name = "_navHoldorders";
        _navHoldorders.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.close")));
        _navHoldorders.Caption = "Held Orders";
        _navHoldorders.Id = 28;
        _navHoldorders.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navHoldorders.Tag = "holdorders";
        // _navOrderhistory
        _navOrderhistory.Name = "_navOrderhistory";
        _navOrderhistory.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_report")));
        _navOrderhistory.Caption = "Order History";
        _navOrderhistory.Id = 29;
        _navOrderhistory.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navOrderhistory.Tag = "orderhistory";
        // _navKitchentickets
        _navKitchentickets.Name = "_navKitchentickets";
        _navKitchentickets.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_order")));
        _navKitchentickets.Caption = "Kitchen Tickets";
        _navKitchentickets.Id = 30;
        _navKitchentickets.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navKitchentickets.Tag = "kitchentickets";
        // _navCustomerreceivables
        _navCustomerreceivables.Name = "_navCustomerreceivables";
        _navCustomerreceivables.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_sale")));
        _navCustomerreceivables.Caption = "Customer Receivables";
        _navCustomerreceivables.Id = 31;
        _navCustomerreceivables.RibbonStyle = RibbonItemStyles.Large;
        _navCustomerreceivables.Tag = "customerreceivables";
        // _navQuickordertemplates
        _navQuickordertemplates.Name = "_navQuickordertemplates";
        _navQuickordertemplates.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.add")));
        _navQuickordertemplates.Caption = "Quick Order Templates";
        _navQuickordertemplates.Id = 32;
        _navQuickordertemplates.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navQuickordertemplates.Tag = "quickordertemplates";
        // _navSmartcombos
        _navSmartcombos.Name = "_navSmartcombos";
        _navSmartcombos.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.business_idea")));
        _navSmartcombos.Caption = "Smart Combo Builder";
        _navSmartcombos.Id = 33;
        _navSmartcombos.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navSmartcombos.Tag = "smartcombos";
        // _navRecommendationrules
        _navRecommendationrules.Name = "_navRecommendationrules";
        _navRecommendationrules.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.properties")));
        _navRecommendationrules.Caption = "Recommendation Rules";
        _navRecommendationrules.Id = 34;
        _navRecommendationrules.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navRecommendationrules.Tag = "recommendationrules";
        // _navBranchsync
        _navBranchsync.Name = "_navBranchsync";
        _navBranchsync.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.properties")));
        _navBranchsync.Caption = "Branch Sync";
        _navBranchsync.Id = 35;
        _navBranchsync.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navBranchsync.Tag = "branchsync";
        // _navBackgroundjobs
        _navBackgroundjobs.Name = "_navBackgroundjobs";
        _navBackgroundjobs.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.time")));
        _navBackgroundjobs.Caption = "Background Jobs";
        _navBackgroundjobs.Id = 91;
        _navBackgroundjobs.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navBackgroundjobs.Tag = "backgroundjobs";
        // _navQuickbooks
        _navQuickbooks.Name = "_navQuickbooks";
        _navQuickbooks.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_order")));
        _navQuickbooks.Caption = "QuickBooks Sync";
        _navQuickbooks.Id = 36;
        _navQuickbooks.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navQuickbooks.Tag = "quickbooks";
        // _navPrinterhealth
        _navPrinterhealth.Name = "_navPrinterhealth";
        _navPrinterhealth.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.print")));
        _navPrinterhealth.Caption = "Printer Health";
        _navPrinterhealth.Id = 37;
        _navPrinterhealth.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navPrinterhealth.Tag = "printerhealth";
        // _navAuditanalytics
        _navAuditanalytics.Name = "_navAuditanalytics";
        _navAuditanalytics.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.chart")));
        _navAuditanalytics.Caption = "Audit Analytics";
        _navAuditanalytics.Id = 38;
        _navAuditanalytics.RibbonStyle = RibbonItemStyles.Large;
        _navAuditanalytics.Tag = "auditanalytics";
        // _navUsers
        _navUsers.Name = "_navUsers";
        _navUsers.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_user")));
        _navUsers.Caption = "Users";
        _navUsers.Id = 39;
        _navUsers.RibbonStyle = RibbonItemStyles.Large;
        _navUsers.Tag = "users";
        // _navRoles
        _navRoles.Name = "_navRoles";
        _navRoles.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_role")));
        _navRoles.Caption = "Roles";
        _navRoles.Id = 40;
        _navRoles.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navRoles.Tag = "roles";
        // _navActivitylog
        _navActivitylog.Name = "_navActivitylog";
        _navActivitylog.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_report")));
        _navActivitylog.Caption = "Activity Log";
        _navActivitylog.Id = 41;
        _navActivitylog.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navActivitylog.Tag = "activitylog";
        // _navEndofday
        _navEndofday.Name = "_navEndofday";
        _navEndofday.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_report")));
        _navEndofday.Caption = "Sales Summary";
        _navEndofday.Id = 42;
        _navEndofday.RibbonStyle = RibbonItemStyles.Large;
        _navEndofday.Tag = "endofday";
        // _navShifts
        _navShifts.Name = "_navShifts";
        _navShifts.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.time")));
        _navShifts.Caption = "Shift History";
        _navShifts.Id = 43;
        _navShifts.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navShifts.Tag = "shifts";
        // _navUpsellperformance
        _navUpsellperformance.Name = "_navUpsellperformance";
        _navUpsellperformance.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.chart")));
        _navUpsellperformance.Caption = "Upsell Performance";
        _navUpsellperformance.Id = 44;
        _navUpsellperformance.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navUpsellperformance.Tag = "upsellperformance";
        // _navTaxsummary
        _navTaxsummary.Name = "_navTaxsummary";
        _navTaxsummary.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_report")));
        _navTaxsummary.Caption = "Tax Summary";
        _navTaxsummary.Id = 45;
        _navTaxsummary.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navTaxsummary.Tag = "taxsummary";
        // _navRefundreports
        _navRefundreports.Name = "_navRefundreports";
        _navRefundreports.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_report")));
        _navRefundreports.Caption = "Refund Audit";
        _navRefundreports.Id = 46;
        _navRefundreports.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navRefundreports.Tag = "refundreports";
        // _navBusinesssettings
        _navBusinesssettings.Name = "_navBusinesssettings";
        _navBusinesssettings.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.properties")));
        _navBusinesssettings.Caption = "Business Settings";
        _navBusinesssettings.Id = 47;
        _navBusinesssettings.RibbonStyle = RibbonItemStyles.Large;
        _navBusinesssettings.Tag = "businesssettings";
        // _navFiscalyears
        _navFiscalyears.Name = "_navFiscalyears";
        _navFiscalyears.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.time")));
        _navFiscalyears.Caption = "Fiscal Years";
        _navFiscalyears.Id = 48;
        _navFiscalyears.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navFiscalyears.Tag = "fiscalyears";
        // _navCurrencies
        _navCurrencies.Name = "_navCurrencies";
        _navCurrencies.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_sale")));
        _navCurrencies.Caption = "Currencies";
        _navCurrencies.Id = 49;
        _navCurrencies.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navCurrencies.Tag = "currencies";
        // _navTaxprofiles
        _navTaxprofiles.Name = "_navTaxprofiles";
        _navTaxprofiles.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_sale")));
        _navTaxprofiles.Caption = "Tax Profiles";
        _navTaxprofiles.Id = 50;
        _navTaxprofiles.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navTaxprofiles.Tag = "taxprofiles";
        // _navRestaurantsetup
        _navRestaurantsetup.Name = "_navRestaurantsetup";
        _navRestaurantsetup.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.properties")));
        _navRestaurantsetup.Caption = "POS Setup";
        _navRestaurantsetup.Id = 51;
        _navRestaurantsetup.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navRestaurantsetup.Tag = "restaurantsetup";
        // _navPaymentmethods
        _navPaymentmethods.Name = "_navPaymentmethods";
        _navPaymentmethods.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_sale")));
        _navPaymentmethods.Caption = "Payment Methods";
        _navPaymentmethods.Id = 52;
        _navPaymentmethods.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navPaymentmethods.Tag = "paymentmethods";
        // _navTerminals
        _navTerminals.Name = "_navTerminals";
        _navTerminals.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.properties")));
        _navTerminals.Caption = "Terminals";
        _navTerminals.Id = 53;
        _navTerminals.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navTerminals.Tag = "terminals";
        // _navPrinters
        _navPrinters.Name = "_navPrinters";
        _navPrinters.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.print")));
        _navPrinters.Caption = "Printers";
        _navPrinters.Id = 54;
        _navPrinters.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navPrinters.Tag = "printers";
        // _navAppearance
        _navAppearance.Name = "_navAppearance";
        _navAppearance.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.properties")));
        _navAppearance.Caption = "Appearance";
        _navAppearance.Id = 55;
        _navAppearance.RibbonStyle = RibbonItemStyles.SmallWithText;
        _navAppearance.Tag = "appearance";
        // _profileMenu
        _profileMenu.Name = "_profileMenu";
        _profileMenu.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_user")));
        _profileMenu.Caption = "Administrator";
        _profileMenu.Id = 56;
        _profileMenu.LinksPersistInfo.Add(new LinkPersistInfo(_changePasswordItem));
        _profileMenu.LinksPersistInfo.Add(new LinkPersistInfo(_signOutItem));
        // _changePasswordItem
        _changePasswordItem.Name = "_changePasswordItem";
        _changePasswordItem.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_role")));
        _changePasswordItem.Caption = "Change Password";
        _changePasswordItem.Id = 57;
        // _signOutItem
        _signOutItem.Name = "_signOutItem";
        _signOutItem.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.close")));
        _signOutItem.Caption = "Sign Out";
        _signOutItem.Id = 58;
        // _punchInOutButton
        _punchInOutButton.Name = "_punchInOutButton";
        _punchInOutButton.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.time")));
        _punchInOutButton.Caption = "Punch In";
        _punchInOutButton.Id = 59;
        // _recentCompaniesMenu
        _recentCompaniesMenu.Name = "_recentCompaniesMenu";
        _recentCompaniesMenu.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_organization")));
        _recentCompaniesMenu.Caption = "Recent Companies";
        _recentCompaniesMenu.Id = 60;
        // _recentBranchesMenu
        _recentBranchesMenu.Name = "_recentBranchesMenu";
        _recentBranchesMenu.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_department")));
        _recentBranchesMenu.Caption = "Recent Branches";
        _recentBranchesMenu.Id = 61;
        // _notificationsButton
        _notificationsButton.Name = "_notificationsButton";
        _notificationsButton.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_report")));
        _notificationsButton.Caption = "Notifications (0)";
        _notificationsButton.Id = 62;
        // _themeEditItem
        _themeEditItem.Name = "_themeEditItem";
        _themeEditItem.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.properties")));
        _themeEditItem.Caption = "Theme";
        _themeEditItem.EditWidth = 160;
        _themeEditItem.Id = 63;
        _themeEditItem.Edit = themeCombo;
        _themeEditItem.EditValue = "The Bezier";
        // _languageEditItem
        _languageEditItem.Name = "_languageEditItem";
        _languageEditItem.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.language")));
        _languageEditItem.Caption = "Language";
        _languageEditItem.EditWidth = 175;
        _languageEditItem.Id = 64;
        _languageEditItem.Edit = _languageCombo;
        _languageEditItem.EditValue = "English (United States)";
        // _databaseSettingsButton
        _databaseSettingsButton.Name = "_databaseSettingsButton";
        _databaseSettingsButton.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.actions_database")));
        _databaseSettingsButton.Caption = "Database Settings";
        _databaseSettingsButton.Id = 65;
        _databaseSettingsButton.RibbonStyle = RibbonItemStyles.SmallWithText;
        // _licenseButton
        _licenseButton.Name = "_licenseButton";
        _licenseButton.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.bo_security_permission")));
        _licenseButton.Caption = "Registration & License";
        _licenseButton.Id = 66;
        _licenseButton.RibbonStyle = RibbonItemStyles.Large;
        // _diagnosticsButton
        _diagnosticsButton.Name = "_diagnosticsButton";
        _diagnosticsButton.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.support")));
        _diagnosticsButton.Caption = "System Diagnostics";
        _diagnosticsButton.Id = 67;
        _diagnosticsButton.RibbonStyle = RibbonItemStyles.SmallWithText;
        // _backupRestoreButton
        _backupRestoreButton.Name = "_backupRestoreButton";
        _backupRestoreButton.ImageOptions.SvgImage = ((DevExpress.Utils.Svg.SvgImage)(resources.GetObject("RibbonIcon.actions_database")));
        _backupRestoreButton.Caption = "Backup & Restore";
        _backupRestoreButton.Id = 68;
        _backupRestoreButton.RibbonStyle = RibbonItemStyles.SmallWithText;
        // themeCombo
        themeCombo.Name = "themeCombo";
        themeCombo.Items.AddRange(new object[] { "Office 2019 Colorful", "Basic", "The Bezier" });
        // _languageCombo
        _languageCombo.Name = "_languageCombo";
        _languageCombo.Items.AddRange(new object[] { "English (United States)", "Español", "Français" });
        // _statusBar
        //
        _statusBar.ItemLinks.Add(_recentCompaniesMenu);
        _statusBar.ItemLinks.Add(_recentBranchesMenu);
        _statusBar.ItemLinks.Add(_userStatusItem);
        _statusBar.ItemLinks.Add(_attendanceStatusItem);
        _statusBar.ItemLinks.Add(_dashboardRefreshItem);
        _statusBar.ItemLinks.Add(_statusLabel);
        _statusBar.Location = new Point(0, 775);
        _statusBar.Name = "_statusBar";
        _statusBar.Ribbon = _ribbon;
        _statusBar.Size = new Size(1364, 24);
        //
        // _documentManager
        //
        _documentManager.ContainerControl = this;
        _documentManager.MenuManager = _ribbon;
        _documentManager.View = _tabbedView;
        _documentManager.ViewCollection.AddRange(new BaseView[] { _tabbedView });
        //
        // MainForm
        //
        ClientSize = new Size(1364, 799);
        Controls.Add(_ribbon);
        Controls.Add(_statusBar);
        MinimumSize = new Size(1024, 640);
        Name = "MainForm";
        Ribbon = _ribbon;
        StartPosition = FormStartPosition.CenterScreen;
        StatusBar = _statusBar;
        Text = "Clovent Business Operating System";
        ((ISupportInitialize)_ribbon).EndInit();
        ((ISupportInitialize)themeCombo).EndInit();
        ((ISupportInitialize)_languageCombo).EndInit();
        ((ISupportInitialize)_documentManager).EndInit();
        ((ISupportInitialize)_tabbedView).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }
}
