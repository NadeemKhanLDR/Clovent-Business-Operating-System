using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Clovent.Desktop.MasterData;

namespace Clovent.Desktop.Restaurant.Orders;

partial class RestaurantPosForm
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>Clean up any resources being used.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DisposeManagedResources();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private TableLayoutPanel _quickOrdersStrip;
    private SimpleButton _quickOrdersToggle;
    private FlowLayoutPanel _quickOrdersFlowPanel;
    private SimpleButton _btnGridView;
    private SimpleButton _btnListView;
    private FlowLayoutPanel _togglePanel;
    private Panel _productViewport;
    private FlowLayoutPanel _productListFlow;
    private TableLayoutPanel _paginationPanel;
    private LabelControl _lblPageInfo;
    private TableLayoutPanel _pnlPageButtons;
    private TableLayoutPanel _pageNumbers;
    private SimpleButton _btnPrevPage;
    private SimpleButton _btnNextPage;
    private TableLayoutPanel _tlpBody;
    private Panel _sidebarPanel;
    private Panel sidebarBorder;
    private TableLayoutPanel _tlpSidebar;
    private Panel pnlSidebarHeader;
    private TableLayoutPanel tlpHeaderLayout;
    private SimpleButton _btnToggleActiveOrders;
    private DevExpress.XtraEditors.ComboBoxEdit _cboSidebarFilter;
    private Panel sidebarHeaderDivider;
    private FlowLayoutPanel _sidebarOrdersFlow;
    private TableLayoutPanel _headerTable;
    private TableLayoutPanel _headerActions;
    private LabelControl lblBrand;
    private Panel headerBorder;
    private TableLayoutPanel _tlpCenterRows;
    private Panel pnlFoodiesMenuHeader;
    private LabelControl _lblFoodiesMenuHeader;
    private Panel _categoriesScrollContainer;
    private TableLayoutPanel tlpCategories;
    private SimpleButton _btnCategoriesScrollLeft;
    private SimpleButton _btnCategoriesScrollRight;
    private Panel pnlCategoryButtonsWrapper;
    private LabelControl _lblSummarySubtotal;
    private LabelControl _lblSummaryDiscount;
    private LabelControl _lblSummaryTax;
    private LabelControl _lblSummaryService;
    private LabelControl _lblSummaryTotalPayable;
    private LabelControl _lblCartOrderNo;
    private LabelControl _lblOrderedItemsHeader;
    private Panel _pnlOrderedItemsContainer;
    private TableLayoutPanel tlpCartActions;
    private TableLayoutPanel tlpSummary;
    private TableLayoutPanel pnlRightBottomActions;
    private TableLayoutPanel pnlHoldRecallRow;
    private TableLayoutPanel pnlCheckoutRow;
    private SimpleButton _checkoutPrintButton;
    private SimpleButton _placeOrderButton;
    private Panel customerSeparator;
    private TableLayoutPanel pnlCartHeaderCombined;
    private LookUpEdit _paymentMethodLookup;
    private TableLayoutPanel pnlCashModule;
    private TableLayoutPanel _tlpRightRows;
    private LabelControl lblSummarySubtotalText;
    private LabelControl lblSummaryDiscountText;
    private LabelControl lblSummaryTaxText;
    private LabelControl lblSummaryServiceChargeText;
    private LabelControl lblTotalPayableText;
    private LabelControl lblBalanceDueText;
    private TablePickerEdit _tablePicker;
    private SimpleButton _newDiningButton;
    private SimpleButton _newDeliveryButton;

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        _quickOrdersStrip = new TableLayoutPanel();
        _quickOrdersToggle = new SimpleButton();
        _quickOrdersFlowPanel = new FlowLayoutPanel();
        _btnGridView = new SimpleButton();
        _btnListView = new SimpleButton();
        _togglePanel = new FlowLayoutPanel();
        _productViewport = new Panel();
        _productTilesFlow = new TableLayoutPanel();
        _productListFlow = new FlowLayoutPanel();
        _tilesEmptyLabel = new LabelControl();
        _paginationPanel = new TableLayoutPanel();
        _lblPageInfo = new LabelControl();
        _pnlPageButtons = new TableLayoutPanel();
        _btnPrevPage = new SimpleButton();
        _pageNumbers = new TableLayoutPanel();
        _btnNextPage = new SimpleButton();
        _tlpBody = new TableLayoutPanel();
        _sidebarPanel = new Panel();
        sidebarBorder = new Panel();
        _tlpSidebar = new TableLayoutPanel();
        pnlSidebarHeader = new Panel();
        tlpHeaderLayout = new TableLayoutPanel();
        _btnToggleActiveOrders = new SimpleButton();
        _cboSidebarFilter = new ComboBoxEdit();
        sidebarHeaderDivider = new Panel();
        _sidebarOrdersFlow = new FlowLayoutPanel();
        pnlProducts = new PanelControl();
        _tlpCenterRows = new TableLayoutPanel();
        pnlFoodiesMenuHeader = new Panel();
        _lblFoodiesMenuHeader = new LabelControl();
        _categoriesScrollContainer = new Panel();
        tlpCategories = new TableLayoutPanel();
        _btnCategoriesScrollLeft = new SimpleButton();
        pnlCategoryButtonsWrapper = new Panel();
        _categoryButtonsPanel = new FlowLayoutPanel();
        _btnCategoriesScrollRight = new SimpleButton();
        pnlCurrentOrder = new PanelControl();
        _tlpRightRows = new TableLayoutPanel();
        pnlOrderContext = new Panel();
        tlpOrderContext = new TableLayoutPanel();
        _customerContainer = new TableLayoutPanel();
        _customerPicker = new SearchLookUpEdit();
        _newCustomerButton = new SimpleButton();
        customerSeparator = new Panel();
        pnlCartHeaderCombined = new TableLayoutPanel();
        _tablePicker = new TablePickerEdit();
        _lblCartOrderNo = new LabelControl();
        _lblOrderedItemsHeader = new LabelControl();
        _pnlOrderedItemsContainer = new Panel();
        _lineGrid = new GridControl();
        _lineContextMenu = new ContextMenuStrip(components);
        _lineMenuEditQuantity = new ToolStripMenuItem();
        _lineMenuEditNotes = new ToolStripMenuItem();
        _lineMenuOverridePrice = new ToolStripMenuItem();
        _lineMenuSeparator = new ToolStripSeparator();
        _lineMenuVoidLine = new ToolStripMenuItem();
        _lineMenuRemoveLine = new ToolStripMenuItem();
        _lineGridView = new GridView();
        _lineGridColumnName = new GridColumn();
        _lineGridColumnQuantity = new GridColumn();
        _lineGridColumnUnitPrice = new GridColumn();
        _lineGridColumnLineTotal = new GridColumn();
        _lineGridColumnNotes = new GridColumn();
        _lineGridColumnRemove = new GridColumn();
        _lineRemoveEdit = new DevExpress.XtraEditors.Repository.RepositoryItemButtonEdit();
        pnlCartActions = new TableLayoutPanel();
        tlpCartActions = new TableLayoutPanel();
        _decreaseQuantityButton = new SimpleButton();
        _increaseQuantityButton = new SimpleButton();
        _editQuantityButton = new SimpleButton();
        _editLineNotesButton = new SimpleButton();
        _overridePriceButton = new SimpleButton();
        _voidLineButton = new SimpleButton();
        _removeLineButton = new SimpleButton();
        pnlTotals = new Panel();
        tlpSummary = new TableLayoutPanel();
        lblSummarySubtotalText = new LabelControl();
        _lblSummarySubtotal = new LabelControl();
        lblSummaryDiscountText = new LabelControl();
        _lblSummaryDiscount = new LabelControl();
        lblSummaryTaxText = new LabelControl();
        _lblSummaryTax = new LabelControl();
        lblSummaryServiceChargeText = new LabelControl();
        _lblSummaryService = new LabelControl();
        lblTotalPayableText = new LabelControl();
        _lblSummaryTotalPayable = new LabelControl();
        lblBalanceDueText = new LabelControl();
        _paymentBalanceLabel = new LabelControl();
        pnlPaymentMethods = new TableLayoutPanel();
        _methodsHeaderLabel = new LabelControl();
        _paymentMethodLookup = new LookUpEdit();
        pnlAmountTendered = new TableLayoutPanel();
        _amountTitleLabel = new LabelControl();
        _amountEdit = new TextEdit();
        _exactAmountButton = new SimpleButton();
        _changeTitleLabel = new LabelControl();
        _changeValueLabel = new LabelControl();
        pnlCashModule = new TableLayoutPanel();
        pnlKeypad = new TableLayoutPanel();
        _keypad7Button = new SimpleButton();
        _keypad8Button = new SimpleButton();
        _keypad9Button = new SimpleButton();
        _keypad4Button = new SimpleButton();
        _keypad5Button = new SimpleButton();
        _keypad6Button = new SimpleButton();
        _keypad1Button = new SimpleButton();
        _keypad2Button = new SimpleButton();
        _keypad3Button = new SimpleButton();
        _keypadDecimalButton = new SimpleButton();
        _keypad0Button = new SimpleButton();
        _keypadBackspaceButton = new SimpleButton();
        _keypadClearButton = new SimpleButton();
        pnlQuickCash = new TableLayoutPanel();
        _quickCash100Button = new SimpleButton();
        _quickCash200Button = new SimpleButton();
        _quickCash500Button = new SimpleButton();
        _quickCash1000Button = new SimpleButton();
        _quickCash2000Button = new SimpleButton();
        _quickCash5000Button = new SimpleButton();
        pnlRightBottomActions = new TableLayoutPanel();
        pnlHoldRecallRow = new TableLayoutPanel();
        _holdButton = new SimpleButton();
        _recallButton = new SimpleButton();
        _clearButton = new SimpleButton();
        pnlCheckoutRow = new TableLayoutPanel();
        _recordButton = new SimpleButton();
        _splitPaymentButton = new SimpleButton();
        _checkoutPrintButton = new SimpleButton();
        _placeOrderButton = new SimpleButton();
        _headerTable = new TableLayoutPanel();
        lblBrand = new LabelControl();
        _newDiningButton = new SimpleButton();
        _newTakeAwayButton = new SimpleButton();
        _newDeliveryButton = new SimpleButton();
        _productSearchEdit = new TextEdit();
        _orderStatusLabel = new LabelControl();
        _cancelOrderButton = new SimpleButton();
        _headerActions = new TableLayoutPanel();
        _cashierLabel = new LabelControl();
        _paymentHistoryButton = new SimpleButton();
        _moreActionsButton = new SimpleButton();
        _operationsButton = new SimpleButton();
        _logoutButton = new SimpleButton();
        headerBorder = new Panel();
        pnlHeader = new PanelControl();
        tlpHeader = new TableLayoutPanel();
        _logoLabel = new LabelControl();
        _orderTypeButtonsFlow = new FlowLayoutPanel();
        _actionsButtonsFlow = new FlowLayoutPanel();
        _refreshButton = new SimpleButton();
        _printBillButton = new SimpleButton();
        pnlPayment = new PanelControl();
        tlpPayment = new TableLayoutPanel();
        _methodButtonsFlow = new FlowLayoutPanel();
        _amountContainerLayout = new TableLayoutPanel();
        pnlCart = new Panel();
        flowCartActions = new FlowLayoutPanel();
        tlpTotals = new TableLayoutPanel();
        pnlTotalsRow1 = new TableLayoutPanel();
        _subtotalLabel = new LabelControl();
        _discountLabel = new LabelControl();
        _taxLabel = new LabelControl();
        _serviceChargeLabel = new LabelControl();
        _grandTotalLabel = new LabelControl();
        _totalsDividerPanel = new Panel();
        pnlTotalsRow2 = new TableLayoutPanel();
        _paidLabel = new LabelControl();
        _balanceLabel = new LabelControl();
        _lifecycleFlow = new FlowLayoutPanel();
        _resumeButton = new SimpleButton();
        _sendToKitchenButton = new SimpleButton();
        _completeButton = new SimpleButton();
        _voidOrderButton = new SimpleButton();
        _reopenButton = new SimpleButton();
        _customerDetailsLabel = new LabelControl();
        pnlSearch = new Panel();
        tlpSearch = new TableLayoutPanel();
        _addQuantityEdit = new SpinEdit();
        _barcodeEdit = new TextEdit();
        _addByBarcodeButton = new SimpleButton();
        _categorySortFlow = new FlowLayoutPanel();
        _sortByNameButton = new SimpleButton();
        _sortByColorButton = new SimpleButton();
        _allCategoriesButton = new SimpleButton();
        tlpMain = new TableLayoutPanel();
        _customerPickerColumnCode = new GridColumn();
        _customerPickerColumnName = new GridColumn();
        _customerPickerColumnPhone = new GridColumn();
        _customerPickerColumnBalance = new GridColumn();
        _moreActionsMenu = new ContextMenuStrip(components);
        _transferTableButton = new ToolStripMenuItem();
        _mergeTablesButton = new ToolStripMenuItem();
        _splitBillButton = new ToolStripMenuItem();
        _orderNotesButton = new ToolStripMenuItem();
        _customerNotesButton = new ToolStripMenuItem();
        _addDiscountButton = new ToolStripMenuItem();
        _removeDiscountButton = new ToolStripMenuItem();
        _addServiceChargeButton = new ToolStripMenuItem();
        _removeServiceChargeButton = new ToolStripMenuItem();
        _quickOrdersStrip.SuspendLayout();
        _togglePanel.SuspendLayout();
        _productViewport.SuspendLayout();
        _paginationPanel.SuspendLayout();
        _pnlPageButtons.SuspendLayout();
        _tlpBody.SuspendLayout();
        _sidebarPanel.SuspendLayout();
        _tlpSidebar.SuspendLayout();
        pnlSidebarHeader.SuspendLayout();
        tlpHeaderLayout.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_cboSidebarFilter.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)pnlProducts).BeginInit();
        pnlProducts.SuspendLayout();
        _tlpCenterRows.SuspendLayout();
        pnlFoodiesMenuHeader.SuspendLayout();
        _categoriesScrollContainer.SuspendLayout();
        tlpCategories.SuspendLayout();
        pnlCategoryButtonsWrapper.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)pnlCurrentOrder).BeginInit();
        pnlCurrentOrder.SuspendLayout();
        _tlpRightRows.SuspendLayout();
        pnlOrderContext.SuspendLayout();
        tlpOrderContext.SuspendLayout();
        _customerContainer.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_customerPicker.Properties).BeginInit();
        pnlCartHeaderCombined.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_tablePicker.Properties).BeginInit();
        _pnlOrderedItemsContainer.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_lineGrid).BeginInit();
        _lineContextMenu.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_lineGridView).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_lineRemoveEdit).BeginInit();
        pnlCartActions.SuspendLayout();
        tlpCartActions.SuspendLayout();
        pnlTotals.SuspendLayout();
        tlpSummary.SuspendLayout();
        pnlPaymentMethods.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_paymentMethodLookup.Properties).BeginInit();
        pnlAmountTendered.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_amountEdit.Properties).BeginInit();
        pnlCashModule.SuspendLayout();
        pnlKeypad.SuspendLayout();
        pnlQuickCash.SuspendLayout();
        pnlRightBottomActions.SuspendLayout();
        pnlHoldRecallRow.SuspendLayout();
        pnlCheckoutRow.SuspendLayout();
        _headerTable.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_productSearchEdit.Properties).BeginInit();
        _headerActions.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)pnlHeader).BeginInit();
        pnlHeader.SuspendLayout();
        tlpHeader.SuspendLayout();
        _actionsButtonsFlow.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)pnlPayment).BeginInit();
        tlpTotals.SuspendLayout();
        pnlTotalsRow1.SuspendLayout();
        pnlTotalsRow2.SuspendLayout();
        _lifecycleFlow.SuspendLayout();
        pnlSearch.SuspendLayout();
        tlpSearch.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_addQuantityEdit.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_barcodeEdit.Properties).BeginInit();
        _categorySortFlow.SuspendLayout();
        tlpMain.SuspendLayout();
        _moreActionsMenu.SuspendLayout();
        SuspendLayout();
        // 
        // _quickOrdersStrip
        // 
        _quickOrdersStrip.BackColor = Color.FromArgb(248, 250, 252);
        _quickOrdersStrip.ColumnCount = 2;
        _quickOrdersStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
        _quickOrdersStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _quickOrdersStrip.Controls.Add(_quickOrdersToggle, 0, 0);
        _quickOrdersStrip.Controls.Add(_quickOrdersFlowPanel, 1, 0);
        _quickOrdersStrip.Dock = DockStyle.Fill;
        _quickOrdersStrip.Location = new Point(0, 98);
        _quickOrdersStrip.Margin = new Padding(0, 2, 0, 4);
        _quickOrdersStrip.Name = "_quickOrdersStrip";
        _quickOrdersStrip.RowCount = 1;
        _quickOrdersStrip.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _quickOrdersStrip.Size = new Size(876, 22);
        _quickOrdersStrip.TabIndex = 2;
        // 
        // _quickOrdersToggle
        // 
        _quickOrdersToggle.AllowFocus = false;
        _quickOrdersToggle.Appearance.BackColor = Color.White;
        _quickOrdersToggle.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _quickOrdersToggle.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _quickOrdersToggle.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _quickOrdersToggle.Appearance.Options.UseBackColor = true;
        _quickOrdersToggle.Appearance.Options.UseBorderColor = true;
        _quickOrdersToggle.Appearance.Options.UseFont = true;
        _quickOrdersToggle.Appearance.Options.UseForeColor = true;
        _quickOrdersToggle.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _quickOrdersToggle.Cursor = Cursors.Hand;
        _quickOrdersToggle.Dock = DockStyle.Fill;
        _quickOrdersToggle.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _quickOrdersToggle.ImageOptions.ImageToTextIndent = 5;
        _quickOrdersToggle.ImageOptions.SvgImageSize = new Size(14, 14);
        _quickOrdersToggle.Location = new Point(0, 2);
        _quickOrdersToggle.Margin = new Padding(0, 2, 8, 2);
        _quickOrdersToggle.Name = "_quickOrdersToggle";
        _quickOrdersToggle.Padding = new Padding(8, 0, 8, 0);
        _quickOrdersToggle.Size = new Size(132, 18);
        _quickOrdersToggle.TabIndex = 0;
        _quickOrdersToggle.Text = "Quick Orders ▸";
        // 
        // _quickOrdersFlowPanel
        // 
        _quickOrdersFlowPanel.AutoScroll = true;
        _quickOrdersFlowPanel.BackColor = Color.Transparent;
        _quickOrdersFlowPanel.Dock = DockStyle.Fill;
        _quickOrdersFlowPanel.Location = new Point(140, 0);
        _quickOrdersFlowPanel.Margin = new Padding(0);
        _quickOrdersFlowPanel.Name = "_quickOrdersFlowPanel";
        _quickOrdersFlowPanel.Size = new Size(736, 22);
        _quickOrdersFlowPanel.TabIndex = 1;
        _quickOrdersFlowPanel.WrapContents = false;
        // 
        // _btnGridView
        // 
        _btnGridView.Appearance.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        _btnGridView.Appearance.Options.UseFont = true;
        _btnGridView.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _btnGridView.Cursor = Cursors.Hand;
        _btnGridView.Location = new Point(0, 0);
        _btnGridView.Margin = new Padding(0, 0, 4, 0);
        _btnGridView.Name = "_btnGridView";
        _btnGridView.Size = new Size(32, 26);
        _btnGridView.TabIndex = 0;
        _btnGridView.Text = "▦";
        _btnGridView.ToolTip = "Grid View";
        // 
        // _btnListView
        // 
        _btnListView.Appearance.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        _btnListView.Appearance.Options.UseFont = true;
        _btnListView.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _btnListView.Cursor = Cursors.Hand;
        _btnListView.Location = new Point(36, 0);
        _btnListView.Margin = new Padding(0);
        _btnListView.Name = "_btnListView";
        _btnListView.Size = new Size(32, 26);
        _btnListView.TabIndex = 1;
        _btnListView.Text = "▤";
        _btnListView.ToolTip = "List View";
        // 
        // _togglePanel
        // 
        _togglePanel.AutoSize = true;
        _togglePanel.BackColor = Color.Transparent;
        _togglePanel.Controls.Add(_btnGridView);
        _togglePanel.Controls.Add(_btnListView);
        _togglePanel.Dock = DockStyle.Right;
        _togglePanel.Location = new Point(808, 0);
        _togglePanel.Margin = new Padding(0);
        _togglePanel.Name = "_togglePanel";
        _togglePanel.Size = new Size(68, 36);
        _togglePanel.TabIndex = 0;
        _togglePanel.WrapContents = false;
        // 
        // _productViewport
        // 
        _productViewport.BackColor = Color.FromArgb(241, 245, 249);
        _productViewport.Controls.Add(_productTilesFlow);
        _productViewport.Controls.Add(_productListFlow);
        _productViewport.Controls.Add(_tilesEmptyLabel);
        _productViewport.Dock = DockStyle.Fill;
        _productViewport.Location = new Point(0, 124);
        _productViewport.Margin = new Padding(0);
        _productViewport.Name = "_productViewport";
        _productViewport.Size = new Size(876, 541);
        _productViewport.TabIndex = 3;
        // 
        // _productTilesFlow
        // 
        _productTilesFlow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        _productTilesFlow.Dock = DockStyle.Fill;
        _productTilesFlow.Location = new Point(0, 0);
        _productTilesFlow.Margin = new Padding(0);
        _productTilesFlow.Name = "_productTilesFlow";
        _productTilesFlow.Padding = new Padding(6, 4, 6, 6);
        _productTilesFlow.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        _productTilesFlow.Size = new Size(876, 541);
        _productTilesFlow.TabIndex = 0;
        // 
        // _productListFlow
        // 
        _productListFlow.AutoScroll = true;
        _productListFlow.Dock = DockStyle.Fill;
        _productListFlow.Location = new Point(0, 0);
        _productListFlow.Margin = new Padding(0);
        _productListFlow.Name = "_productListFlow";
        _productListFlow.Padding = new Padding(4);
        _productListFlow.Size = new Size(876, 541);
        _productListFlow.TabIndex = 1;
        _productListFlow.Visible = false;
        // 
        // _tilesEmptyLabel
        // 
        _tilesEmptyLabel.Appearance.Font = new Font("Segoe UI", 11F);
        _tilesEmptyLabel.Appearance.ForeColor = Color.Gray;
        _tilesEmptyLabel.Appearance.Options.UseFont = true;
        _tilesEmptyLabel.Appearance.Options.UseForeColor = true;
        _tilesEmptyLabel.AutoSizeMode = LabelAutoSizeMode.None;
        _tilesEmptyLabel.Location = new Point(6, 4);
        _tilesEmptyLabel.Margin = new Padding(0);
        _tilesEmptyLabel.Name = "_tilesEmptyLabel";
        _tilesEmptyLabel.Size = new Size(220, 24);
        _tilesEmptyLabel.TabIndex = 0;
        _tilesEmptyLabel.Text = "No items matching filter.";
        _tilesEmptyLabel.Visible = false;
        // 
        // _paginationPanel
        // 
        _paginationPanel.BackColor = Color.FromArgb(248, 250, 252);
        _paginationPanel.ColumnCount = 2;
        _paginationPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _paginationPanel.ColumnStyles.Add(new ColumnStyle());
        _paginationPanel.Controls.Add(_lblPageInfo, 0, 0);
        _paginationPanel.Controls.Add(_pnlPageButtons, 1, 0);
        _paginationPanel.Dock = DockStyle.Fill;
        _paginationPanel.Location = new Point(0, 665);
        _paginationPanel.Margin = new Padding(0);
        _paginationPanel.Name = "_paginationPanel";
        _paginationPanel.Padding = new Padding(16, 0, 16, 0);
        _paginationPanel.RowCount = 1;
        _paginationPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _paginationPanel.Size = new Size(876, 40);
        _paginationPanel.TabIndex = 4;
        // 
        // _lblPageInfo
        // 
        _lblPageInfo.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _lblPageInfo.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _lblPageInfo.Appearance.Options.UseFont = true;
        _lblPageInfo.Appearance.Options.UseForeColor = true;
        _lblPageInfo.Appearance.Options.UseTextOptions = true;
        _lblPageInfo.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblPageInfo.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblPageInfo.AutoSizeMode = LabelAutoSizeMode.None;
        _lblPageInfo.Dock = DockStyle.Fill;
        _lblPageInfo.Location = new Point(19, 3);
        _lblPageInfo.Name = "_lblPageInfo";
        _lblPageInfo.Size = new Size(638, 34);
        _lblPageInfo.TabIndex = 0;
        _lblPageInfo.Text = "Showing 0–0 of 0 items";
        // 
        // _pnlPageButtons
        // 
        _pnlPageButtons.Anchor = AnchorStyles.Right;
        _pnlPageButtons.AutoSize = true;
        _pnlPageButtons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _pnlPageButtons.BackColor = Color.Transparent;
        _pnlPageButtons.ColumnCount = 3;
        _pnlPageButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90F));
        _pnlPageButtons.ColumnStyles.Add(new ColumnStyle());
        _pnlPageButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90F));
        _pnlPageButtons.Controls.Add(_btnPrevPage, 0, 0);
        _pnlPageButtons.Controls.Add(_pageNumbers, 1, 0);
        _pnlPageButtons.Controls.Add(_btnNextPage, 2, 0);
        _pnlPageButtons.Location = new Point(660, 6);
        _pnlPageButtons.Margin = new Padding(0);
        _pnlPageButtons.Name = "_pnlPageButtons";
        _pnlPageButtons.RowCount = 1;
        _pnlPageButtons.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
        _pnlPageButtons.Size = new Size(200, 28);
        _pnlPageButtons.TabIndex = 1;
        // 
        // _btnPrevPage
        // 
        _btnPrevPage.AllowFocus = false;
        _btnPrevPage.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _btnPrevPage.Appearance.Options.UseFont = true;
        _btnPrevPage.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _btnPrevPage.Cursor = Cursors.Hand;
        _btnPrevPage.Dock = DockStyle.Fill;
        _btnPrevPage.Location = new Point(2, 0);
        _btnPrevPage.Margin = new Padding(2, 0, 2, 0);
        _btnPrevPage.Name = "_btnPrevPage";
        _btnPrevPage.Size = new Size(86, 28);
        _btnPrevPage.TabIndex = 0;
        _btnPrevPage.Text = "‹ Previous";
        // 
        // _pageNumbers
        // 
        _pageNumbers.AutoSize = true;
        _pageNumbers.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _pageNumbers.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        _pageNumbers.Dock = DockStyle.Fill;
        _pageNumbers.Location = new Point(90, 0);
        _pageNumbers.Margin = new Padding(0);
        _pageNumbers.Name = "_pageNumbers";
        _pageNumbers.RowCount = 1;
        _pageNumbers.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _pageNumbers.Size = new Size(20, 28);
        _pageNumbers.TabIndex = 1;
        // 
        // _btnNextPage
        // 
        _btnNextPage.AllowFocus = false;
        _btnNextPage.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _btnNextPage.Appearance.Options.UseFont = true;
        _btnNextPage.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _btnNextPage.Cursor = Cursors.Hand;
        _btnNextPage.Dock = DockStyle.Fill;
        _btnNextPage.Location = new Point(112, 0);
        _btnNextPage.Margin = new Padding(2, 0, 2, 0);
        _btnNextPage.Name = "_btnNextPage";
        _btnNextPage.Size = new Size(86, 28);
        _btnNextPage.TabIndex = 2;
        _btnNextPage.Text = "Next ›";
        // 
        // _tlpBody
        // 
        _tlpBody.BackColor = Color.FromArgb(241, 245, 249);
        _tlpBody.ColumnCount = 3;
        _tlpBody.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48F));
        _tlpBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _tlpBody.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 410F));
        _tlpBody.Controls.Add(_sidebarPanel, 0, 0);
        _tlpBody.Controls.Add(pnlProducts, 1, 0);
        _tlpBody.Controls.Add(pnlCurrentOrder, 2, 0);
        _tlpBody.Dock = DockStyle.Fill;
        _tlpBody.Location = new Point(0, 45);
        _tlpBody.Margin = new Padding(0);
        _tlpBody.Name = "_tlpBody";
        _tlpBody.RowCount = 1;
        _tlpBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _tlpBody.Size = new Size(1366, 723);
        _tlpBody.TabIndex = 5;
        // 
        // _sidebarPanel
        // 
        _sidebarPanel.BackColor = Color.White;
        _sidebarPanel.Controls.Add(sidebarBorder);
        _sidebarPanel.Controls.Add(_tlpSidebar);
        _sidebarPanel.Dock = DockStyle.Fill;
        _sidebarPanel.Location = new Point(0, 0);
        _sidebarPanel.Margin = new Padding(0);
        _sidebarPanel.Name = "_sidebarPanel";
        _sidebarPanel.Size = new Size(48, 723);
        _sidebarPanel.TabIndex = 0;
        // 
        // sidebarBorder
        // 
        sidebarBorder.BackColor = Color.FromArgb(226, 232, 240);
        sidebarBorder.Dock = DockStyle.Right;
        sidebarBorder.Location = new Point(47, 0);
        sidebarBorder.Name = "sidebarBorder";
        sidebarBorder.Size = new Size(1, 723);
        sidebarBorder.TabIndex = 0;
        // 
        // _tlpSidebar
        // 
        _tlpSidebar.BackColor = Color.White;
        _tlpSidebar.ColumnCount = 1;
        _tlpSidebar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _tlpSidebar.Controls.Add(pnlSidebarHeader, 0, 0);
        _tlpSidebar.Controls.Add(_sidebarOrdersFlow, 0, 1);
        _tlpSidebar.Dock = DockStyle.Fill;
        _tlpSidebar.Location = new Point(0, 0);
        _tlpSidebar.Margin = new Padding(0);
        _tlpSidebar.Name = "_tlpSidebar";
        _tlpSidebar.RowCount = 2;
        _tlpSidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
        _tlpSidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _tlpSidebar.Size = new Size(48, 723);
        _tlpSidebar.TabIndex = 1;
        // 
        // pnlSidebarHeader
        // 
        pnlSidebarHeader.BackColor = Color.White;
        pnlSidebarHeader.Controls.Add(tlpHeaderLayout);
        pnlSidebarHeader.Controls.Add(sidebarHeaderDivider);
        pnlSidebarHeader.Dock = DockStyle.Fill;
        pnlSidebarHeader.Location = new Point(3, 3);
        pnlSidebarHeader.Name = "pnlSidebarHeader";
        pnlSidebarHeader.Size = new Size(42, 42);
        pnlSidebarHeader.TabIndex = 0;
        // 
        // tlpHeaderLayout
        // 
        tlpHeaderLayout.BackColor = Color.Transparent;
        tlpHeaderLayout.ColumnCount = 2;
        tlpHeaderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48F));
        tlpHeaderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpHeaderLayout.Controls.Add(_btnToggleActiveOrders, 0, 0);
        tlpHeaderLayout.Controls.Add(_cboSidebarFilter, 1, 0);
        tlpHeaderLayout.Dock = DockStyle.Fill;
        tlpHeaderLayout.Location = new Point(0, 0);
        tlpHeaderLayout.Margin = new Padding(0);
        tlpHeaderLayout.Name = "tlpHeaderLayout";
        tlpHeaderLayout.RowCount = 1;
        tlpHeaderLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tlpHeaderLayout.Size = new Size(42, 41);
        tlpHeaderLayout.TabIndex = 0;
        // 
        // _btnToggleActiveOrders
        // 
        _btnToggleActiveOrders.AllowFocus = false;
        _btnToggleActiveOrders.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _btnToggleActiveOrders.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _btnToggleActiveOrders.Appearance.Options.UseFont = true;
        _btnToggleActiveOrders.Appearance.Options.UseForeColor = true;
        _btnToggleActiveOrders.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _btnToggleActiveOrders.Cursor = Cursors.Hand;
        _btnToggleActiveOrders.Dock = DockStyle.Fill;
        _btnToggleActiveOrders.Location = new Point(3, 3);
        _btnToggleActiveOrders.Name = "_btnToggleActiveOrders";
        _btnToggleActiveOrders.Size = new Size(42, 35);
        _btnToggleActiveOrders.TabIndex = 0;
        _btnToggleActiveOrders.Text = "☰";
        // 
        // _cboSidebarFilter
        // 
        _cboSidebarFilter.Cursor = Cursors.Hand;
        _cboSidebarFilter.Dock = DockStyle.Fill;
        _cboSidebarFilter.Location = new Point(50, 8);
        _cboSidebarFilter.Margin = new Padding(2, 8, 8, 8);
        _cboSidebarFilter.Name = "_cboSidebarFilter";
        _cboSidebarFilter.Properties.Appearance.BackColor = Color.White;
        _cboSidebarFilter.Properties.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _cboSidebarFilter.Properties.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _cboSidebarFilter.Properties.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _cboSidebarFilter.Properties.Appearance.Options.UseBackColor = true;
        _cboSidebarFilter.Properties.Appearance.Options.UseBorderColor = true;
        _cboSidebarFilter.Properties.Appearance.Options.UseFont = true;
        _cboSidebarFilter.Properties.Appearance.Options.UseForeColor = true;
        _cboSidebarFilter.Properties.AppearanceDropDown.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _cboSidebarFilter.Properties.AppearanceDropDown.ForeColor = Color.FromArgb(15, 23, 42);
        _cboSidebarFilter.Properties.AppearanceDropDown.Options.UseFont = true;
        _cboSidebarFilter.Properties.AppearanceDropDown.Options.UseForeColor = true;
        _cboSidebarFilter.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        _cboSidebarFilter.Properties.Items.AddRange(new object[] { "Active Orders", "Take Away", "Closed", "Wait List" });
        _cboSidebarFilter.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cboSidebarFilter.Size = new Size(1, 22);
        _cboSidebarFilter.TabIndex = 1;
        // 
        // sidebarHeaderDivider
        // 
        sidebarHeaderDivider.BackColor = Color.FromArgb(226, 232, 240);
        sidebarHeaderDivider.Dock = DockStyle.Bottom;
        sidebarHeaderDivider.Location = new Point(0, 41);
        sidebarHeaderDivider.Name = "sidebarHeaderDivider";
        sidebarHeaderDivider.Size = new Size(42, 1);
        sidebarHeaderDivider.TabIndex = 1;
        // 
        // _sidebarOrdersFlow
        // 
        _sidebarOrdersFlow.AutoScroll = true;
        _sidebarOrdersFlow.BackColor = Color.White;
        _sidebarOrdersFlow.Dock = DockStyle.Fill;
        _sidebarOrdersFlow.FlowDirection = FlowDirection.TopDown;
        _sidebarOrdersFlow.Location = new Point(0, 48);
        _sidebarOrdersFlow.Margin = new Padding(0);
        _sidebarOrdersFlow.Name = "_sidebarOrdersFlow";
        _sidebarOrdersFlow.Padding = new Padding(8);
        _sidebarOrdersFlow.Size = new Size(48, 675);
        _sidebarOrdersFlow.TabIndex = 1;
        _sidebarOrdersFlow.WrapContents = false;
        // 
        // pnlProducts
        // 
        pnlProducts.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        pnlProducts.Appearance.Options.UseBackColor = true;
        pnlProducts.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        pnlProducts.Controls.Add(_tlpCenterRows);
        pnlProducts.Dock = DockStyle.Fill;
        pnlProducts.Location = new Point(48, 0);
        pnlProducts.Margin = new Padding(0);
        pnlProducts.Name = "pnlProducts";
        pnlProducts.Padding = new Padding(16, 10, 16, 8);
        pnlProducts.Size = new Size(908, 723);
        pnlProducts.TabIndex = 0;
        // 
        // _tlpCenterRows
        // 
        _tlpCenterRows.BackColor = Color.Transparent;
        _tlpCenterRows.ColumnCount = 1;
        _tlpCenterRows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _tlpCenterRows.Controls.Add(pnlFoodiesMenuHeader, 0, 0);
        _tlpCenterRows.Controls.Add(_categoriesScrollContainer, 0, 1);
        _tlpCenterRows.Controls.Add(_quickOrdersStrip, 0, 2);
        _tlpCenterRows.Controls.Add(_productViewport, 0, 3);
        _tlpCenterRows.Controls.Add(_paginationPanel, 0, 4);
        _tlpCenterRows.Dock = DockStyle.Fill;
        _tlpCenterRows.Location = new Point(16, 10);
        _tlpCenterRows.Margin = new Padding(0);
        _tlpCenterRows.Name = "_tlpCenterRows";
        _tlpCenterRows.RowCount = 5;
        _tlpCenterRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        _tlpCenterRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
        _tlpCenterRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
        _tlpCenterRows.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _tlpCenterRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        _tlpCenterRows.Size = new Size(876, 705);
        _tlpCenterRows.TabIndex = 0;
        // 
        // pnlFoodiesMenuHeader
        // 
        pnlFoodiesMenuHeader.BackColor = Color.Transparent;
        pnlFoodiesMenuHeader.Controls.Add(_togglePanel);
        pnlFoodiesMenuHeader.Controls.Add(_lblFoodiesMenuHeader);
        pnlFoodiesMenuHeader.Dock = DockStyle.Fill;
        pnlFoodiesMenuHeader.Location = new Point(0, 0);
        pnlFoodiesMenuHeader.Margin = new Padding(0);
        pnlFoodiesMenuHeader.Name = "pnlFoodiesMenuHeader";
        pnlFoodiesMenuHeader.Size = new Size(876, 36);
        pnlFoodiesMenuHeader.TabIndex = 0;
        // 
        // _lblFoodiesMenuHeader
        // 
        _lblFoodiesMenuHeader.Appearance.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
        _lblFoodiesMenuHeader.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _lblFoodiesMenuHeader.Appearance.Options.UseFont = true;
        _lblFoodiesMenuHeader.Appearance.Options.UseForeColor = true;
        _lblFoodiesMenuHeader.Appearance.Options.UseTextOptions = true;
        _lblFoodiesMenuHeader.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblFoodiesMenuHeader.AutoSizeMode = LabelAutoSizeMode.None;
        _lblFoodiesMenuHeader.Dock = DockStyle.Fill;
        _lblFoodiesMenuHeader.Location = new Point(0, 0);
        _lblFoodiesMenuHeader.Name = "_lblFoodiesMenuHeader";
        _lblFoodiesMenuHeader.Size = new Size(876, 36);
        _lblFoodiesMenuHeader.TabIndex = 1;
        _lblFoodiesMenuHeader.Text = "Foodies Menu";
        // 
        // _categoriesScrollContainer
        // 
        _categoriesScrollContainer.BackColor = Color.Transparent;
        _categoriesScrollContainer.Controls.Add(tlpCategories);
        _categoriesScrollContainer.Dock = DockStyle.Fill;
        _categoriesScrollContainer.Location = new Point(0, 36);
        _categoriesScrollContainer.Margin = new Padding(0);
        _categoriesScrollContainer.Name = "_categoriesScrollContainer";
        _categoriesScrollContainer.Size = new Size(876, 60);
        _categoriesScrollContainer.TabIndex = 1;
        // 
        // tlpCategories
        // 
        tlpCategories.BackColor = Color.Transparent;
        tlpCategories.ColumnCount = 3;
        tlpCategories.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32F));
        tlpCategories.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpCategories.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32F));
        tlpCategories.Controls.Add(_btnCategoriesScrollLeft, 0, 0);
        tlpCategories.Controls.Add(pnlCategoryButtonsWrapper, 1, 0);
        tlpCategories.Controls.Add(_btnCategoriesScrollRight, 2, 0);
        tlpCategories.Dock = DockStyle.Fill;
        tlpCategories.Location = new Point(0, 0);
        tlpCategories.Margin = new Padding(0);
        tlpCategories.Name = "tlpCategories";
        tlpCategories.RowCount = 1;
        tlpCategories.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tlpCategories.Size = new Size(876, 60);
        tlpCategories.TabIndex = 0;
        // 
        // _btnCategoriesScrollLeft
        // 
        _btnCategoriesScrollLeft.AllowFocus = false;
        _btnCategoriesScrollLeft.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _btnCategoriesScrollLeft.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _btnCategoriesScrollLeft.Appearance.Options.UseFont = true;
        _btnCategoriesScrollLeft.Appearance.Options.UseForeColor = true;
        _btnCategoriesScrollLeft.AppearanceDisabled.ForeColor = Color.FromArgb(148, 163, 184);
        _btnCategoriesScrollLeft.AppearanceDisabled.Options.UseForeColor = true;
        _btnCategoriesScrollLeft.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _btnCategoriesScrollLeft.Dock = DockStyle.Fill;
        _btnCategoriesScrollLeft.Location = new Point(0, 2);
        _btnCategoriesScrollLeft.Margin = new Padding(0, 2, 0, 2);
        _btnCategoriesScrollLeft.Name = "_btnCategoriesScrollLeft";
        _btnCategoriesScrollLeft.Size = new Size(32, 56);
        _btnCategoriesScrollLeft.TabIndex = 0;
        _btnCategoriesScrollLeft.Text = "‹";
        // 
        // pnlCategoryButtonsWrapper
        // 
        pnlCategoryButtonsWrapper.BackColor = Color.Transparent;
        pnlCategoryButtonsWrapper.Controls.Add(_categoryButtonsPanel);
        pnlCategoryButtonsWrapper.Dock = DockStyle.Fill;
        pnlCategoryButtonsWrapper.Location = new Point(32, 0);
        pnlCategoryButtonsWrapper.Margin = new Padding(0);
        pnlCategoryButtonsWrapper.Name = "pnlCategoryButtonsWrapper";
        pnlCategoryButtonsWrapper.Size = new Size(812, 60);
        pnlCategoryButtonsWrapper.TabIndex = 1;
        // 
        // _categoryButtonsPanel
        // 
        _categoryButtonsPanel.AutoScroll = true;
        _categoryButtonsPanel.AutoSize = true;
        _categoryButtonsPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _categoryButtonsPanel.BackColor = Color.Transparent;
        _categoryButtonsPanel.Dock = DockStyle.Fill;
        _categoryButtonsPanel.Location = new Point(0, 0);
        _categoryButtonsPanel.Margin = new Padding(0);
        _categoryButtonsPanel.Name = "_categoryButtonsPanel";
        _categoryButtonsPanel.Padding = new Padding(2);
        _categoryButtonsPanel.Size = new Size(812, 60);
        _categoryButtonsPanel.TabIndex = 2;
        _categoryButtonsPanel.WrapContents = false;
        // 
        // _btnCategoriesScrollRight
        // 
        _btnCategoriesScrollRight.AllowFocus = false;
        _btnCategoriesScrollRight.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _btnCategoriesScrollRight.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _btnCategoriesScrollRight.Appearance.Options.UseFont = true;
        _btnCategoriesScrollRight.Appearance.Options.UseForeColor = true;
        _btnCategoriesScrollRight.AppearanceDisabled.ForeColor = Color.FromArgb(148, 163, 184);
        _btnCategoriesScrollRight.AppearanceDisabled.Options.UseForeColor = true;
        _btnCategoriesScrollRight.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _btnCategoriesScrollRight.Dock = DockStyle.Fill;
        _btnCategoriesScrollRight.Location = new Point(844, 2);
        _btnCategoriesScrollRight.Margin = new Padding(0, 2, 0, 2);
        _btnCategoriesScrollRight.Name = "_btnCategoriesScrollRight";
        _btnCategoriesScrollRight.Size = new Size(32, 56);
        _btnCategoriesScrollRight.TabIndex = 2;
        _btnCategoriesScrollRight.Text = "›";
        // 
        // pnlCurrentOrder
        // 
        pnlCurrentOrder.Appearance.BackColor = Color.White;
        pnlCurrentOrder.Appearance.Options.UseBackColor = true;
        pnlCurrentOrder.Controls.Add(_tlpRightRows);
        pnlCurrentOrder.Dock = DockStyle.Fill;
        pnlCurrentOrder.Location = new Point(956, 0);
        pnlCurrentOrder.Margin = new Padding(0);
        pnlCurrentOrder.Name = "pnlCurrentOrder";
        pnlCurrentOrder.Padding = new Padding(12, 4, 12, 2);
        pnlCurrentOrder.Size = new Size(410, 723);
        pnlCurrentOrder.TabIndex = 0;
        // 
        // _tlpRightRows
        // 
        _tlpRightRows.BackColor = Color.White;
        _tlpRightRows.ColumnCount = 1;
        _tlpRightRows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _tlpRightRows.Controls.Add(pnlOrderContext, 0, 0);
        _tlpRightRows.Controls.Add(pnlCartHeaderCombined, 0, 1);
        _tlpRightRows.Controls.Add(_pnlOrderedItemsContainer, 0, 2);
        _tlpRightRows.Controls.Add(pnlTotals, 0, 3);
        _tlpRightRows.Controls.Add(pnlPaymentMethods, 0, 4);
        _tlpRightRows.Controls.Add(pnlAmountTendered, 0, 5);
        _tlpRightRows.Controls.Add(pnlCashModule, 0, 6);
        _tlpRightRows.Controls.Add(pnlRightBottomActions, 0, 7);
        _tlpRightRows.Dock = DockStyle.Fill;
        _tlpRightRows.Location = new Point(14, 6);
        _tlpRightRows.Margin = new Padding(0);
        _tlpRightRows.Name = "_tlpRightRows";
        _tlpRightRows.RowCount = 8;
        _tlpRightRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
        _tlpRightRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        _tlpRightRows.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _tlpRightRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
        _tlpRightRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        _tlpRightRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        _tlpRightRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 114F));
        _tlpRightRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 66F));
        _tlpRightRows.Size = new Size(382, 713);
        _tlpRightRows.TabIndex = 0;
        // 
        // pnlOrderContext
        // 
        pnlOrderContext.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pnlOrderContext.BackColor = Color.White;
        pnlOrderContext.Controls.Add(tlpOrderContext);
        pnlOrderContext.Dock = DockStyle.Fill;
        pnlOrderContext.Location = new Point(0, 0);
        pnlOrderContext.Margin = new Padding(0);
        pnlOrderContext.Name = "pnlOrderContext";
        pnlOrderContext.Size = new Size(382, 50);
        pnlOrderContext.TabIndex = 3;
        // 
        // tlpOrderContext
        // 
        tlpOrderContext.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        tlpOrderContext.ColumnCount = 1;
        tlpOrderContext.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpOrderContext.Controls.Add(_customerContainer, 0, 0);
        tlpOrderContext.Controls.Add(customerSeparator, 0, 1);
        tlpOrderContext.Dock = DockStyle.Fill;
        tlpOrderContext.Location = new Point(0, 0);
        tlpOrderContext.Margin = new Padding(0);
        tlpOrderContext.Name = "tlpOrderContext";
        tlpOrderContext.RowCount = 2;
        tlpOrderContext.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        tlpOrderContext.RowStyles.Add(new RowStyle(SizeType.Absolute, 8F));
        tlpOrderContext.Size = new Size(382, 50);
        tlpOrderContext.TabIndex = 0;
        // 
        // _customerContainer
        // 
        _customerContainer.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _customerContainer.ColumnCount = 2;
        _customerContainer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _customerContainer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68F));
        _customerContainer.Controls.Add(_customerPicker, 0, 0);
        _customerContainer.Controls.Add(_newCustomerButton, 1, 0);
        _customerContainer.Dock = DockStyle.Fill;
        _customerContainer.Location = new Point(0, 0);
        _customerContainer.Margin = new Padding(0);
        _customerContainer.Name = "_customerContainer";
        _customerContainer.Padding = new Padding(0, 4, 0, 4);
        _customerContainer.RowCount = 1;
        _customerContainer.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _customerContainer.Size = new Size(382, 40);
        _customerContainer.TabIndex = 0;
        // 
        // _customerPicker
        // 
        _customerPicker.Dock = DockStyle.Fill;
        _customerPicker.Location = new Point(0, 4);
        _customerPicker.Margin = new Padding(0, 0, 8, 0);
        _customerPicker.Name = "_customerPicker";
        _customerPicker.Properties.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _customerPicker.Properties.Appearance.Options.UseBorderColor = true;
        _customerPicker.Properties.AutoHeight = false;
        _customerPicker.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        _customerPicker.Properties.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] { new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo) });
        _customerPicker.Properties.DisplayMember = "Name";
        _customerPicker.Properties.NullText = "Select Customer...";
        _customerPicker.Properties.ValueMember = "CustomerId";
        _customerPicker.Size = new Size(306, 32);
        _customerPicker.TabIndex = 0;
        _customerPicker.EditValueChanged += CustomerPicker_SelectionChanged;
        // 
        // _newCustomerButton
        // 
        _newCustomerButton.Appearance.BackColor = Color.White;
        _newCustomerButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _newCustomerButton.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _newCustomerButton.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _newCustomerButton.Appearance.Options.UseBackColor = true;
        _newCustomerButton.Appearance.Options.UseBorderColor = true;
        _newCustomerButton.Appearance.Options.UseFont = true;
        _newCustomerButton.Appearance.Options.UseForeColor = true;
        _newCustomerButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        _newCustomerButton.Dock = DockStyle.Fill;
        _newCustomerButton.Location = new Point(314, 4);
        _newCustomerButton.Margin = new Padding(0);
        _newCustomerButton.Name = "_newCustomerButton";
        _newCustomerButton.Size = new Size(68, 32);
        _newCustomerButton.TabIndex = 1;
        _newCustomerButton.Text = "+ New";
        _newCustomerButton.Click += NewCustomerButton_Click;
        // 
        // customerSeparator
        // 
        customerSeparator.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        customerSeparator.BackColor = Color.FromArgb(203, 213, 225);
        customerSeparator.Location = new Point(0, 44);
        customerSeparator.Margin = new Padding(0, 3, 0, 4);
        customerSeparator.Name = "customerSeparator";
        customerSeparator.Size = new Size(382, 1);
        customerSeparator.TabIndex = 1;
        // 
        // pnlCartHeaderCombined
        // 
        pnlCartHeaderCombined.BackColor = Color.White;
        pnlCartHeaderCombined.ColumnCount = 3;
        pnlCartHeaderCombined.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112F));
        pnlCartHeaderCombined.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        pnlCartHeaderCombined.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104F));
        pnlCartHeaderCombined.Controls.Add(_tablePicker, 0, 0);
        pnlCartHeaderCombined.Controls.Add(_lblCartOrderNo, 1, 0);
        pnlCartHeaderCombined.Controls.Add(_lblOrderedItemsHeader, 2, 0);
        pnlCartHeaderCombined.Dock = DockStyle.Fill;
        pnlCartHeaderCombined.Location = new Point(0, 50);
        pnlCartHeaderCombined.Margin = new Padding(0);
        pnlCartHeaderCombined.Name = "pnlCartHeaderCombined";
        pnlCartHeaderCombined.RowCount = 2;
        pnlCartHeaderCombined.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        pnlCartHeaderCombined.RowStyles.Add(new RowStyle(SizeType.Absolute, 0F));
        pnlCartHeaderCombined.Size = new Size(382, 30);
        pnlCartHeaderCombined.TabIndex = 4;
        // 
        // _tablePicker
        // 
        _tablePicker.Dock = DockStyle.Fill;
        _tablePicker.Location = new Point(0, 1);
        _tablePicker.Margin = new Padding(0, 1, 4, 1);
        _tablePicker.Name = "_tablePicker";
        _tablePicker.Size = new Size(108, 20);
        _tablePicker.TabIndex = 0;
        // 
        // _lblCartOrderNo
        // 
        _lblCartOrderNo.Appearance.Font = new Font("Segoe UI", 8.5F);
        _lblCartOrderNo.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        _lblCartOrderNo.Appearance.Options.UseFont = true;
        _lblCartOrderNo.Appearance.Options.UseForeColor = true;
        _lblCartOrderNo.Appearance.Options.UseTextOptions = true;
        _lblCartOrderNo.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lblCartOrderNo.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblCartOrderNo.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lblCartOrderNo.AutoSizeMode = LabelAutoSizeMode.None;
        _lblCartOrderNo.Dock = DockStyle.Fill;
        _lblCartOrderNo.Location = new Point(116, 0);
        _lblCartOrderNo.Margin = new Padding(4, 0, 4, 0);
        _lblCartOrderNo.Name = "_lblCartOrderNo";
        _lblCartOrderNo.Size = new Size(158, 30);
        _lblCartOrderNo.TabIndex = 1;
        _lblCartOrderNo.Text = "No active order";
        // 
        // _lblOrderedItemsHeader
        // 
        _lblOrderedItemsHeader.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _lblOrderedItemsHeader.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _lblOrderedItemsHeader.Appearance.Options.UseFont = true;
        _lblOrderedItemsHeader.Appearance.Options.UseForeColor = true;
        _lblOrderedItemsHeader.Appearance.Options.UseTextOptions = true;
        _lblOrderedItemsHeader.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _lblOrderedItemsHeader.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblOrderedItemsHeader.AutoSizeMode = LabelAutoSizeMode.None;
        _lblOrderedItemsHeader.Dock = DockStyle.Fill;
        _lblOrderedItemsHeader.Location = new Point(278, 0);
        _lblOrderedItemsHeader.Margin = new Padding(0);
        _lblOrderedItemsHeader.Name = "_lblOrderedItemsHeader";
        _lblOrderedItemsHeader.Size = new Size(104, 30);
        _lblOrderedItemsHeader.TabIndex = 2;
        _lblOrderedItemsHeader.Text = "Ordered Items";
        // 
        // _pnlOrderedItemsContainer
        // 
        _pnlOrderedItemsContainer.BackColor = Color.FromArgb(248, 250, 252);
        _pnlOrderedItemsContainer.Controls.Add(_lineGrid);
        _pnlOrderedItemsContainer.Controls.Add(pnlCartActions);
        _pnlOrderedItemsContainer.Dock = DockStyle.Fill;
        _pnlOrderedItemsContainer.Location = new Point(0, 80);
        _pnlOrderedItemsContainer.Margin = new Padding(0);
        _pnlOrderedItemsContainer.Name = "_pnlOrderedItemsContainer";
        _pnlOrderedItemsContainer.Size = new Size(382, 321);
        _pnlOrderedItemsContainer.TabIndex = 5;
        // 
        // _lineGrid
        // 
        _lineGrid.ContextMenuStrip = _lineContextMenu;
        _lineGrid.Dock = DockStyle.Fill;
        _lineGrid.EmbeddedNavigator.Margin = new Padding(0);
        _lineGrid.Location = new Point(0, 0);
        _lineGrid.MainView = _lineGridView;
        _lineGrid.Margin = new Padding(0);
        _lineGrid.Name = "_lineGrid";
        _lineGrid.RepositoryItems.AddRange(new DevExpress.XtraEditors.Repository.RepositoryItem[] { _lineRemoveEdit });
        _lineGrid.Size = new Size(382, 281);
        _lineGrid.TabIndex = 0;
        _lineGrid.ViewCollection.AddRange(new DevExpress.XtraGrid.Views.Base.BaseView[] { _lineGridView });
        // 
        // _lineContextMenu
        // 
        _lineContextMenu.ImageScalingSize = new Size(40, 40);
        _lineContextMenu.Items.AddRange(new ToolStripItem[] { _lineMenuEditQuantity, _lineMenuEditNotes, _lineMenuOverridePrice, _lineMenuSeparator, _lineMenuVoidLine, _lineMenuRemoveLine });
        _lineContextMenu.Name = "_lineContextMenu";
        _lineContextMenu.Size = new Size(149, 120);
        // 
        // _lineMenuEditQuantity
        // 
        _lineMenuEditQuantity.Name = "_lineMenuEditQuantity";
        _lineMenuEditQuantity.Size = new Size(148, 22);
        _lineMenuEditQuantity.Text = "Edit Quantity";
        _lineMenuEditQuantity.Click += EditQuantityButton_Click;
        // 
        // _lineMenuEditNotes
        // 
        _lineMenuEditNotes.Name = "_lineMenuEditNotes";
        _lineMenuEditNotes.Size = new Size(148, 22);
        _lineMenuEditNotes.Text = "Edit Notes";
        _lineMenuEditNotes.Click += EditLineNotesButton_Click;
        // 
        // _lineMenuOverridePrice
        // 
        _lineMenuOverridePrice.Name = "_lineMenuOverridePrice";
        _lineMenuOverridePrice.Size = new Size(148, 22);
        _lineMenuOverridePrice.Text = "Override Price";
        _lineMenuOverridePrice.Click += OverridePriceButton_Click;
        // 
        // _lineMenuSeparator
        // 
        _lineMenuSeparator.Name = "_lineMenuSeparator";
        _lineMenuSeparator.Size = new Size(145, 6);
        // 
        // _lineMenuVoidLine
        // 
        _lineMenuVoidLine.Name = "_lineMenuVoidLine";
        _lineMenuVoidLine.Size = new Size(148, 22);
        _lineMenuVoidLine.Text = "Void Line";
        _lineMenuVoidLine.Click += VoidLineButton_Click;
        // 
        // _lineMenuRemoveLine
        // 
        _lineMenuRemoveLine.Name = "_lineMenuRemoveLine";
        _lineMenuRemoveLine.Size = new Size(148, 22);
        _lineMenuRemoveLine.Text = "Remove Line";
        _lineMenuRemoveLine.Click += RemoveLineButton_Click;
        // 
        // _lineGridView
        // 
        _lineGridView.Appearance.Row.Options.UseTextOptions = true;
        _lineGridView.Appearance.Row.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lineGridView.Columns.AddRange(new GridColumn[] { _lineGridColumnName, _lineGridColumnQuantity, _lineGridColumnUnitPrice, _lineGridColumnLineTotal, _lineGridColumnNotes, _lineGridColumnRemove });
        _lineGridView.DetailHeight = 284;
        _lineGridView.GridControl = _lineGrid;
        _lineGridView.Name = "_lineGridView";
        _lineGridView.OptionsBehavior.AutoPopulateColumns = false;
        _lineGridView.OptionsEditForm.PopupEditFormWidth = 46875;
        _lineGridView.OptionsSelection.EnableAppearanceFocusedCell = false;
        _lineGridView.OptionsView.EnableAppearanceEvenRow = true;
        _lineGridView.OptionsView.ShowGroupPanel = false;
        _lineGridView.OptionsView.ShowIndicator = false;
        _lineGridView.OptionsView.ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False;
        _lineGridView.RowHeight = 44;
        _lineGridView.RowStyle += LineGridView_RowStyle;
        _lineGridView.CustomDrawEmptyForeground += LineGridView_CustomDrawEmptyForeground;
        // 
        // _lineGridColumnName
        // 
        _lineGridColumnName.AppearanceCell.Options.UseTextOptions = true;
        _lineGridColumnName.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lineGridColumnName.AppearanceCell.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lineGridColumnName.AppearanceHeader.Options.UseTextOptions = true;
        _lineGridColumnName.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _lineGridColumnName.Caption = "Item";
        _lineGridColumnName.FieldName = "Name";
        _lineGridColumnName.MinWidth = 30;
        _lineGridColumnName.Name = "_lineGridColumnName";
        _lineGridColumnName.OptionsColumn.ReadOnly = true;
        _lineGridColumnName.Visible = true;
        _lineGridColumnName.VisibleIndex = 0;
        _lineGridColumnName.Width = 160;
        // 
        // _lineGridColumnQuantity
        // 
        _lineGridColumnQuantity.AppearanceCell.Options.UseTextOptions = true;
        _lineGridColumnQuantity.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _lineGridColumnQuantity.AppearanceHeader.Options.UseTextOptions = true;
        _lineGridColumnQuantity.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _lineGridColumnQuantity.Caption = "Qty";
        _lineGridColumnQuantity.FieldName = "Quantity";
        _lineGridColumnQuantity.MinWidth = 26;
        _lineGridColumnQuantity.Name = "_lineGridColumnQuantity";
        _lineGridColumnQuantity.OptionsColumn.ReadOnly = true;
        _lineGridColumnQuantity.Visible = true;
        _lineGridColumnQuantity.VisibleIndex = 1;
        _lineGridColumnQuantity.Width = 38;
        // 
        // _lineGridColumnUnitPrice
        // 
        _lineGridColumnUnitPrice.AppearanceCell.Options.UseTextOptions = true;
        _lineGridColumnUnitPrice.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _lineGridColumnUnitPrice.AppearanceHeader.Options.UseTextOptions = true;
        _lineGridColumnUnitPrice.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _lineGridColumnUnitPrice.Caption = "Price";
        _lineGridColumnUnitPrice.FieldName = "UnitPrice";
        _lineGridColumnUnitPrice.MinWidth = 30;
        _lineGridColumnUnitPrice.Name = "_lineGridColumnUnitPrice";
        _lineGridColumnUnitPrice.OptionsColumn.ReadOnly = true;
        _lineGridColumnUnitPrice.Visible = true;
        _lineGridColumnUnitPrice.VisibleIndex = 2;
        _lineGridColumnUnitPrice.Width = 56;
        // 
        // _lineGridColumnLineTotal
        // 
        _lineGridColumnLineTotal.AppearanceCell.Options.UseTextOptions = true;
        _lineGridColumnLineTotal.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _lineGridColumnLineTotal.AppearanceHeader.Options.UseTextOptions = true;
        _lineGridColumnLineTotal.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _lineGridColumnLineTotal.Caption = "Total";
        _lineGridColumnLineTotal.FieldName = "LineTotal";
        _lineGridColumnLineTotal.MinWidth = 30;
        _lineGridColumnLineTotal.Name = "_lineGridColumnLineTotal";
        _lineGridColumnLineTotal.OptionsColumn.ReadOnly = true;
        _lineGridColumnLineTotal.Visible = true;
        _lineGridColumnLineTotal.VisibleIndex = 3;
        _lineGridColumnLineTotal.Width = 60;
        // 
        // _lineGridColumnNotes
        // 
        _lineGridColumnNotes.Caption = "Notes";
        _lineGridColumnNotes.FieldName = "Notes";
        _lineGridColumnNotes.MinWidth = 30;
        _lineGridColumnNotes.Name = "_lineGridColumnNotes";
        _lineGridColumnNotes.OptionsColumn.ReadOnly = true;
        _lineGridColumnNotes.Width = 80;
        // 
        // _lineGridColumnRemove
        // 
        _lineGridColumnRemove.Caption = "Delete";
        _lineGridColumnRemove.ColumnEdit = _lineRemoveEdit;
        _lineGridColumnRemove.FieldName = "RemoveLine";
        _lineGridColumnRemove.MinWidth = 40;
        _lineGridColumnRemove.Name = "_lineGridColumnRemove";
        _lineGridColumnRemove.OptionsColumn.AllowSort = DevExpress.Utils.DefaultBoolean.False;
        _lineGridColumnRemove.OptionsColumn.FixedWidth = true;
        _lineGridColumnRemove.OptionsFilter.AllowFilter = false;
        _lineGridColumnRemove.ShowButtonMode = DevExpress.XtraGrid.Views.Base.ShowButtonModeEnum.ShowAlways;
        _lineGridColumnRemove.UnboundDataType = typeof(string);
        _lineGridColumnRemove.Visible = true;
        _lineGridColumnRemove.VisibleIndex = 4;
        _lineGridColumnRemove.Width = 40;
        // 
        // _lineRemoveEdit
        // 
        _lineRemoveEdit.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] { new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Delete) });
        _lineRemoveEdit.Name = "_lineRemoveEdit";
        _lineRemoveEdit.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.HideTextEditor;
        // 
        // pnlCartActions
        // 
        pnlCartActions.AutoSize = true;
        pnlCartActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pnlCartActions.ColumnCount = 1;
        pnlCartActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        pnlCartActions.Controls.Add(tlpCartActions, 0, 0);
        pnlCartActions.Dock = DockStyle.Bottom;
        pnlCartActions.Location = new Point(0, 281);
        pnlCartActions.Margin = new Padding(0);
        pnlCartActions.Name = "pnlCartActions";
        pnlCartActions.RowCount = 1;
        pnlCartActions.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        pnlCartActions.Size = new Size(382, 40);
        pnlCartActions.TabIndex = 1;
        // 
        // tlpCartActions
        // 
        tlpCartActions.BackColor = Color.FromArgb(248, 250, 252);
        tlpCartActions.ColumnCount = 7;
        tlpCartActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        tlpCartActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        tlpCartActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        tlpCartActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        tlpCartActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        tlpCartActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        tlpCartActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        tlpCartActions.Controls.Add(_decreaseQuantityButton, 0, 0);
        tlpCartActions.Controls.Add(_increaseQuantityButton, 1, 0);
        tlpCartActions.Controls.Add(_editQuantityButton, 2, 0);
        tlpCartActions.Controls.Add(_editLineNotesButton, 3, 0);
        tlpCartActions.Controls.Add(_overridePriceButton, 4, 0);
        tlpCartActions.Controls.Add(_voidLineButton, 5, 0);
        tlpCartActions.Controls.Add(_removeLineButton, 6, 0);
        tlpCartActions.Dock = DockStyle.Fill;
        tlpCartActions.Location = new Point(0, 0);
        tlpCartActions.Margin = new Padding(0);
        tlpCartActions.Name = "tlpCartActions";
        tlpCartActions.Padding = new Padding(2);
        tlpCartActions.RowCount = 1;
        tlpCartActions.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tlpCartActions.Size = new Size(382, 40);
        tlpCartActions.TabIndex = 0;
        // 
        // _decreaseQuantityButton
        // 
        _decreaseQuantityButton.Appearance.BackColor = Color.White;
        _decreaseQuantityButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _decreaseQuantityButton.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _decreaseQuantityButton.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _decreaseQuantityButton.Appearance.Options.UseBackColor = true;
        _decreaseQuantityButton.Appearance.Options.UseBorderColor = true;
        _decreaseQuantityButton.Appearance.Options.UseFont = true;
        _decreaseQuantityButton.Appearance.Options.UseForeColor = true;
        _decreaseQuantityButton.AutoSize = true;
        _decreaseQuantityButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _decreaseQuantityButton.Dock = DockStyle.Fill;
        _decreaseQuantityButton.Location = new Point(4, 3);
        _decreaseQuantityButton.Margin = new Padding(2, 1, 2, 1);
        _decreaseQuantityButton.Name = "_decreaseQuantityButton";
        _decreaseQuantityButton.Size = new Size(50, 34);
        _decreaseQuantityButton.TabIndex = 0;
        _decreaseQuantityButton.Text = "-";
        _decreaseQuantityButton.ToolTip = "Decrease Quantity";
        _decreaseQuantityButton.Click += DecreaseQuantityButton_Click;
        // 
        // _increaseQuantityButton
        // 
        _increaseQuantityButton.Appearance.BackColor = Color.White;
        _increaseQuantityButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _increaseQuantityButton.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _increaseQuantityButton.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _increaseQuantityButton.Appearance.Options.UseBackColor = true;
        _increaseQuantityButton.Appearance.Options.UseBorderColor = true;
        _increaseQuantityButton.Appearance.Options.UseFont = true;
        _increaseQuantityButton.Appearance.Options.UseForeColor = true;
        _increaseQuantityButton.AutoSize = true;
        _increaseQuantityButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _increaseQuantityButton.Dock = DockStyle.Fill;
        _increaseQuantityButton.Location = new Point(58, 3);
        _increaseQuantityButton.Margin = new Padding(2, 1, 2, 1);
        _increaseQuantityButton.Name = "_increaseQuantityButton";
        _increaseQuantityButton.Size = new Size(50, 34);
        _increaseQuantityButton.TabIndex = 1;
        _increaseQuantityButton.Text = "+";
        _increaseQuantityButton.ToolTip = "Increase Quantity";
        _increaseQuantityButton.Click += IncreaseQuantityButton_Click;
        // 
        // _editQuantityButton
        // 
        _editQuantityButton.Appearance.BackColor = Color.White;
        _editQuantityButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _editQuantityButton.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _editQuantityButton.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _editQuantityButton.Appearance.Options.UseBackColor = true;
        _editQuantityButton.Appearance.Options.UseBorderColor = true;
        _editQuantityButton.Appearance.Options.UseFont = true;
        _editQuantityButton.Appearance.Options.UseForeColor = true;
        _editQuantityButton.AutoSize = true;
        _editQuantityButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _editQuantityButton.Dock = DockStyle.Fill;
        _editQuantityButton.Location = new Point(112, 3);
        _editQuantityButton.Margin = new Padding(2, 1, 2, 1);
        _editQuantityButton.Name = "_editQuantityButton";
        _editQuantityButton.Size = new Size(50, 34);
        _editQuantityButton.TabIndex = 2;
        _editQuantityButton.Text = "Qty";
        _editQuantityButton.ToolTip = "Edit Quantity";
        _editQuantityButton.Click += EditQuantityButton_Click;
        // 
        // _editLineNotesButton
        // 
        _editLineNotesButton.Appearance.BackColor = Color.White;
        _editLineNotesButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _editLineNotesButton.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _editLineNotesButton.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _editLineNotesButton.Appearance.Options.UseBackColor = true;
        _editLineNotesButton.Appearance.Options.UseBorderColor = true;
        _editLineNotesButton.Appearance.Options.UseFont = true;
        _editLineNotesButton.Appearance.Options.UseForeColor = true;
        _editLineNotesButton.AutoSize = true;
        _editLineNotesButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _editLineNotesButton.Dock = DockStyle.Fill;
        _editLineNotesButton.Location = new Point(166, 3);
        _editLineNotesButton.Margin = new Padding(2, 1, 2, 1);
        _editLineNotesButton.Name = "_editLineNotesButton";
        _editLineNotesButton.Size = new Size(50, 34);
        _editLineNotesButton.TabIndex = 3;
        _editLineNotesButton.Text = "Notes";
        _editLineNotesButton.ToolTip = "Add Notes";
        _editLineNotesButton.Click += EditLineNotesButton_Click;
        // 
        // _overridePriceButton
        // 
        _overridePriceButton.Appearance.BackColor = Color.White;
        _overridePriceButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _overridePriceButton.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _overridePriceButton.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _overridePriceButton.Appearance.Options.UseBackColor = true;
        _overridePriceButton.Appearance.Options.UseBorderColor = true;
        _overridePriceButton.Appearance.Options.UseFont = true;
        _overridePriceButton.Appearance.Options.UseForeColor = true;
        _overridePriceButton.AutoSize = true;
        _overridePriceButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _overridePriceButton.Dock = DockStyle.Fill;
        _overridePriceButton.Location = new Point(220, 3);
        _overridePriceButton.Margin = new Padding(2, 1, 2, 1);
        _overridePriceButton.Name = "_overridePriceButton";
        _overridePriceButton.Size = new Size(50, 34);
        _overridePriceButton.TabIndex = 4;
        _overridePriceButton.Text = "Price";
        _overridePriceButton.ToolTip = "Override Price";
        _overridePriceButton.Click += OverridePriceButton_Click;
        // 
        // _voidLineButton
        // 
        _voidLineButton.Appearance.BackColor = Color.White;
        _voidLineButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _voidLineButton.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _voidLineButton.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _voidLineButton.Appearance.Options.UseBackColor = true;
        _voidLineButton.Appearance.Options.UseBorderColor = true;
        _voidLineButton.Appearance.Options.UseFont = true;
        _voidLineButton.Appearance.Options.UseForeColor = true;
        _voidLineButton.AutoSize = true;
        _voidLineButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _voidLineButton.Dock = DockStyle.Fill;
        _voidLineButton.Location = new Point(274, 3);
        _voidLineButton.Margin = new Padding(2, 1, 2, 1);
        _voidLineButton.Name = "_voidLineButton";
        _voidLineButton.Size = new Size(50, 34);
        _voidLineButton.TabIndex = 5;
        _voidLineButton.Text = "Void";
        _voidLineButton.ToolTip = "Void Item";
        _voidLineButton.Click += VoidLineButton_Click;
        // 
        // _removeLineButton
        // 
        _removeLineButton.Appearance.BackColor = Color.White;
        _removeLineButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _removeLineButton.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _removeLineButton.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _removeLineButton.Appearance.Options.UseBackColor = true;
        _removeLineButton.Appearance.Options.UseBorderColor = true;
        _removeLineButton.Appearance.Options.UseFont = true;
        _removeLineButton.Appearance.Options.UseForeColor = true;
        _removeLineButton.AutoSize = true;
        _removeLineButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _removeLineButton.Dock = DockStyle.Fill;
        _removeLineButton.Location = new Point(328, 3);
        _removeLineButton.Margin = new Padding(2, 1, 2, 1);
        _removeLineButton.Name = "_removeLineButton";
        _removeLineButton.Size = new Size(50, 34);
        _removeLineButton.TabIndex = 6;
        _removeLineButton.Text = "Delete";
        _removeLineButton.ToolTip = "Delete Item";
        _removeLineButton.Click += RemoveLineButton_Click;
        // 
        // pnlTotals
        // 
        pnlTotals.AutoSize = true;
        pnlTotals.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pnlTotals.BackColor = Color.White;
        pnlTotals.Controls.Add(tlpSummary);
        pnlTotals.Dock = DockStyle.Fill;
        pnlTotals.Location = new Point(0, 401);
        pnlTotals.Margin = new Padding(0);
        pnlTotals.Name = "pnlTotals";
        pnlTotals.Padding = new Padding(0, 2, 0, 2);
        pnlTotals.Size = new Size(382, 60);
        pnlTotals.TabIndex = 2;
        // 
        // tlpSummary
        // 
        tlpSummary.BackColor = Color.Transparent;
        tlpSummary.ColumnCount = 4;
        tlpSummary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
        tlpSummary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22F));
        tlpSummary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
        tlpSummary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22F));
        tlpSummary.Controls.Add(lblSummarySubtotalText, 0, 0);
        tlpSummary.Controls.Add(_lblSummarySubtotal, 1, 0);
        tlpSummary.Controls.Add(lblSummaryDiscountText, 2, 0);
        tlpSummary.Controls.Add(_lblSummaryDiscount, 3, 0);
        tlpSummary.Controls.Add(lblSummaryTaxText, 0, 1);
        tlpSummary.Controls.Add(_lblSummaryTax, 1, 1);
        tlpSummary.Controls.Add(lblSummaryServiceChargeText, 2, 1);
        tlpSummary.Controls.Add(_lblSummaryService, 3, 1);
        tlpSummary.Controls.Add(lblTotalPayableText, 0, 2);
        tlpSummary.Controls.Add(_lblSummaryTotalPayable, 3, 2);
        tlpSummary.Controls.Add(lblBalanceDueText, 0, 3);
        tlpSummary.Controls.Add(_paymentBalanceLabel, 3, 3);
        tlpSummary.Dock = DockStyle.Fill;
        tlpSummary.Location = new Point(0, 2);
        tlpSummary.Margin = new Padding(0);
        tlpSummary.Name = "tlpSummary";
        tlpSummary.RowCount = 4;
        tlpSummary.RowStyles.Add(new RowStyle(SizeType.Percent, 24F));
        tlpSummary.RowStyles.Add(new RowStyle(SizeType.Percent, 24F));
        tlpSummary.RowStyles.Add(new RowStyle(SizeType.Percent, 26F));
        tlpSummary.RowStyles.Add(new RowStyle(SizeType.Percent, 26F));
        tlpSummary.Size = new Size(382, 56);
        tlpSummary.TabIndex = 0;
        // 
        // lblSummarySubtotalText
        // 
        lblSummarySubtotalText.Appearance.Font = new Font("Segoe UI", 8.5F);
        lblSummarySubtotalText.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        lblSummarySubtotalText.Appearance.Options.UseFont = true;
        lblSummarySubtotalText.Appearance.Options.UseForeColor = true;
        lblSummarySubtotalText.Appearance.Options.UseTextOptions = true;
        lblSummarySubtotalText.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        lblSummarySubtotalText.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblSummarySubtotalText.AutoSizeMode = LabelAutoSizeMode.None;
        lblSummarySubtotalText.Dock = DockStyle.Fill;
        lblSummarySubtotalText.Location = new Point(0, 0);
        lblSummarySubtotalText.Margin = new Padding(0);
        lblSummarySubtotalText.Name = "lblSummarySubtotalText";
        lblSummarySubtotalText.Padding = new Padding(2, 0, 2, 0);
        lblSummarySubtotalText.Size = new Size(106, 13);
        lblSummarySubtotalText.TabIndex = 0;
        lblSummarySubtotalText.Text = "Subtotal";
        // 
        // _lblSummarySubtotal
        // 
        _lblSummarySubtotal.Appearance.Font = new Font("Segoe UI", 8.5F);
        _lblSummarySubtotal.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _lblSummarySubtotal.Appearance.Options.UseFont = true;
        _lblSummarySubtotal.Appearance.Options.UseForeColor = true;
        _lblSummarySubtotal.Appearance.Options.UseTextOptions = true;
        _lblSummarySubtotal.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _lblSummarySubtotal.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblSummarySubtotal.AutoSizeMode = LabelAutoSizeMode.None;
        _lblSummarySubtotal.Dock = DockStyle.Fill;
        _lblSummarySubtotal.Location = new Point(106, 0);
        _lblSummarySubtotal.Margin = new Padding(0);
        _lblSummarySubtotal.Name = "_lblSummarySubtotal";
        _lblSummarySubtotal.Padding = new Padding(2, 0, 8, 0);
        _lblSummarySubtotal.Size = new Size(84, 13);
        _lblSummarySubtotal.TabIndex = 1;
        _lblSummarySubtotal.Text = "0.00";
        // 
        // lblSummaryDiscountText
        // 
        lblSummaryDiscountText.Appearance.Font = new Font("Segoe UI", 8.5F);
        lblSummaryDiscountText.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        lblSummaryDiscountText.Appearance.Options.UseFont = true;
        lblSummaryDiscountText.Appearance.Options.UseForeColor = true;
        lblSummaryDiscountText.Appearance.Options.UseTextOptions = true;
        lblSummaryDiscountText.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        lblSummaryDiscountText.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblSummaryDiscountText.AutoSizeMode = LabelAutoSizeMode.None;
        lblSummaryDiscountText.Dock = DockStyle.Fill;
        lblSummaryDiscountText.Location = new Point(190, 0);
        lblSummaryDiscountText.Margin = new Padding(0);
        lblSummaryDiscountText.Name = "lblSummaryDiscountText";
        lblSummaryDiscountText.Padding = new Padding(2, 0, 2, 0);
        lblSummaryDiscountText.Size = new Size(106, 13);
        lblSummaryDiscountText.TabIndex = 2;
        lblSummaryDiscountText.Text = "Discount";
        // 
        // _lblSummaryDiscount
        // 
        _lblSummaryDiscount.Appearance.Font = new Font("Segoe UI", 8.5F);
        _lblSummaryDiscount.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _lblSummaryDiscount.Appearance.Options.UseFont = true;
        _lblSummaryDiscount.Appearance.Options.UseForeColor = true;
        _lblSummaryDiscount.Appearance.Options.UseTextOptions = true;
        _lblSummaryDiscount.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _lblSummaryDiscount.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblSummaryDiscount.AutoSizeMode = LabelAutoSizeMode.None;
        _lblSummaryDiscount.Dock = DockStyle.Fill;
        _lblSummaryDiscount.Location = new Point(296, 0);
        _lblSummaryDiscount.Margin = new Padding(0);
        _lblSummaryDiscount.Name = "_lblSummaryDiscount";
        _lblSummaryDiscount.Padding = new Padding(2, 0, 8, 0);
        _lblSummaryDiscount.Size = new Size(86, 13);
        _lblSummaryDiscount.TabIndex = 3;
        _lblSummaryDiscount.Text = "0.00";
        // 
        // lblSummaryTaxText
        // 
        lblSummaryTaxText.Appearance.Font = new Font("Segoe UI", 8.5F);
        lblSummaryTaxText.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        lblSummaryTaxText.Appearance.Options.UseFont = true;
        lblSummaryTaxText.Appearance.Options.UseForeColor = true;
        lblSummaryTaxText.Appearance.Options.UseTextOptions = true;
        lblSummaryTaxText.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        lblSummaryTaxText.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblSummaryTaxText.AutoSizeMode = LabelAutoSizeMode.None;
        lblSummaryTaxText.Dock = DockStyle.Fill;
        lblSummaryTaxText.Location = new Point(0, 13);
        lblSummaryTaxText.Margin = new Padding(0);
        lblSummaryTaxText.Name = "lblSummaryTaxText";
        lblSummaryTaxText.Padding = new Padding(2, 0, 2, 0);
        lblSummaryTaxText.Size = new Size(106, 13);
        lblSummaryTaxText.TabIndex = 4;
        lblSummaryTaxText.Text = "Tax";
        // 
        // _lblSummaryTax
        // 
        _lblSummaryTax.Appearance.Font = new Font("Segoe UI", 8.5F);
        _lblSummaryTax.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _lblSummaryTax.Appearance.Options.UseFont = true;
        _lblSummaryTax.Appearance.Options.UseForeColor = true;
        _lblSummaryTax.Appearance.Options.UseTextOptions = true;
        _lblSummaryTax.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _lblSummaryTax.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblSummaryTax.AutoSizeMode = LabelAutoSizeMode.None;
        _lblSummaryTax.Dock = DockStyle.Fill;
        _lblSummaryTax.Location = new Point(106, 13);
        _lblSummaryTax.Margin = new Padding(0);
        _lblSummaryTax.Name = "_lblSummaryTax";
        _lblSummaryTax.Padding = new Padding(2, 0, 8, 0);
        _lblSummaryTax.Size = new Size(84, 13);
        _lblSummaryTax.TabIndex = 5;
        _lblSummaryTax.Text = "0.00";
        // 
        // lblSummaryServiceChargeText
        // 
        lblSummaryServiceChargeText.Appearance.Font = new Font("Segoe UI", 8.5F);
        lblSummaryServiceChargeText.Appearance.ForeColor = Color.FromArgb(100, 116, 139);
        lblSummaryServiceChargeText.Appearance.Options.UseFont = true;
        lblSummaryServiceChargeText.Appearance.Options.UseForeColor = true;
        lblSummaryServiceChargeText.Appearance.Options.UseTextOptions = true;
        lblSummaryServiceChargeText.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        lblSummaryServiceChargeText.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblSummaryServiceChargeText.AutoSizeMode = LabelAutoSizeMode.None;
        lblSummaryServiceChargeText.Dock = DockStyle.Fill;
        lblSummaryServiceChargeText.Location = new Point(190, 13);
        lblSummaryServiceChargeText.Margin = new Padding(0);
        lblSummaryServiceChargeText.Name = "lblSummaryServiceChargeText";
        lblSummaryServiceChargeText.Padding = new Padding(2, 0, 2, 0);
        lblSummaryServiceChargeText.Size = new Size(106, 13);
        lblSummaryServiceChargeText.TabIndex = 6;
        lblSummaryServiceChargeText.Text = "Service Charge";
        // 
        // _lblSummaryService
        // 
        _lblSummaryService.Appearance.Font = new Font("Segoe UI", 8.5F);
        _lblSummaryService.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _lblSummaryService.Appearance.Options.UseFont = true;
        _lblSummaryService.Appearance.Options.UseForeColor = true;
        _lblSummaryService.Appearance.Options.UseTextOptions = true;
        _lblSummaryService.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _lblSummaryService.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblSummaryService.AutoSizeMode = LabelAutoSizeMode.None;
        _lblSummaryService.Dock = DockStyle.Fill;
        _lblSummaryService.Location = new Point(296, 13);
        _lblSummaryService.Margin = new Padding(0);
        _lblSummaryService.Name = "_lblSummaryService";
        _lblSummaryService.Padding = new Padding(2, 0, 8, 0);
        _lblSummaryService.Size = new Size(86, 13);
        _lblSummaryService.TabIndex = 7;
        _lblSummaryService.Text = "0.00";
        // 
        // lblTotalPayableText
        // 
        lblTotalPayableText.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        lblTotalPayableText.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        lblTotalPayableText.Appearance.Options.UseFont = true;
        lblTotalPayableText.Appearance.Options.UseForeColor = true;
        lblTotalPayableText.Appearance.Options.UseTextOptions = true;
        lblTotalPayableText.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        lblTotalPayableText.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblTotalPayableText.AutoSizeMode = LabelAutoSizeMode.None;
        tlpSummary.SetColumnSpan(lblTotalPayableText, 3);
        lblTotalPayableText.Dock = DockStyle.Fill;
        lblTotalPayableText.Location = new Point(0, 26);
        lblTotalPayableText.Margin = new Padding(0);
        lblTotalPayableText.Name = "lblTotalPayableText";
        lblTotalPayableText.Padding = new Padding(2, 0, 2, 0);
        lblTotalPayableText.Size = new Size(296, 14);
        lblTotalPayableText.TabIndex = 8;
        lblTotalPayableText.Text = "TOTAL PAYABLE";
        // 
        // _lblSummaryTotalPayable
        // 
        _lblSummaryTotalPayable.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _lblSummaryTotalPayable.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _lblSummaryTotalPayable.Appearance.Options.UseFont = true;
        _lblSummaryTotalPayable.Appearance.Options.UseForeColor = true;
        _lblSummaryTotalPayable.Appearance.Options.UseTextOptions = true;
        _lblSummaryTotalPayable.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _lblSummaryTotalPayable.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblSummaryTotalPayable.AutoSizeMode = LabelAutoSizeMode.None;
        _lblSummaryTotalPayable.Dock = DockStyle.Fill;
        _lblSummaryTotalPayable.Location = new Point(296, 26);
        _lblSummaryTotalPayable.Margin = new Padding(0);
        _lblSummaryTotalPayable.Name = "_lblSummaryTotalPayable";
        _lblSummaryTotalPayable.Padding = new Padding(2, 0, 8, 0);
        _lblSummaryTotalPayable.Size = new Size(86, 14);
        _lblSummaryTotalPayable.TabIndex = 9;
        _lblSummaryTotalPayable.Text = "0.00";
        // 
        // lblBalanceDueText
        // 
        lblBalanceDueText.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        lblBalanceDueText.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        lblBalanceDueText.Appearance.Options.UseFont = true;
        lblBalanceDueText.Appearance.Options.UseForeColor = true;
        lblBalanceDueText.Appearance.Options.UseTextOptions = true;
        lblBalanceDueText.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        lblBalanceDueText.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblBalanceDueText.AutoSizeMode = LabelAutoSizeMode.None;
        tlpSummary.SetColumnSpan(lblBalanceDueText, 3);
        lblBalanceDueText.Dock = DockStyle.Fill;
        lblBalanceDueText.Location = new Point(0, 40);
        lblBalanceDueText.Margin = new Padding(0);
        lblBalanceDueText.Name = "lblBalanceDueText";
        lblBalanceDueText.Padding = new Padding(2, 0, 2, 0);
        lblBalanceDueText.Size = new Size(296, 16);
        lblBalanceDueText.TabIndex = 10;
        lblBalanceDueText.Text = "Balance Due";
        // 
        // _paymentBalanceLabel
        // 
        _paymentBalanceLabel.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _paymentBalanceLabel.Appearance.ForeColor = Color.FromArgb(30, 41, 59);
        _paymentBalanceLabel.Appearance.Options.UseFont = true;
        _paymentBalanceLabel.Appearance.Options.UseForeColor = true;
        _paymentBalanceLabel.Appearance.Options.UseTextOptions = true;
        _paymentBalanceLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _paymentBalanceLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _paymentBalanceLabel.AutoSizeMode = LabelAutoSizeMode.None;
        _paymentBalanceLabel.Dock = DockStyle.Fill;
        _paymentBalanceLabel.Location = new Point(296, 40);
        _paymentBalanceLabel.Margin = new Padding(0);
        _paymentBalanceLabel.Name = "_paymentBalanceLabel";
        _paymentBalanceLabel.Padding = new Padding(2, 0, 8, 0);
        _paymentBalanceLabel.Size = new Size(86, 16);
        _paymentBalanceLabel.TabIndex = 0;
        // 
        // pnlPaymentMethods
        // 
        pnlPaymentMethods.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pnlPaymentMethods.ColumnCount = 2;
        pnlPaymentMethods.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126F));
        pnlPaymentMethods.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        pnlPaymentMethods.Controls.Add(_methodsHeaderLabel, 0, 0);
        pnlPaymentMethods.Controls.Add(_paymentMethodLookup, 1, 0);
        pnlPaymentMethods.Dock = DockStyle.Fill;
        pnlPaymentMethods.Location = new Point(0, 461);
        pnlPaymentMethods.Margin = new Padding(0);
        pnlPaymentMethods.Name = "pnlPaymentMethods";
        pnlPaymentMethods.RowCount = 1;
        pnlPaymentMethods.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        pnlPaymentMethods.Size = new Size(382, 32);
        pnlPaymentMethods.TabIndex = 0;
        // 
        // _methodsHeaderLabel
        // 
        _methodsHeaderLabel.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _methodsHeaderLabel.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _methodsHeaderLabel.Appearance.Options.UseFont = true;
        _methodsHeaderLabel.Appearance.Options.UseForeColor = true;
        _methodsHeaderLabel.Appearance.Options.UseTextOptions = true;
        _methodsHeaderLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _methodsHeaderLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _methodsHeaderLabel.AutoSizeMode = LabelAutoSizeMode.None;
        _methodsHeaderLabel.Dock = DockStyle.Fill;
        _methodsHeaderLabel.Location = new Point(0, 0);
        _methodsHeaderLabel.Margin = new Padding(0, 0, 0, 4);
        _methodsHeaderLabel.MinimumSize = new Size(0, 14);
        _methodsHeaderLabel.Name = "_methodsHeaderLabel";
        _methodsHeaderLabel.Padding = new Padding(0, 0, 8, 0);
        _methodsHeaderLabel.Size = new Size(126, 28);
        _methodsHeaderLabel.TabIndex = 1;
        _methodsHeaderLabel.Text = "PAYMENT METHOD";
        // 
        // _paymentMethodLookup
        // 
        _paymentMethodLookup.Dock = DockStyle.Fill;
        _paymentMethodLookup.Location = new Point(126, 0);
        _paymentMethodLookup.Margin = new Padding(0);
        _paymentMethodLookup.Name = "_paymentMethodLookup";
        _paymentMethodLookup.Properties.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _paymentMethodLookup.Properties.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _paymentMethodLookup.Properties.Appearance.Options.UseFont = true;
        _paymentMethodLookup.Properties.Appearance.Options.UseForeColor = true;
        _paymentMethodLookup.Properties.AppearanceDropDown.Font = new Font("Segoe UI", 9.5F);
        _paymentMethodLookup.Properties.AppearanceDropDown.Options.UseFont = true;
        _paymentMethodLookup.Properties.AutoHeight = false;
        _paymentMethodLookup.Properties.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] { new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo) });
        _paymentMethodLookup.Properties.NullText = "Select Payment Method";
        _paymentMethodLookup.Properties.ShowFooter = false;
        _paymentMethodLookup.Properties.ShowHeader = false;
        _paymentMethodLookup.Size = new Size(256, 32);
        _paymentMethodLookup.TabIndex = 2;
        // 
        // pnlAmountTendered
        // 
        pnlAmountTendered.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pnlAmountTendered.ColumnCount = 5;
        pnlAmountTendered.ColumnStyles.Add(new ColumnStyle());
        pnlAmountTendered.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
        pnlAmountTendered.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 62F));
        pnlAmountTendered.ColumnStyles.Add(new ColumnStyle());
        pnlAmountTendered.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        pnlAmountTendered.Controls.Add(_amountTitleLabel, 0, 0);
        pnlAmountTendered.Controls.Add(_amountEdit, 1, 0);
        pnlAmountTendered.Controls.Add(_exactAmountButton, 2, 0);
        pnlAmountTendered.Controls.Add(_changeTitleLabel, 3, 0);
        pnlAmountTendered.Controls.Add(_changeValueLabel, 4, 0);
        pnlAmountTendered.Dock = DockStyle.Fill;
        pnlAmountTendered.Location = new Point(0, 493);
        pnlAmountTendered.Margin = new Padding(0);
        pnlAmountTendered.Name = "pnlAmountTendered";
        pnlAmountTendered.Padding = new Padding(0, 4, 0, 4);
        pnlAmountTendered.RowCount = 1;
        pnlAmountTendered.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        pnlAmountTendered.Size = new Size(382, 40);
        pnlAmountTendered.TabIndex = 1;
        // 
        // _amountTitleLabel
        // 
        _amountTitleLabel.Anchor = AnchorStyles.Left;
        _amountTitleLabel.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _amountTitleLabel.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _amountTitleLabel.Appearance.Options.UseFont = true;
        _amountTitleLabel.Appearance.Options.UseForeColor = true;
        _amountTitleLabel.Appearance.Options.UseTextOptions = true;
        _amountTitleLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _amountTitleLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _amountTitleLabel.Location = new Point(0, 13);
        _amountTitleLabel.Margin = new Padding(0, 0, 6, 0);
        _amountTitleLabel.MinimumSize = new Size(0, 14);
        _amountTitleLabel.Name = "_amountTitleLabel";
        _amountTitleLabel.Size = new Size(109, 14);
        _amountTitleLabel.TabIndex = 0;
        _amountTitleLabel.Text = "AMOUNT TENDERED";
        // 
        // _amountEdit
        // 
        _amountEdit.Dock = DockStyle.Fill;
        _amountEdit.Location = new Point(115, 4);
        _amountEdit.Margin = new Padding(0);
        _amountEdit.Name = "_amountEdit";
        _amountEdit.Properties.Appearance.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        _amountEdit.Properties.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _amountEdit.Properties.Appearance.Options.UseFont = true;
        _amountEdit.Properties.Appearance.Options.UseForeColor = true;
        _amountEdit.Properties.Appearance.Options.UseTextOptions = true;
        _amountEdit.Properties.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _amountEdit.Properties.AutoHeight = false;
        _amountEdit.Size = new Size(91, 32);
        _amountEdit.TabIndex = 0;
        _amountEdit.EditValueChanged += AmountEdit_EditValueChanged;
        // 
        // _exactAmountButton
        // 
        _exactAmountButton.Appearance.BackColor = Color.FromArgb(37, 99, 235);
        _exactAmountButton.Appearance.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        _exactAmountButton.Appearance.ForeColor = Color.White;
        _exactAmountButton.Appearance.Options.UseBackColor = true;
        _exactAmountButton.Appearance.Options.UseFont = true;
        _exactAmountButton.Appearance.Options.UseForeColor = true;
        _exactAmountButton.Dock = DockStyle.Fill;
        _exactAmountButton.Location = new Point(210, 4);
        _exactAmountButton.Margin = new Padding(4, 0, 4, 0);
        _exactAmountButton.Name = "_exactAmountButton";
        _exactAmountButton.Size = new Size(54, 32);
        _exactAmountButton.TabIndex = 1;
        _exactAmountButton.Text = "Exact";
        _exactAmountButton.Click += ExactAmountButton_Click;
        // 
        // _changeTitleLabel
        // 
        _changeTitleLabel.Anchor = AnchorStyles.Left;
        _changeTitleLabel.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _changeTitleLabel.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _changeTitleLabel.Appearance.Options.UseFont = true;
        _changeTitleLabel.Appearance.Options.UseForeColor = true;
        _changeTitleLabel.Appearance.Options.UseTextOptions = true;
        _changeTitleLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _changeTitleLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _changeTitleLabel.Location = new Point(268, 13);
        _changeTitleLabel.Margin = new Padding(0, 0, 6, 0);
        _changeTitleLabel.MinimumSize = new Size(0, 14);
        _changeTitleLabel.Name = "_changeTitleLabel";
        _changeTitleLabel.Size = new Size(46, 14);
        _changeTitleLabel.TabIndex = 1;
        _changeTitleLabel.Text = "CHANGE";
        // 
        // _changeValueLabel
        // 
        _changeValueLabel.Appearance.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        _changeValueLabel.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _changeValueLabel.Appearance.Options.UseFont = true;
        _changeValueLabel.Appearance.Options.UseForeColor = true;
        _changeValueLabel.Appearance.Options.UseTextOptions = true;
        _changeValueLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _changeValueLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _changeValueLabel.AutoSizeMode = LabelAutoSizeMode.None;
        _changeValueLabel.Dock = DockStyle.Fill;
        _changeValueLabel.Location = new Point(320, 4);
        _changeValueLabel.Margin = new Padding(0);
        _changeValueLabel.MinimumSize = new Size(0, 26);
        _changeValueLabel.Name = "_changeValueLabel";
        _changeValueLabel.Size = new Size(62, 32);
        _changeValueLabel.TabIndex = 3;
        _changeValueLabel.Text = "0.00";
        // 
        // pnlCashModule
        // 
        pnlCashModule.BackColor = Color.White;
        pnlCashModule.ColumnCount = 2;
        pnlCashModule.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
        pnlCashModule.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        pnlCashModule.Controls.Add(pnlKeypad, 0, 0);
        pnlCashModule.Controls.Add(pnlQuickCash, 1, 0);
        pnlCashModule.Dock = DockStyle.Fill;
        pnlCashModule.Location = new Point(0, 533);
        pnlCashModule.Margin = new Padding(0);
        pnlCashModule.Name = "pnlCashModule";
        pnlCashModule.RowCount = 1;
        pnlCashModule.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        pnlCashModule.Size = new Size(382, 114);
        pnlCashModule.TabIndex = 6;
        // 
        // pnlKeypad
        // 
        pnlKeypad.ColumnCount = 3;
        pnlKeypad.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
        pnlKeypad.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        pnlKeypad.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        pnlKeypad.Controls.Add(_keypad7Button, 0, 0);
        pnlKeypad.Controls.Add(_keypad8Button, 1, 0);
        pnlKeypad.Controls.Add(_keypad9Button, 2, 0);
        pnlKeypad.Controls.Add(_keypad4Button, 0, 1);
        pnlKeypad.Controls.Add(_keypad5Button, 1, 1);
        pnlKeypad.Controls.Add(_keypad6Button, 2, 1);
        pnlKeypad.Controls.Add(_keypad1Button, 0, 2);
        pnlKeypad.Controls.Add(_keypad2Button, 1, 2);
        pnlKeypad.Controls.Add(_keypad3Button, 2, 2);
        pnlKeypad.Controls.Add(_keypadDecimalButton, 0, 3);
        pnlKeypad.Controls.Add(_keypad0Button, 1, 3);
        pnlKeypad.Controls.Add(_keypadBackspaceButton, 2, 3);
        pnlKeypad.Controls.Add(_keypadClearButton, 0, 4);
        pnlKeypad.Dock = DockStyle.Fill;
        pnlKeypad.Location = new Point(0, 0);
        pnlKeypad.Margin = new Padding(0, 0, 4, 0);
        pnlKeypad.Name = "pnlKeypad";
        pnlKeypad.RowCount = 5;
        pnlKeypad.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
        pnlKeypad.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
        pnlKeypad.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
        pnlKeypad.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
        pnlKeypad.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
        pnlKeypad.Size = new Size(225, 114);
        pnlKeypad.TabIndex = 2;
        // 
        // _keypad7Button
        // 
        _keypad7Button.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypad7Button.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypad7Button.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypad7Button.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypad7Button.Appearance.Options.UseBackColor = true;
        _keypad7Button.Appearance.Options.UseBorderColor = true;
        _keypad7Button.Appearance.Options.UseFont = true;
        _keypad7Button.Appearance.Options.UseForeColor = true;
        _keypad7Button.Dock = DockStyle.Fill;
        _keypad7Button.Location = new Point(1, 1);
        _keypad7Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypad7Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypad7Button.Margin = new Padding(1);
        _keypad7Button.Name = "_keypad7Button";
        _keypad7Button.Size = new Size(73, 20);
        _keypad7Button.TabIndex = 0;
        _keypad7Button.Text = "7";
        _keypad7Button.Click += KeypadDigitButton_Click;
        // 
        // _keypad8Button
        // 
        _keypad8Button.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypad8Button.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypad8Button.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypad8Button.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypad8Button.Appearance.Options.UseBackColor = true;
        _keypad8Button.Appearance.Options.UseBorderColor = true;
        _keypad8Button.Appearance.Options.UseFont = true;
        _keypad8Button.Appearance.Options.UseForeColor = true;
        _keypad8Button.Dock = DockStyle.Fill;
        _keypad8Button.Location = new Point(76, 1);
        _keypad8Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypad8Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypad8Button.Margin = new Padding(1);
        _keypad8Button.Name = "_keypad8Button";
        _keypad8Button.Size = new Size(72, 20);
        _keypad8Button.TabIndex = 1;
        _keypad8Button.Text = "8";
        _keypad8Button.Click += KeypadDigitButton_Click;
        // 
        // _keypad9Button
        // 
        _keypad9Button.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypad9Button.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypad9Button.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypad9Button.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypad9Button.Appearance.Options.UseBackColor = true;
        _keypad9Button.Appearance.Options.UseBorderColor = true;
        _keypad9Button.Appearance.Options.UseFont = true;
        _keypad9Button.Appearance.Options.UseForeColor = true;
        _keypad9Button.Dock = DockStyle.Fill;
        _keypad9Button.Location = new Point(150, 1);
        _keypad9Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypad9Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypad9Button.Margin = new Padding(1);
        _keypad9Button.Name = "_keypad9Button";
        _keypad9Button.Size = new Size(74, 20);
        _keypad9Button.TabIndex = 2;
        _keypad9Button.Text = "9";
        _keypad9Button.Click += KeypadDigitButton_Click;
        // 
        // _keypad4Button
        // 
        _keypad4Button.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypad4Button.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypad4Button.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypad4Button.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypad4Button.Appearance.Options.UseBackColor = true;
        _keypad4Button.Appearance.Options.UseBorderColor = true;
        _keypad4Button.Appearance.Options.UseFont = true;
        _keypad4Button.Appearance.Options.UseForeColor = true;
        _keypad4Button.Dock = DockStyle.Fill;
        _keypad4Button.Location = new Point(1, 23);
        _keypad4Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypad4Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypad4Button.Margin = new Padding(1);
        _keypad4Button.Name = "_keypad4Button";
        _keypad4Button.Size = new Size(73, 20);
        _keypad4Button.TabIndex = 3;
        _keypad4Button.Text = "4";
        _keypad4Button.Click += KeypadDigitButton_Click;
        // 
        // _keypad5Button
        // 
        _keypad5Button.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypad5Button.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypad5Button.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypad5Button.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypad5Button.Appearance.Options.UseBackColor = true;
        _keypad5Button.Appearance.Options.UseBorderColor = true;
        _keypad5Button.Appearance.Options.UseFont = true;
        _keypad5Button.Appearance.Options.UseForeColor = true;
        _keypad5Button.Dock = DockStyle.Fill;
        _keypad5Button.Location = new Point(76, 23);
        _keypad5Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypad5Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypad5Button.Margin = new Padding(1);
        _keypad5Button.Name = "_keypad5Button";
        _keypad5Button.Size = new Size(72, 20);
        _keypad5Button.TabIndex = 4;
        _keypad5Button.Text = "5";
        _keypad5Button.Click += KeypadDigitButton_Click;
        // 
        // _keypad6Button
        // 
        _keypad6Button.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypad6Button.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypad6Button.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypad6Button.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypad6Button.Appearance.Options.UseBackColor = true;
        _keypad6Button.Appearance.Options.UseBorderColor = true;
        _keypad6Button.Appearance.Options.UseFont = true;
        _keypad6Button.Appearance.Options.UseForeColor = true;
        _keypad6Button.Dock = DockStyle.Fill;
        _keypad6Button.Location = new Point(150, 23);
        _keypad6Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypad6Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypad6Button.Margin = new Padding(1);
        _keypad6Button.Name = "_keypad6Button";
        _keypad6Button.Size = new Size(74, 20);
        _keypad6Button.TabIndex = 5;
        _keypad6Button.Text = "6";
        _keypad6Button.Click += KeypadDigitButton_Click;
        // 
        // _keypad1Button
        // 
        _keypad1Button.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypad1Button.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypad1Button.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypad1Button.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypad1Button.Appearance.Options.UseBackColor = true;
        _keypad1Button.Appearance.Options.UseBorderColor = true;
        _keypad1Button.Appearance.Options.UseFont = true;
        _keypad1Button.Appearance.Options.UseForeColor = true;
        _keypad1Button.Dock = DockStyle.Fill;
        _keypad1Button.Location = new Point(1, 45);
        _keypad1Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypad1Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypad1Button.Margin = new Padding(1);
        _keypad1Button.Name = "_keypad1Button";
        _keypad1Button.Size = new Size(73, 20);
        _keypad1Button.TabIndex = 6;
        _keypad1Button.Text = "1";
        _keypad1Button.Click += KeypadDigitButton_Click;
        // 
        // _keypad2Button
        // 
        _keypad2Button.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypad2Button.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypad2Button.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypad2Button.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypad2Button.Appearance.Options.UseBackColor = true;
        _keypad2Button.Appearance.Options.UseBorderColor = true;
        _keypad2Button.Appearance.Options.UseFont = true;
        _keypad2Button.Appearance.Options.UseForeColor = true;
        _keypad2Button.Dock = DockStyle.Fill;
        _keypad2Button.Location = new Point(76, 45);
        _keypad2Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypad2Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypad2Button.Margin = new Padding(1);
        _keypad2Button.Name = "_keypad2Button";
        _keypad2Button.Size = new Size(72, 20);
        _keypad2Button.TabIndex = 7;
        _keypad2Button.Text = "2";
        _keypad2Button.Click += KeypadDigitButton_Click;
        // 
        // _keypad3Button
        // 
        _keypad3Button.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypad3Button.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypad3Button.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypad3Button.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypad3Button.Appearance.Options.UseBackColor = true;
        _keypad3Button.Appearance.Options.UseBorderColor = true;
        _keypad3Button.Appearance.Options.UseFont = true;
        _keypad3Button.Appearance.Options.UseForeColor = true;
        _keypad3Button.Dock = DockStyle.Fill;
        _keypad3Button.Location = new Point(150, 45);
        _keypad3Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypad3Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypad3Button.Margin = new Padding(1);
        _keypad3Button.Name = "_keypad3Button";
        _keypad3Button.Size = new Size(74, 20);
        _keypad3Button.TabIndex = 8;
        _keypad3Button.Text = "3";
        _keypad3Button.Click += KeypadDigitButton_Click;
        // 
        // _keypadDecimalButton
        // 
        _keypadDecimalButton.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypadDecimalButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypadDecimalButton.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypadDecimalButton.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypadDecimalButton.Appearance.Options.UseBackColor = true;
        _keypadDecimalButton.Appearance.Options.UseBorderColor = true;
        _keypadDecimalButton.Appearance.Options.UseFont = true;
        _keypadDecimalButton.Appearance.Options.UseForeColor = true;
        _keypadDecimalButton.Dock = DockStyle.Fill;
        _keypadDecimalButton.Location = new Point(1, 67);
        _keypadDecimalButton.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypadDecimalButton.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypadDecimalButton.Margin = new Padding(1);
        _keypadDecimalButton.Name = "_keypadDecimalButton";
        _keypadDecimalButton.Size = new Size(73, 20);
        _keypadDecimalButton.TabIndex = 9;
        _keypadDecimalButton.Text = ".";
        _keypadDecimalButton.Click += KeypadDecimalButton_Click;
        // 
        // _keypad0Button
        // 
        _keypad0Button.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypad0Button.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypad0Button.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypad0Button.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypad0Button.Appearance.Options.UseBackColor = true;
        _keypad0Button.Appearance.Options.UseBorderColor = true;
        _keypad0Button.Appearance.Options.UseFont = true;
        _keypad0Button.Appearance.Options.UseForeColor = true;
        _keypad0Button.Dock = DockStyle.Fill;
        _keypad0Button.Location = new Point(76, 67);
        _keypad0Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypad0Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypad0Button.Margin = new Padding(1);
        _keypad0Button.Name = "_keypad0Button";
        _keypad0Button.Size = new Size(72, 20);
        _keypad0Button.TabIndex = 10;
        _keypad0Button.Text = "0";
        _keypad0Button.Click += KeypadDigitButton_Click;
        // 
        // _keypadBackspaceButton
        // 
        _keypadBackspaceButton.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypadBackspaceButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypadBackspaceButton.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypadBackspaceButton.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypadBackspaceButton.Appearance.Options.UseBackColor = true;
        _keypadBackspaceButton.Appearance.Options.UseBorderColor = true;
        _keypadBackspaceButton.Appearance.Options.UseFont = true;
        _keypadBackspaceButton.Appearance.Options.UseForeColor = true;
        _keypadBackspaceButton.Dock = DockStyle.Fill;
        _keypadBackspaceButton.Location = new Point(150, 67);
        _keypadBackspaceButton.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypadBackspaceButton.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypadBackspaceButton.Margin = new Padding(1);
        _keypadBackspaceButton.Name = "_keypadBackspaceButton";
        _keypadBackspaceButton.Size = new Size(74, 20);
        _keypadBackspaceButton.TabIndex = 11;
        _keypadBackspaceButton.Text = "⌫";
        _keypadBackspaceButton.Click += KeypadBackspaceButton_Click;
        // 
        // _keypadClearButton
        // 
        _keypadClearButton.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _keypadClearButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _keypadClearButton.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _keypadClearButton.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        _keypadClearButton.Appearance.Options.UseBackColor = true;
        _keypadClearButton.Appearance.Options.UseBorderColor = true;
        _keypadClearButton.Appearance.Options.UseFont = true;
        _keypadClearButton.Appearance.Options.UseForeColor = true;
        pnlKeypad.SetColumnSpan(_keypadClearButton, 3);
        _keypadClearButton.Dock = DockStyle.Fill;
        _keypadClearButton.Location = new Point(1, 89);
        _keypadClearButton.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _keypadClearButton.LookAndFeel.UseDefaultLookAndFeel = false;
        _keypadClearButton.Margin = new Padding(1);
        _keypadClearButton.Name = "_keypadClearButton";
        _keypadClearButton.Size = new Size(223, 24);
        _keypadClearButton.TabIndex = 12;
        _keypadClearButton.Text = "Clear";
        _keypadClearButton.Click += KeypadClearButton_Click;
        // 
        // pnlQuickCash
        // 
        pnlQuickCash.AutoSize = true;
        pnlQuickCash.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pnlQuickCash.ColumnCount = 2;
        pnlQuickCash.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        pnlQuickCash.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        pnlQuickCash.Controls.Add(_quickCash100Button, 0, 0);
        pnlQuickCash.Controls.Add(_quickCash200Button, 1, 0);
        pnlQuickCash.Controls.Add(_quickCash500Button, 0, 1);
        pnlQuickCash.Controls.Add(_quickCash1000Button, 1, 1);
        pnlQuickCash.Controls.Add(_quickCash2000Button, 0, 2);
        pnlQuickCash.Controls.Add(_quickCash5000Button, 1, 2);
        pnlQuickCash.Dock = DockStyle.Fill;
        pnlQuickCash.Location = new Point(233, 0);
        pnlQuickCash.Margin = new Padding(4, 0, 0, 0);
        pnlQuickCash.Name = "pnlQuickCash";
        pnlQuickCash.RowCount = 3;
        pnlQuickCash.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33F));
        pnlQuickCash.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33F));
        pnlQuickCash.RowStyles.Add(new RowStyle(SizeType.Percent, 33.34F));
        pnlQuickCash.Size = new Size(149, 114);
        pnlQuickCash.TabIndex = 3;
        // 
        // _quickCash100Button
        // 
        _quickCash100Button.Appearance.BackColor = Color.FromArgb(240, 253, 250);
        _quickCash100Button.Appearance.BorderColor = Color.FromArgb(153, 246, 228);
        _quickCash100Button.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _quickCash100Button.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _quickCash100Button.Appearance.Options.UseBackColor = true;
        _quickCash100Button.Appearance.Options.UseBorderColor = true;
        _quickCash100Button.Appearance.Options.UseFont = true;
        _quickCash100Button.Appearance.Options.UseForeColor = true;
        _quickCash100Button.Dock = DockStyle.Fill;
        _quickCash100Button.Location = new Point(1, 1);
        _quickCash100Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _quickCash100Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _quickCash100Button.Margin = new Padding(1);
        _quickCash100Button.Name = "_quickCash100Button";
        _quickCash100Button.Size = new Size(72, 35);
        _quickCash100Button.TabIndex = 0;
        _quickCash100Button.Text = "100";
        _quickCash100Button.Click += QuickCashButton_Click;
        // 
        // _quickCash200Button
        // 
        _quickCash200Button.Appearance.BackColor = Color.FromArgb(240, 253, 250);
        _quickCash200Button.Appearance.BorderColor = Color.FromArgb(153, 246, 228);
        _quickCash200Button.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _quickCash200Button.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _quickCash200Button.Appearance.Options.UseBackColor = true;
        _quickCash200Button.Appearance.Options.UseBorderColor = true;
        _quickCash200Button.Appearance.Options.UseFont = true;
        _quickCash200Button.Appearance.Options.UseForeColor = true;
        _quickCash200Button.Dock = DockStyle.Fill;
        _quickCash200Button.Location = new Point(75, 1);
        _quickCash200Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _quickCash200Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _quickCash200Button.Margin = new Padding(1);
        _quickCash200Button.Name = "_quickCash200Button";
        _quickCash200Button.Size = new Size(73, 35);
        _quickCash200Button.TabIndex = 1;
        _quickCash200Button.Text = "200";
        _quickCash200Button.Click += QuickCashButton_Click;
        // 
        // _quickCash500Button
        // 
        _quickCash500Button.Appearance.BackColor = Color.FromArgb(240, 253, 250);
        _quickCash500Button.Appearance.BorderColor = Color.FromArgb(153, 246, 228);
        _quickCash500Button.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _quickCash500Button.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _quickCash500Button.Appearance.Options.UseBackColor = true;
        _quickCash500Button.Appearance.Options.UseBorderColor = true;
        _quickCash500Button.Appearance.Options.UseFont = true;
        _quickCash500Button.Appearance.Options.UseForeColor = true;
        _quickCash500Button.Dock = DockStyle.Fill;
        _quickCash500Button.Location = new Point(1, 38);
        _quickCash500Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _quickCash500Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _quickCash500Button.Margin = new Padding(1);
        _quickCash500Button.Name = "_quickCash500Button";
        _quickCash500Button.Size = new Size(72, 35);
        _quickCash500Button.TabIndex = 2;
        _quickCash500Button.Text = "500";
        _quickCash500Button.Click += QuickCashButton_Click;
        // 
        // _quickCash1000Button
        // 
        _quickCash1000Button.Appearance.BackColor = Color.FromArgb(240, 253, 250);
        _quickCash1000Button.Appearance.BorderColor = Color.FromArgb(153, 246, 228);
        _quickCash1000Button.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _quickCash1000Button.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _quickCash1000Button.Appearance.Options.UseBackColor = true;
        _quickCash1000Button.Appearance.Options.UseBorderColor = true;
        _quickCash1000Button.Appearance.Options.UseFont = true;
        _quickCash1000Button.Appearance.Options.UseForeColor = true;
        _quickCash1000Button.Dock = DockStyle.Fill;
        _quickCash1000Button.Location = new Point(75, 38);
        _quickCash1000Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _quickCash1000Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _quickCash1000Button.Margin = new Padding(1);
        _quickCash1000Button.Name = "_quickCash1000Button";
        _quickCash1000Button.Size = new Size(73, 35);
        _quickCash1000Button.TabIndex = 3;
        _quickCash1000Button.Text = "1000";
        _quickCash1000Button.Click += QuickCashButton_Click;
        // 
        // _quickCash2000Button
        // 
        _quickCash2000Button.Appearance.BackColor = Color.FromArgb(240, 253, 250);
        _quickCash2000Button.Appearance.BorderColor = Color.FromArgb(153, 246, 228);
        _quickCash2000Button.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _quickCash2000Button.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _quickCash2000Button.Appearance.Options.UseBackColor = true;
        _quickCash2000Button.Appearance.Options.UseBorderColor = true;
        _quickCash2000Button.Appearance.Options.UseFont = true;
        _quickCash2000Button.Appearance.Options.UseForeColor = true;
        _quickCash2000Button.Dock = DockStyle.Fill;
        _quickCash2000Button.Location = new Point(1, 75);
        _quickCash2000Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _quickCash2000Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _quickCash2000Button.Margin = new Padding(1);
        _quickCash2000Button.Name = "_quickCash2000Button";
        _quickCash2000Button.Size = new Size(72, 38);
        _quickCash2000Button.TabIndex = 4;
        _quickCash2000Button.Text = "2000";
        _quickCash2000Button.Click += QuickCashButton_Click;
        // 
        // _quickCash5000Button
        // 
        _quickCash5000Button.Appearance.BackColor = Color.FromArgb(240, 253, 250);
        _quickCash5000Button.Appearance.BorderColor = Color.FromArgb(153, 246, 228);
        _quickCash5000Button.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _quickCash5000Button.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _quickCash5000Button.Appearance.Options.UseBackColor = true;
        _quickCash5000Button.Appearance.Options.UseBorderColor = true;
        _quickCash5000Button.Appearance.Options.UseFont = true;
        _quickCash5000Button.Appearance.Options.UseForeColor = true;
        _quickCash5000Button.Dock = DockStyle.Fill;
        _quickCash5000Button.Location = new Point(75, 75);
        _quickCash5000Button.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _quickCash5000Button.LookAndFeel.UseDefaultLookAndFeel = false;
        _quickCash5000Button.Margin = new Padding(1);
        _quickCash5000Button.Name = "_quickCash5000Button";
        _quickCash5000Button.Size = new Size(73, 38);
        _quickCash5000Button.TabIndex = 5;
        _quickCash5000Button.Text = "5000";
        _quickCash5000Button.Click += QuickCashButton_Click;
        // 
        // pnlRightBottomActions
        // 
        pnlRightBottomActions.BackColor = Color.White;
        pnlRightBottomActions.ColumnCount = 1;
        pnlRightBottomActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        pnlRightBottomActions.Controls.Add(pnlHoldRecallRow, 0, 0);
        pnlRightBottomActions.Controls.Add(pnlCheckoutRow, 0, 1);
        pnlRightBottomActions.Dock = DockStyle.Fill;
        pnlRightBottomActions.Location = new Point(0, 647);
        pnlRightBottomActions.Margin = new Padding(0, 0, 0, 2);
        pnlRightBottomActions.Name = "pnlRightBottomActions";
        pnlRightBottomActions.RowCount = 2;
        pnlRightBottomActions.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        pnlRightBottomActions.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        pnlRightBottomActions.Size = new Size(382, 64);
        pnlRightBottomActions.TabIndex = 7;
        // 
        // pnlHoldRecallRow
        // 
        pnlHoldRecallRow.BackColor = Color.White;
        pnlHoldRecallRow.ColumnCount = 3;
        pnlHoldRecallRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        pnlHoldRecallRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        pnlHoldRecallRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
        pnlHoldRecallRow.Controls.Add(_holdButton, 0, 0);
        pnlHoldRecallRow.Controls.Add(_recallButton, 1, 0);
        pnlHoldRecallRow.Controls.Add(_clearButton, 2, 0);
        pnlHoldRecallRow.Dock = DockStyle.Fill;
        pnlHoldRecallRow.Location = new Point(0, 0);
        pnlHoldRecallRow.Margin = new Padding(0, 0, 0, 2);
        pnlHoldRecallRow.Name = "pnlHoldRecallRow";
        pnlHoldRecallRow.RowCount = 1;
        pnlHoldRecallRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        pnlHoldRecallRow.Size = new Size(382, 30);
        pnlHoldRecallRow.TabIndex = 0;
        // 
        // _holdButton
        // 
        _holdButton.AllowFocus = false;
        _holdButton.Appearance.BackColor = Color.FromArgb(217, 119, 6);
        _holdButton.Appearance.BorderColor = Color.FromArgb(217, 119, 6);
        _holdButton.Appearance.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        _holdButton.Appearance.ForeColor = Color.White;
        _holdButton.Appearance.Options.UseBackColor = true;
        _holdButton.Appearance.Options.UseBorderColor = true;
        _holdButton.Appearance.Options.UseFont = true;
        _holdButton.Appearance.Options.UseForeColor = true;
        _holdButton.Appearance.Options.UseTextOptions = true;
        _holdButton.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _holdButton.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.None;
        _holdButton.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _holdButton.AutoSize = true;
        _holdButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _holdButton.Cursor = Cursors.Hand;
        _holdButton.Dock = DockStyle.Fill;
        _holdButton.Location = new Point(0, 0);
        _holdButton.Margin = new Padding(0, 0, 1, 0);
        _holdButton.Name = "_holdButton";
        _holdButton.Size = new Size(126, 30);
        _holdButton.TabIndex = 1;
        _holdButton.Text = "Hold";
        _holdButton.Click += HoldButton_Click;
        // 
        // _recallButton
        // 
        _recallButton.AllowFocus = false;
        _recallButton.Appearance.BackColor = Color.FromArgb(79, 70, 229);
        _recallButton.Appearance.BorderColor = Color.FromArgb(79, 70, 229);
        _recallButton.Appearance.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        _recallButton.Appearance.ForeColor = Color.White;
        _recallButton.Appearance.Options.UseBackColor = true;
        _recallButton.Appearance.Options.UseBorderColor = true;
        _recallButton.Appearance.Options.UseFont = true;
        _recallButton.Appearance.Options.UseForeColor = true;
        _recallButton.Appearance.Options.UseTextOptions = true;
        _recallButton.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _recallButton.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.None;
        _recallButton.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _recallButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _recallButton.Cursor = Cursors.Hand;
        _recallButton.Dock = DockStyle.Fill;
        _recallButton.Location = new Point(128, 0);
        _recallButton.Margin = new Padding(1, 0, 1, 0);
        _recallButton.Name = "_recallButton";
        _recallButton.Size = new Size(125, 30);
        _recallButton.TabIndex = 0;
        _recallButton.Text = "Recall";
        // 
        // _clearButton
        // 
        _clearButton.AllowFocus = false;
        _clearButton.Appearance.BackColor = Color.White;
        _clearButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _clearButton.Appearance.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        _clearButton.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _clearButton.Appearance.Options.UseBackColor = true;
        _clearButton.Appearance.Options.UseBorderColor = true;
        _clearButton.Appearance.Options.UseFont = true;
        _clearButton.Appearance.Options.UseForeColor = true;
        _clearButton.Appearance.Options.UseTextOptions = true;
        _clearButton.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _clearButton.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.None;
        _clearButton.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _clearButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _clearButton.Cursor = Cursors.Hand;
        _clearButton.Dock = DockStyle.Fill;
        _clearButton.Location = new Point(255, 0);
        _clearButton.Margin = new Padding(1, 0, 0, 0);
        _clearButton.Name = "_clearButton";
        _clearButton.Size = new Size(127, 30);
        _clearButton.TabIndex = 0;
        _clearButton.Text = "Clear";
        // 
        // pnlCheckoutRow
        // 
        pnlCheckoutRow.BackColor = Color.White;
        pnlCheckoutRow.ColumnCount = 4;
        pnlCheckoutRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
        pnlCheckoutRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26F));
        pnlCheckoutRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16F));
        pnlCheckoutRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22F));
        pnlCheckoutRow.Controls.Add(_recordButton, 0, 0);
        pnlCheckoutRow.Controls.Add(_splitPaymentButton, 1, 0);
        pnlCheckoutRow.Controls.Add(_checkoutPrintButton, 2, 0);
        pnlCheckoutRow.Controls.Add(_placeOrderButton, 3, 0);
        pnlCheckoutRow.Dock = DockStyle.Fill;
        pnlCheckoutRow.Location = new Point(0, 32);
        pnlCheckoutRow.Margin = new Padding(0);
        pnlCheckoutRow.Name = "pnlCheckoutRow";
        pnlCheckoutRow.RowCount = 1;
        pnlCheckoutRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        pnlCheckoutRow.Size = new Size(382, 32);
        pnlCheckoutRow.TabIndex = 1;
        // 
        // _recordButton
        // 
        _recordButton.AllowFocus = false;
        _recordButton.Appearance.BackColor = Color.FromArgb(22, 163, 74);
        _recordButton.Appearance.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        _recordButton.Appearance.ForeColor = Color.White;
        _recordButton.Appearance.Options.UseBackColor = true;
        _recordButton.Appearance.Options.UseFont = true;
        _recordButton.Appearance.Options.UseForeColor = true;
        _recordButton.Appearance.Options.UseTextOptions = true;
        _recordButton.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _recordButton.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.None;
        _recordButton.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _recordButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _recordButton.Cursor = Cursors.Hand;
        _recordButton.Dock = DockStyle.Fill;
        _recordButton.Location = new Point(0, 0);
        _recordButton.Margin = new Padding(0, 0, 1, 0);
        _recordButton.Name = "_recordButton";
        _recordButton.Size = new Size(136, 32);
        _recordButton.TabIndex = 4;
        _recordButton.Text = "Record Payment";
        _recordButton.Click += RecordButton_Click;
        // 
        // _splitPaymentButton
        // 
        _splitPaymentButton.AllowFocus = false;
        _splitPaymentButton.Appearance.BackColor = Color.White;
        _splitPaymentButton.Appearance.BorderColor = Color.FromArgb(13, 148, 136);
        _splitPaymentButton.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _splitPaymentButton.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _splitPaymentButton.Appearance.Options.UseBackColor = true;
        _splitPaymentButton.Appearance.Options.UseBorderColor = true;
        _splitPaymentButton.Appearance.Options.UseFont = true;
        _splitPaymentButton.Appearance.Options.UseForeColor = true;
        _splitPaymentButton.Appearance.Options.UseTextOptions = true;
        _splitPaymentButton.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _splitPaymentButton.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.None;
        _splitPaymentButton.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _splitPaymentButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _splitPaymentButton.Cursor = Cursors.Hand;
        _splitPaymentButton.Dock = DockStyle.Fill;
        _splitPaymentButton.Location = new Point(138, 0);
        _splitPaymentButton.Margin = new Padding(1, 0, 1, 0);
        _splitPaymentButton.Name = "_splitPaymentButton";
        _splitPaymentButton.Size = new Size(97, 32);
        _splitPaymentButton.TabIndex = 5;
        _splitPaymentButton.Text = "Split Payment";
        _splitPaymentButton.Click += SplitPaymentButton_Click;
        // 
        // _checkoutPrintButton
        // 
        _checkoutPrintButton.AllowFocus = false;
        _checkoutPrintButton.Appearance.BackColor = Color.White;
        _checkoutPrintButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _checkoutPrintButton.Appearance.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        _checkoutPrintButton.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _checkoutPrintButton.Appearance.Options.UseBackColor = true;
        _checkoutPrintButton.Appearance.Options.UseBorderColor = true;
        _checkoutPrintButton.Appearance.Options.UseFont = true;
        _checkoutPrintButton.Appearance.Options.UseForeColor = true;
        _checkoutPrintButton.Appearance.Options.UseTextOptions = true;
        _checkoutPrintButton.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _checkoutPrintButton.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.None;
        _checkoutPrintButton.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _checkoutPrintButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _checkoutPrintButton.Cursor = Cursors.Hand;
        _checkoutPrintButton.Dock = DockStyle.Fill;
        _checkoutPrintButton.Location = new Point(237, 0);
        _checkoutPrintButton.Margin = new Padding(1, 0, 1, 0);
        _checkoutPrintButton.Name = "_checkoutPrintButton";
        _checkoutPrintButton.Size = new Size(59, 32);
        _checkoutPrintButton.TabIndex = 6;
        _checkoutPrintButton.Text = "Print Bill";
        // 
        // _placeOrderButton
        // 
        _placeOrderButton.AllowFocus = false;
        _placeOrderButton.Appearance.BackColor = Color.FromArgb(13, 148, 136);
        _placeOrderButton.Appearance.BorderColor = Color.FromArgb(13, 148, 136);
        _placeOrderButton.Appearance.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        _placeOrderButton.Appearance.ForeColor = Color.White;
        _placeOrderButton.Appearance.Options.UseBackColor = true;
        _placeOrderButton.Appearance.Options.UseBorderColor = true;
        _placeOrderButton.Appearance.Options.UseFont = true;
        _placeOrderButton.Appearance.Options.UseForeColor = true;
        _placeOrderButton.Appearance.Options.UseTextOptions = true;
        _placeOrderButton.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _placeOrderButton.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.None;
        _placeOrderButton.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _placeOrderButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _placeOrderButton.Cursor = Cursors.Hand;
        _placeOrderButton.Dock = DockStyle.Fill;
        _placeOrderButton.Location = new Point(298, 0);
        _placeOrderButton.Margin = new Padding(1, 0, 0, 0);
        _placeOrderButton.Name = "_placeOrderButton";
        _placeOrderButton.Size = new Size(84, 32);
        _placeOrderButton.TabIndex = 7;
        _placeOrderButton.Text = "Place Order";
        // 
        // _headerTable
        // 
        _headerTable.BackColor = Color.White;
        _headerTable.ColumnCount = 8;
        _headerTable.ColumnStyles.Add(new ColumnStyle());
        _headerTable.ColumnStyles.Add(new ColumnStyle());
        _headerTable.ColumnStyles.Add(new ColumnStyle());
        _headerTable.ColumnStyles.Add(new ColumnStyle());
        _headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 221F));
        _headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 106F));
        _headerTable.ColumnStyles.Add(new ColumnStyle());
        _headerTable.Controls.Add(lblBrand, 0, 0);
        _headerTable.Controls.Add(_newDiningButton, 1, 0);
        _headerTable.Controls.Add(_newTakeAwayButton, 2, 0);
        _headerTable.Controls.Add(_newDeliveryButton, 3, 0);
        _headerTable.Controls.Add(_productSearchEdit, 4, 0);
        _headerTable.Controls.Add(_orderStatusLabel, 5, 0);
        _headerTable.Controls.Add(_cancelOrderButton, 6, 0);
        _headerTable.Controls.Add(_headerActions, 7, 0);
        _headerTable.Dock = DockStyle.Fill;
        _headerTable.GrowStyle = TableLayoutPanelGrowStyle.AddColumns;
        _headerTable.Location = new Point(0, 0);
        _headerTable.Margin = new Padding(0);
        _headerTable.Name = "_headerTable";
        _headerTable.RowCount = 2;
        _headerTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        _headerTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 0F));
        _headerTable.Size = new Size(1366, 44);
        _headerTable.TabIndex = 0;
        // 
        // lblBrand
        // 
        lblBrand.Appearance.Font = new Font("Segoe UI", 12.5F, FontStyle.Bold);
        lblBrand.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        lblBrand.Appearance.Options.UseFont = true;
        lblBrand.Appearance.Options.UseForeColor = true;
        lblBrand.Appearance.Options.UseTextOptions = true;
        lblBrand.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblBrand.AutoSizeMode = LabelAutoSizeMode.Horizontal;
        lblBrand.Dock = DockStyle.Fill;
        lblBrand.Location = new Point(3, 3);
        lblBrand.Name = "lblBrand";
        lblBrand.Padding = new Padding(16, 0, 8, 0);
        lblBrand.Size = new Size(123, 38);
        lblBrand.TabIndex = 0;
        lblBrand.Text = "Clovent POS";
        // 
        // _newDiningButton
        // 
        _newDiningButton.AllowFocus = false;
        _newDiningButton.Appearance.BackColor = Color.FromArgb(13, 148, 136);
        _newDiningButton.Appearance.BorderColor = Color.FromArgb(15, 118, 110);
        _newDiningButton.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _newDiningButton.Appearance.ForeColor = Color.FromArgb(255, 255, 255);
        _newDiningButton.Appearance.Options.UseBackColor = true;
        _newDiningButton.Appearance.Options.UseBorderColor = true;
        _newDiningButton.Appearance.Options.UseFont = true;
        _newDiningButton.Appearance.Options.UseForeColor = true;
        _newDiningButton.AppearanceHovered.ForeColor = Color.White;
        _newDiningButton.AppearanceHovered.Options.UseBackColor = true;
        _newDiningButton.AppearanceHovered.Options.UseForeColor = true;
        _newDiningButton.AppearancePressed.ForeColor = Color.White;
        _newDiningButton.AppearancePressed.Options.UseBackColor = true;
        _newDiningButton.AppearancePressed.Options.UseForeColor = true;
        _newDiningButton.AutoSize = true;
        _newDiningButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        _newDiningButton.Cursor = Cursors.Hand;
        _newDiningButton.Dock = DockStyle.Fill;
        _newDiningButton.Location = new Point(133, 4);
        _newDiningButton.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _newDiningButton.LookAndFeel.UseDefaultLookAndFeel = false;
        _newDiningButton.Margin = new Padding(4);
        _newDiningButton.Name = "_newDiningButton";
        _newDiningButton.Padding = new Padding(12, 0, 12, 0);
        _newDiningButton.Size = new Size(78, 36);
        _newDiningButton.TabIndex = 1;
        _newDiningButton.Text = "+ Dining";
        // 
        // _newTakeAwayButton
        // 
        _newTakeAwayButton.AllowFocus = false;
        _newTakeAwayButton.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _newTakeAwayButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _newTakeAwayButton.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _newTakeAwayButton.Appearance.ForeColor = Color.FromArgb(30, 41, 59);
        _newTakeAwayButton.Appearance.Options.UseBackColor = true;
        _newTakeAwayButton.Appearance.Options.UseBorderColor = true;
        _newTakeAwayButton.Appearance.Options.UseFont = true;
        _newTakeAwayButton.Appearance.Options.UseForeColor = true;
        _newTakeAwayButton.AppearanceHovered.ForeColor = Color.White;
        _newTakeAwayButton.AppearanceHovered.Options.UseBackColor = true;
        _newTakeAwayButton.AppearanceHovered.Options.UseForeColor = true;
        _newTakeAwayButton.AppearancePressed.ForeColor = Color.White;
        _newTakeAwayButton.AppearancePressed.Options.UseBackColor = true;
        _newTakeAwayButton.AppearancePressed.Options.UseForeColor = true;
        _newTakeAwayButton.AutoSize = true;
        _newTakeAwayButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        _newTakeAwayButton.Cursor = Cursors.Hand;
        _newTakeAwayButton.Dock = DockStyle.Fill;
        _newTakeAwayButton.Location = new Point(219, 4);
        _newTakeAwayButton.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _newTakeAwayButton.LookAndFeel.UseDefaultLookAndFeel = false;
        _newTakeAwayButton.Margin = new Padding(4);
        _newTakeAwayButton.Name = "_newTakeAwayButton";
        _newTakeAwayButton.Padding = new Padding(12, 0, 12, 0);
        _newTakeAwayButton.Size = new Size(102, 36);
        _newTakeAwayButton.TabIndex = 3;
        _newTakeAwayButton.Text = "+ Take Away";
        _newTakeAwayButton.Click += NewTakeAwayButton_Click;
        // 
        // _newDeliveryButton
        // 
        _newDeliveryButton.AllowFocus = false;
        _newDeliveryButton.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _newDeliveryButton.Appearance.BorderColor = Color.FromArgb(203, 213, 225);
        _newDeliveryButton.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _newDeliveryButton.Appearance.ForeColor = Color.FromArgb(30, 41, 59);
        _newDeliveryButton.Appearance.Options.UseBackColor = true;
        _newDeliveryButton.Appearance.Options.UseBorderColor = true;
        _newDeliveryButton.Appearance.Options.UseFont = true;
        _newDeliveryButton.Appearance.Options.UseForeColor = true;
        _newDeliveryButton.AppearanceHovered.ForeColor = Color.White;
        _newDeliveryButton.AppearanceHovered.Options.UseBackColor = true;
        _newDeliveryButton.AppearanceHovered.Options.UseForeColor = true;
        _newDeliveryButton.AppearancePressed.ForeColor = Color.White;
        _newDeliveryButton.AppearancePressed.Options.UseBackColor = true;
        _newDeliveryButton.AppearancePressed.Options.UseForeColor = true;
        _newDeliveryButton.AutoSize = true;
        _newDeliveryButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        _newDeliveryButton.Cursor = Cursors.Hand;
        _newDeliveryButton.Dock = DockStyle.Fill;
        _newDeliveryButton.Location = new Point(329, 4);
        _newDeliveryButton.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _newDeliveryButton.LookAndFeel.UseDefaultLookAndFeel = false;
        _newDeliveryButton.Margin = new Padding(4);
        _newDeliveryButton.Name = "_newDeliveryButton";
        _newDeliveryButton.Padding = new Padding(12, 0, 12, 0);
        _newDeliveryButton.Size = new Size(89, 36);
        _newDeliveryButton.TabIndex = 4;
        _newDeliveryButton.Text = "+ Delivery";
        // 
        // _productSearchEdit
        // 
        _productSearchEdit.Dock = DockStyle.Fill;
        _productSearchEdit.Location = new Point(430, 4);
        _productSearchEdit.Margin = new Padding(8, 4, 8, 4);
        _productSearchEdit.Name = "_productSearchEdit";
        _productSearchEdit.Properties.Appearance.Font = new Font("Segoe UI", 10F);
        _productSearchEdit.Properties.Appearance.Options.UseFont = true;
        _productSearchEdit.Properties.NullValuePrompt = "Search menu, orders and more...";
        _productSearchEdit.Size = new Size(242, 24);
        _productSearchEdit.TabIndex = 3;
        _productSearchEdit.EditValueChanged += ProductSearchEdit_EditValueChanged;
        // 
        // _orderStatusLabel
        // 
        _orderStatusLabel.Appearance.BorderColor = Color.FromArgb(153, 246, 228);
        _orderStatusLabel.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _orderStatusLabel.Appearance.ForeColor = Color.FromArgb(13, 148, 136);
        _orderStatusLabel.Appearance.Options.UseBorderColor = true;
        _orderStatusLabel.Appearance.Options.UseFont = true;
        _orderStatusLabel.Appearance.Options.UseForeColor = true;
        _orderStatusLabel.Appearance.Options.UseTextOptions = true;
        _orderStatusLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _orderStatusLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _orderStatusLabel.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _orderStatusLabel.AutoSizeMode = LabelAutoSizeMode.None;
        _orderStatusLabel.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        _orderStatusLabel.Dock = DockStyle.Fill;
        _orderStatusLabel.Location = new Point(688, 2);
        _orderStatusLabel.Margin = new Padding(8, 2, 4, 2);
        _orderStatusLabel.Name = "_orderStatusLabel";
        _orderStatusLabel.Padding = new Padding(10, 0, 10, 0);
        _orderStatusLabel.Size = new Size(209, 40);
        _orderStatusLabel.TabIndex = 2;
        _orderStatusLabel.Text = "No order selected.";
        // 
        // _cancelOrderButton
        // 
        _cancelOrderButton.AllowFocus = false;
        _cancelOrderButton.Appearance.BackColor = Color.FromArgb(254, 242, 242);
        _cancelOrderButton.Appearance.BorderColor = Color.FromArgb(252, 165, 165);
        _cancelOrderButton.Appearance.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        _cancelOrderButton.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
        _cancelOrderButton.Appearance.Options.UseBackColor = true;
        _cancelOrderButton.Appearance.Options.UseBorderColor = true;
        _cancelOrderButton.Appearance.Options.UseFont = true;
        _cancelOrderButton.Appearance.Options.UseForeColor = true;
        _cancelOrderButton.Appearance.Options.UseTextOptions = true;
        _cancelOrderButton.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _cancelOrderButton.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _cancelOrderButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.HotFlat;
        _cancelOrderButton.Cursor = Cursors.Hand;
        _cancelOrderButton.Dock = DockStyle.Fill;
        _cancelOrderButton.Location = new Point(905, 2);
        _cancelOrderButton.Margin = new Padding(4, 2, 8, 2);
        _cancelOrderButton.Name = "_cancelOrderButton";
        _cancelOrderButton.Size = new Size(94, 40);
        _cancelOrderButton.TabIndex = 0;
        _cancelOrderButton.Text = "Cancel Order";
        // 
        // _headerActions
        // 
        _headerActions.AutoSize = true;
        _headerActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _headerActions.ColumnCount = 5;
        _headerActions.ColumnStyles.Add(new ColumnStyle());
        _headerActions.ColumnStyles.Add(new ColumnStyle());
        _headerActions.ColumnStyles.Add(new ColumnStyle());
        _headerActions.ColumnStyles.Add(new ColumnStyle());
        _headerActions.ColumnStyles.Add(new ColumnStyle());
        _headerActions.Controls.Add(_cashierLabel, 0, 0);
        _headerActions.Controls.Add(_paymentHistoryButton, 1, 0);
        _headerActions.Controls.Add(_moreActionsButton, 2, 0);
        _headerActions.Controls.Add(_operationsButton, 3, 0);
        _headerActions.Controls.Add(_logoutButton, 4, 0);
        _headerActions.Dock = DockStyle.Fill;
        _headerActions.Location = new Point(1007, 0);
        _headerActions.Margin = new Padding(0);
        _headerActions.Name = "_headerActions";
        _headerActions.RowCount = 1;
        _headerActions.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _headerActions.Size = new Size(359, 44);
        _headerActions.TabIndex = 5;
        // 
        // _cashierLabel
        // 
        _cashierLabel.Appearance.Font = new Font("Segoe UI", 8.5F);
        _cashierLabel.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _cashierLabel.Appearance.Options.UseFont = true;
        _cashierLabel.Appearance.Options.UseForeColor = true;
        _cashierLabel.Appearance.Options.UseTextOptions = true;
        _cashierLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        _cashierLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _cashierLabel.AutoSizeMode = LabelAutoSizeMode.Horizontal;
        _cashierLabel.Dock = DockStyle.Fill;
        _cashierLabel.Location = new Point(8, 0);
        _cashierLabel.Margin = new Padding(8, 0, 6, 0);
        _cashierLabel.Name = "_cashierLabel";
        _cashierLabel.Size = new Size(1, 44);
        _cashierLabel.TabIndex = 1;
        // 
        // _paymentHistoryButton
        // 
        _paymentHistoryButton.AllowFocus = false;
        _paymentHistoryButton.Appearance.BackColor = Color.White;
        _paymentHistoryButton.Appearance.BorderColor = Color.FromArgb(226, 232, 240);
        _paymentHistoryButton.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _paymentHistoryButton.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _paymentHistoryButton.Appearance.Options.UseBackColor = true;
        _paymentHistoryButton.Appearance.Options.UseBorderColor = true;
        _paymentHistoryButton.Appearance.Options.UseFont = true;
        _paymentHistoryButton.Appearance.Options.UseForeColor = true;
        _paymentHistoryButton.AppearanceHovered.ForeColor = Color.FromArgb(71, 85, 105);
        _paymentHistoryButton.AppearanceHovered.Options.UseBackColor = true;
        _paymentHistoryButton.AppearanceHovered.Options.UseForeColor = true;
        _paymentHistoryButton.AppearancePressed.ForeColor = Color.FromArgb(71, 85, 105);
        _paymentHistoryButton.AppearancePressed.Options.UseBackColor = true;
        _paymentHistoryButton.AppearancePressed.Options.UseForeColor = true;
        _paymentHistoryButton.AutoSize = true;
        _paymentHistoryButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _paymentHistoryButton.Cursor = Cursors.Hand;
        _paymentHistoryButton.Dock = DockStyle.Fill;
        _paymentHistoryButton.Location = new Point(18, 4);
        _paymentHistoryButton.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _paymentHistoryButton.LookAndFeel.UseDefaultLookAndFeel = false;
        _paymentHistoryButton.Margin = new Padding(4);
        _paymentHistoryButton.Name = "_paymentHistoryButton";
        _paymentHistoryButton.Padding = new Padding(12, 0, 12, 0);
        _paymentHistoryButton.Size = new Size(65, 36);
        _paymentHistoryButton.TabIndex = 2;
        _paymentHistoryButton.Text = "History";
        _paymentHistoryButton.Click += PaymentHistoryButton_Click;
        // 
        // _moreActionsButton
        // 
        _moreActionsButton.AllowFocus = false;
        _moreActionsButton.Appearance.BackColor = Color.White;
        _moreActionsButton.Appearance.BorderColor = Color.FromArgb(226, 232, 240);
        _moreActionsButton.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _moreActionsButton.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _moreActionsButton.Appearance.Options.UseBackColor = true;
        _moreActionsButton.Appearance.Options.UseBorderColor = true;
        _moreActionsButton.Appearance.Options.UseFont = true;
        _moreActionsButton.Appearance.Options.UseForeColor = true;
        _moreActionsButton.AppearanceHovered.ForeColor = Color.FromArgb(71, 85, 105);
        _moreActionsButton.AppearanceHovered.Options.UseBackColor = true;
        _moreActionsButton.AppearanceHovered.Options.UseForeColor = true;
        _moreActionsButton.AppearancePressed.ForeColor = Color.FromArgb(71, 85, 105);
        _moreActionsButton.AppearancePressed.Options.UseBackColor = true;
        _moreActionsButton.AppearancePressed.Options.UseForeColor = true;
        _moreActionsButton.AutoSize = true;
        _moreActionsButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _moreActionsButton.Cursor = Cursors.Hand;
        _moreActionsButton.Dock = DockStyle.Fill;
        _moreActionsButton.Location = new Point(91, 4);
        _moreActionsButton.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _moreActionsButton.LookAndFeel.UseDefaultLookAndFeel = false;
        _moreActionsButton.Margin = new Padding(4);
        _moreActionsButton.Name = "_moreActionsButton";
        _moreActionsButton.Padding = new Padding(12, 0, 12, 0);
        _moreActionsButton.Size = new Size(68, 36);
        _moreActionsButton.TabIndex = 3;
        _moreActionsButton.Text = "More ▼";
        _moreActionsButton.Click += MoreActionsButton_Click;
        // 
        // _operationsButton
        // 
        _operationsButton.AllowFocus = false;
        _operationsButton.Appearance.BackColor = Color.FromArgb(13, 148, 136);
        _operationsButton.Appearance.BorderColor = Color.FromArgb(13, 148, 136);
        _operationsButton.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _operationsButton.Appearance.ForeColor = Color.White;
        _operationsButton.Appearance.Options.UseBackColor = true;
        _operationsButton.Appearance.Options.UseBorderColor = true;
        _operationsButton.Appearance.Options.UseFont = true;
        _operationsButton.Appearance.Options.UseForeColor = true;
        _operationsButton.AppearanceHovered.BackColor = Color.FromArgb(15, 118, 110);
        _operationsButton.AppearanceHovered.BorderColor = Color.FromArgb(15, 118, 110);
        _operationsButton.AppearanceHovered.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _operationsButton.AppearanceHovered.ForeColor = Color.White;
        _operationsButton.AppearanceHovered.Options.UseBackColor = true;
        _operationsButton.AppearanceHovered.Options.UseBorderColor = true;
        _operationsButton.AppearanceHovered.Options.UseFont = true;
        _operationsButton.AppearanceHovered.Options.UseForeColor = true;
        _operationsButton.AppearancePressed.BackColor = Color.FromArgb(17, 94, 89);
        _operationsButton.AppearancePressed.BorderColor = Color.FromArgb(17, 94, 89);
        _operationsButton.AppearancePressed.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _operationsButton.AppearancePressed.ForeColor = Color.White;
        _operationsButton.AppearancePressed.Options.UseBackColor = true;
        _operationsButton.AppearancePressed.Options.UseBorderColor = true;
        _operationsButton.AppearancePressed.Options.UseFont = true;
        _operationsButton.AppearancePressed.Options.UseForeColor = true;
        _operationsButton.AutoSize = true;
        _operationsButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _operationsButton.Cursor = Cursors.Hand;
        _operationsButton.Dock = DockStyle.Fill;
        _operationsButton.ImageOptions.AllowGlyphSkinning = DevExpress.Utils.DefaultBoolean.True;
        _operationsButton.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _operationsButton.ImageOptions.ImageToTextIndent = 5;
        _operationsButton.ImageOptions.SvgImageSize = new Size(14, 14);
        _operationsButton.Location = new Point(169, 4);
        _operationsButton.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _operationsButton.LookAndFeel.UseDefaultLookAndFeel = false;
        _operationsButton.Margin = new Padding(6, 4, 6, 4);
        _operationsButton.MinimumSize = new Size(0, 44);
        _operationsButton.Name = "_operationsButton";
        _operationsButton.Padding = new Padding(12, 0, 12, 0);
        _operationsButton.Size = new Size(108, 44);
        _operationsButton.TabIndex = 4;
        _operationsButton.Text = "Operations ▼";
        _operationsButton.ToolTip = "Additional POS operations";
        _operationsButton.Click += OperationsButton_Click;
        // 
        // _logoutButton
        // 
        _logoutButton.AllowFocus = false;
        _logoutButton.Appearance.BackColor = Color.White;
        _logoutButton.Appearance.BorderColor = Color.FromArgb(226, 232, 240);
        _logoutButton.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _logoutButton.Appearance.ForeColor = Color.FromArgb(220, 38, 38);
        _logoutButton.Appearance.Options.UseBackColor = true;
        _logoutButton.Appearance.Options.UseBorderColor = true;
        _logoutButton.Appearance.Options.UseFont = true;
        _logoutButton.Appearance.Options.UseForeColor = true;
        _logoutButton.AppearanceHovered.ForeColor = Color.FromArgb(220, 38, 38);
        _logoutButton.AppearanceHovered.Options.UseBackColor = true;
        _logoutButton.AppearanceHovered.Options.UseForeColor = true;
        _logoutButton.AppearancePressed.ForeColor = Color.FromArgb(220, 38, 38);
        _logoutButton.AppearancePressed.Options.UseBackColor = true;
        _logoutButton.AppearancePressed.Options.UseForeColor = true;
        _logoutButton.AutoSize = true;
        _logoutButton.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _logoutButton.Cursor = Cursors.Hand;
        _logoutButton.Dock = DockStyle.Fill;
        _logoutButton.Location = new Point(287, 4);
        _logoutButton.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _logoutButton.LookAndFeel.UseDefaultLookAndFeel = false;
        _logoutButton.Margin = new Padding(4, 4, 8, 4);
        _logoutButton.Name = "_logoutButton";
        _logoutButton.Padding = new Padding(12, 0, 12, 0);
        _logoutButton.Size = new Size(64, 36);
        _logoutButton.TabIndex = 4;
        _logoutButton.Text = "Logout";
        _logoutButton.Click += LogoutButton_Click;
        // 
        // headerBorder
        // 
        headerBorder.BackColor = Color.FromArgb(226, 232, 240);
        headerBorder.Dock = DockStyle.Bottom;
        headerBorder.Location = new Point(0, 44);
        headerBorder.Name = "headerBorder";
        headerBorder.Size = new Size(1366, 1);
        headerBorder.TabIndex = 1;
        // 
        // pnlHeader
        // 
        pnlHeader.Appearance.BackColor = Color.White;
        pnlHeader.Appearance.Options.UseBackColor = true;
        pnlHeader.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pnlHeader.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        pnlHeader.Controls.Add(_headerTable);
        pnlHeader.Controls.Add(headerBorder);
        pnlHeader.Dock = DockStyle.Fill;
        pnlHeader.Location = new Point(0, 0);
        pnlHeader.Margin = new Padding(0);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1366, 45);
        pnlHeader.TabIndex = 4;
        // 
        // tlpHeader
        // 
        tlpHeader.AutoSize = true;
        tlpHeader.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        tlpHeader.ColumnCount = 5;
        tlpHeader.ColumnStyles.Add(new ColumnStyle());
        tlpHeader.ColumnStyles.Add(new ColumnStyle());
        tlpHeader.ColumnStyles.Add(new ColumnStyle());
        tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpHeader.ColumnStyles.Add(new ColumnStyle());
        tlpHeader.Controls.Add(_logoLabel, 0, 0);
        tlpHeader.Controls.Add(_orderTypeButtonsFlow, 2, 0);
        tlpHeader.Controls.Add(_actionsButtonsFlow, 4, 0);
        tlpHeader.Dock = DockStyle.Top;
        tlpHeader.Location = new Point(0, 0);
        tlpHeader.Margin = new Padding(0);
        tlpHeader.Name = "tlpHeader";
        tlpHeader.Padding = new Padding(10, 6, 10, 6);
        tlpHeader.RowCount = 1;
        tlpHeader.RowStyles.Add(new RowStyle());
        tlpHeader.Size = new Size(1366, 58);
        tlpHeader.TabIndex = 0;
        // 
        // _logoLabel
        // 
        _logoLabel.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _logoLabel.Appearance.Options.UseFont = true;
        _logoLabel.Appearance.Options.UseForeColor = true;
        _logoLabel.Appearance.Options.UseTextOptions = true;
        _logoLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _logoLabel.Dock = DockStyle.Fill;
        _logoLabel.Location = new Point(10, 6);
        _logoLabel.Margin = new Padding(0, 0, 12, 0);
        _logoLabel.Name = "_logoLabel";
        _logoLabel.Size = new Size(94, 46);
        _logoLabel.TabIndex = 0;
        _logoLabel.Text = "Clovent POS";
        // 
        // _orderTypeButtonsFlow
        // 
        _orderTypeButtonsFlow.Anchor = AnchorStyles.Left;
        _orderTypeButtonsFlow.AutoSize = true;
        _orderTypeButtonsFlow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _orderTypeButtonsFlow.Location = new Point(116, 29);
        _orderTypeButtonsFlow.Margin = new Padding(0, 0, 16, 0);
        _orderTypeButtonsFlow.Name = "_orderTypeButtonsFlow";
        _orderTypeButtonsFlow.Size = new Size(0, 0);
        _orderTypeButtonsFlow.TabIndex = 2;
        _orderTypeButtonsFlow.WrapContents = false;
        // 
        // _actionsButtonsFlow
        // 
        _actionsButtonsFlow.Anchor = AnchorStyles.Right;
        _actionsButtonsFlow.AutoSize = true;
        _actionsButtonsFlow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _actionsButtonsFlow.Controls.Add(_refreshButton);
        _actionsButtonsFlow.Controls.Add(_printBillButton);
        _actionsButtonsFlow.Location = new Point(1212, 6);
        _actionsButtonsFlow.Margin = new Padding(0);
        _actionsButtonsFlow.Name = "_actionsButtonsFlow";
        _actionsButtonsFlow.Size = new Size(144, 46);
        _actionsButtonsFlow.TabIndex = 3;
        _actionsButtonsFlow.WrapContents = false;
        // 
        // _refreshButton
        // 
        _refreshButton.AutoSize = true;
        _refreshButton.Location = new Point(0, 0);
        _refreshButton.Margin = new Padding(0, 0, 6, 0);
        _refreshButton.MinimumSize = new Size(0, 44);
        _refreshButton.Name = "_refreshButton";
        _refreshButton.Padding = new Padding(18, 12, 18, 12);
        _refreshButton.Size = new Size(51, 46);
        _refreshButton.TabIndex = 0;
        _refreshButton.Text = "⟳";
        _refreshButton.Click += RefreshButton_Click;
        // 
        // _printBillButton
        // 
        _printBillButton.AutoSize = true;
        _printBillButton.Location = new Point(57, 0);
        _printBillButton.Margin = new Padding(0, 0, 6, 0);
        _printBillButton.MinimumSize = new Size(0, 44);
        _printBillButton.Name = "_printBillButton";
        _printBillButton.Padding = new Padding(18, 12, 18, 12);
        _printBillButton.Size = new Size(81, 46);
        _printBillButton.TabIndex = 1;
        _printBillButton.Text = "🖶  Print";
        _printBillButton.Click += PrintBillButton_Click;
        // 
        // pnlPayment
        // 
        pnlPayment.Appearance.Options.UseBackColor = true;
        pnlPayment.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        pnlPayment.Dock = DockStyle.Fill;
        pnlPayment.Location = new Point(1024, 0);
        pnlPayment.Margin = new Padding(0);
        pnlPayment.Name = "pnlPayment";
        pnlPayment.Padding = new Padding(8);
        pnlPayment.Size = new Size(342, 710);
        pnlPayment.TabIndex = 3;
        // 
        // tlpPayment
        // 
        tlpPayment.ColumnCount = 1;
        tlpPayment.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpPayment.Dock = DockStyle.Fill;
        tlpPayment.Location = new Point(10, 10);
        tlpPayment.Margin = new Padding(0);
        tlpPayment.Name = "tlpPayment";
        tlpPayment.RowCount = 6;
        tlpPayment.RowStyles.Add(new RowStyle());
        tlpPayment.RowStyles.Add(new RowStyle());
        tlpPayment.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tlpPayment.RowStyles.Add(new RowStyle());
        tlpPayment.RowStyles.Add(new RowStyle());
        tlpPayment.RowStyles.Add(new RowStyle());
        tlpPayment.Size = new Size(322, 690);
        tlpPayment.TabIndex = 0;
        // 
        // _methodButtonsFlow
        // 
        _methodButtonsFlow.AutoSize = true;
        _methodButtonsFlow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _methodButtonsFlow.Dock = DockStyle.Top;
        _methodButtonsFlow.Location = new Point(0, 46);
        _methodButtonsFlow.Margin = new Padding(0);
        _methodButtonsFlow.Name = "_methodButtonsFlow";
        _methodButtonsFlow.Size = new Size(322, 0);
        _methodButtonsFlow.TabIndex = 2;
        // 
        // _amountContainerLayout
        // 
        _amountContainerLayout.ColumnCount = 2;
        _amountContainerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
        _amountContainerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
        _amountContainerLayout.Dock = DockStyle.Fill;
        _amountContainerLayout.Location = new Point(0, 16);
        _amountContainerLayout.Margin = new Padding(0, 0, 6, 0);
        _amountContainerLayout.Name = "_amountContainerLayout";
        _amountContainerLayout.RowCount = 1;
        _amountContainerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _amountContainerLayout.Size = new Size(187, 40);
        _amountContainerLayout.TabIndex = 2;
        // 
        // pnlCart
        // 
        pnlCart.Dock = DockStyle.Fill;
        pnlCart.Location = new Point(2, 76);
        pnlCart.Margin = new Padding(0);
        pnlCart.Name = "pnlCart";
        pnlCart.Padding = new Padding(6, 0, 6, 0);
        pnlCart.Size = new Size(337, 416);
        pnlCart.TabIndex = 0;
        // 
        // flowCartActions
        // 
        flowCartActions.AutoSize = true;
        flowCartActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flowCartActions.Dock = DockStyle.Top;
        flowCartActions.Location = new Point(6, 3);
        flowCartActions.Margin = new Padding(0);
        flowCartActions.Name = "flowCartActions";
        flowCartActions.Size = new Size(325, 84);
        flowCartActions.TabIndex = 0;
        // 
        // tlpTotals
        // 
        tlpTotals.AutoSize = true;
        tlpTotals.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        tlpTotals.ColumnCount = 1;
        tlpTotals.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpTotals.Controls.Add(pnlTotalsRow1, 0, 0);
        tlpTotals.Controls.Add(_grandTotalLabel, 0, 1);
        tlpTotals.Controls.Add(_totalsDividerPanel, 0, 2);
        tlpTotals.Controls.Add(pnlTotalsRow2, 0, 3);
        tlpTotals.Controls.Add(_lifecycleFlow, 0, 4);
        tlpTotals.Dock = DockStyle.Top;
        tlpTotals.Location = new Point(6, 4);
        tlpTotals.Margin = new Padding(0);
        tlpTotals.Name = "tlpTotals";
        tlpTotals.RowCount = 5;
        tlpTotals.RowStyles.Add(new RowStyle());
        tlpTotals.RowStyles.Add(new RowStyle());
        tlpTotals.RowStyles.Add(new RowStyle(SizeType.Absolute, 2F));
        tlpTotals.RowStyles.Add(new RowStyle());
        tlpTotals.RowStyles.Add(new RowStyle());
        tlpTotals.Size = new Size(325, 160);
        tlpTotals.TabIndex = 0;
        // 
        // pnlTotalsRow1
        // 
        pnlTotalsRow1.AutoSize = true;
        pnlTotalsRow1.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pnlTotalsRow1.ColumnCount = 4;
        pnlTotalsRow1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        pnlTotalsRow1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        pnlTotalsRow1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        pnlTotalsRow1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        pnlTotalsRow1.Controls.Add(_subtotalLabel, 0, 0);
        pnlTotalsRow1.Controls.Add(_discountLabel, 1, 0);
        pnlTotalsRow1.Controls.Add(_taxLabel, 2, 0);
        pnlTotalsRow1.Controls.Add(_serviceChargeLabel, 3, 0);
        pnlTotalsRow1.Dock = DockStyle.Fill;
        pnlTotalsRow1.Location = new Point(0, 0);
        pnlTotalsRow1.Margin = new Padding(0);
        pnlTotalsRow1.Name = "pnlTotalsRow1";
        pnlTotalsRow1.RowCount = 1;
        pnlTotalsRow1.RowStyles.Add(new RowStyle());
        pnlTotalsRow1.Size = new Size(325, 14);
        pnlTotalsRow1.TabIndex = 0;
        // 
        // _subtotalLabel
        // 
        _subtotalLabel.Appearance.Font = new Font("Segoe UI", 8.5F);
        _subtotalLabel.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _subtotalLabel.Appearance.Options.UseFont = true;
        _subtotalLabel.Appearance.Options.UseForeColor = true;
        _subtotalLabel.Appearance.Options.UseTextOptions = true;
        _subtotalLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _subtotalLabel.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _subtotalLabel.Dock = DockStyle.Fill;
        _subtotalLabel.Location = new Point(0, 0);
        _subtotalLabel.Margin = new Padding(0);
        _subtotalLabel.MinimumSize = new Size(0, 14);
        _subtotalLabel.Name = "_subtotalLabel";
        _subtotalLabel.Size = new Size(81, 14);
        _subtotalLabel.TabIndex = 0;
        // 
        // _discountLabel
        // 
        _discountLabel.Appearance.Font = new Font("Segoe UI", 8.5F);
        _discountLabel.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _discountLabel.Appearance.Options.UseFont = true;
        _discountLabel.Appearance.Options.UseForeColor = true;
        _discountLabel.Appearance.Options.UseTextOptions = true;
        _discountLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _discountLabel.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _discountLabel.Dock = DockStyle.Fill;
        _discountLabel.Location = new Point(81, 0);
        _discountLabel.Margin = new Padding(0);
        _discountLabel.MinimumSize = new Size(0, 14);
        _discountLabel.Name = "_discountLabel";
        _discountLabel.Size = new Size(81, 14);
        _discountLabel.TabIndex = 1;
        // 
        // _taxLabel
        // 
        _taxLabel.Appearance.Font = new Font("Segoe UI", 8.5F);
        _taxLabel.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _taxLabel.Appearance.Options.UseFont = true;
        _taxLabel.Appearance.Options.UseForeColor = true;
        _taxLabel.Appearance.Options.UseTextOptions = true;
        _taxLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _taxLabel.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _taxLabel.Dock = DockStyle.Fill;
        _taxLabel.Location = new Point(162, 0);
        _taxLabel.Margin = new Padding(0);
        _taxLabel.MinimumSize = new Size(0, 14);
        _taxLabel.Name = "_taxLabel";
        _taxLabel.Size = new Size(81, 14);
        _taxLabel.TabIndex = 2;
        // 
        // _serviceChargeLabel
        // 
        _serviceChargeLabel.Appearance.Font = new Font("Segoe UI", 8.5F);
        _serviceChargeLabel.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _serviceChargeLabel.Appearance.Options.UseFont = true;
        _serviceChargeLabel.Appearance.Options.UseForeColor = true;
        _serviceChargeLabel.Appearance.Options.UseTextOptions = true;
        _serviceChargeLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _serviceChargeLabel.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _serviceChargeLabel.Dock = DockStyle.Fill;
        _serviceChargeLabel.Location = new Point(243, 0);
        _serviceChargeLabel.Margin = new Padding(0);
        _serviceChargeLabel.MinimumSize = new Size(0, 14);
        _serviceChargeLabel.Name = "_serviceChargeLabel";
        _serviceChargeLabel.Size = new Size(82, 14);
        _serviceChargeLabel.TabIndex = 3;
        // 
        // _grandTotalLabel
        // 
        _grandTotalLabel.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _grandTotalLabel.Appearance.Options.UseFont = true;
        _grandTotalLabel.Appearance.Options.UseForeColor = true;
        _grandTotalLabel.Appearance.Options.UseTextOptions = true;
        _grandTotalLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _grandTotalLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _grandTotalLabel.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _grandTotalLabel.Dock = DockStyle.Fill;
        _grandTotalLabel.Location = new Point(0, 16);
        _grandTotalLabel.Margin = new Padding(0, 2, 0, 2);
        _grandTotalLabel.MinimumSize = new Size(0, 22);
        _grandTotalLabel.Name = "_grandTotalLabel";
        _grandTotalLabel.Size = new Size(325, 22);
        _grandTotalLabel.TabIndex = 2;
        // 
        // _totalsDividerPanel
        // 
        _totalsDividerPanel.Dock = DockStyle.Fill;
        _totalsDividerPanel.Location = new Point(0, 42);
        _totalsDividerPanel.Margin = new Padding(0, 2, 0, 2);
        _totalsDividerPanel.Name = "_totalsDividerPanel";
        _totalsDividerPanel.Size = new Size(325, 1);
        _totalsDividerPanel.TabIndex = 3;
        // 
        // pnlTotalsRow2
        // 
        pnlTotalsRow2.AutoSize = true;
        pnlTotalsRow2.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pnlTotalsRow2.ColumnCount = 2;
        pnlTotalsRow2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        pnlTotalsRow2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        pnlTotalsRow2.Controls.Add(_paidLabel, 0, 0);
        pnlTotalsRow2.Controls.Add(_balanceLabel, 1, 0);
        pnlTotalsRow2.Dock = DockStyle.Fill;
        pnlTotalsRow2.Location = new Point(0, 42);
        pnlTotalsRow2.Margin = new Padding(0);
        pnlTotalsRow2.Name = "pnlTotalsRow2";
        pnlTotalsRow2.RowCount = 1;
        pnlTotalsRow2.RowStyles.Add(new RowStyle());
        pnlTotalsRow2.Size = new Size(325, 14);
        pnlTotalsRow2.TabIndex = 1;
        // 
        // _paidLabel
        // 
        _paidLabel.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _paidLabel.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _paidLabel.Appearance.Options.UseFont = true;
        _paidLabel.Appearance.Options.UseForeColor = true;
        _paidLabel.Appearance.Options.UseTextOptions = true;
        _paidLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _paidLabel.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _paidLabel.Dock = DockStyle.Fill;
        _paidLabel.Location = new Point(0, 0);
        _paidLabel.Margin = new Padding(0);
        _paidLabel.MinimumSize = new Size(0, 14);
        _paidLabel.Name = "_paidLabel";
        _paidLabel.Size = new Size(162, 14);
        _paidLabel.TabIndex = 0;
        // 
        // _balanceLabel
        // 
        _balanceLabel.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _balanceLabel.Appearance.ForeColor = Color.FromArgb(71, 85, 105);
        _balanceLabel.Appearance.Options.UseFont = true;
        _balanceLabel.Appearance.Options.UseForeColor = true;
        _balanceLabel.Appearance.Options.UseTextOptions = true;
        _balanceLabel.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _balanceLabel.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _balanceLabel.Dock = DockStyle.Fill;
        _balanceLabel.Location = new Point(162, 0);
        _balanceLabel.Margin = new Padding(0);
        _balanceLabel.MinimumSize = new Size(0, 14);
        _balanceLabel.Name = "_balanceLabel";
        _balanceLabel.Size = new Size(163, 14);
        _balanceLabel.TabIndex = 1;
        // 
        // _lifecycleFlow
        // 
        _lifecycleFlow.AutoScroll = true;
        _lifecycleFlow.AutoSize = true;
        _lifecycleFlow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _lifecycleFlow.Controls.Add(_resumeButton);
        _lifecycleFlow.Controls.Add(_sendToKitchenButton);
        _lifecycleFlow.Controls.Add(_completeButton);
        _lifecycleFlow.Controls.Add(_voidOrderButton);
        _lifecycleFlow.Controls.Add(_reopenButton);
        _lifecycleFlow.Dock = DockStyle.Top;
        _lifecycleFlow.Location = new Point(0, 56);
        _lifecycleFlow.Margin = new Padding(0);
        _lifecycleFlow.Name = "_lifecycleFlow";
        _lifecycleFlow.Size = new Size(325, 68);
        _lifecycleFlow.TabIndex = 4;
        // 
        // _resumeButton
        // 
        _resumeButton.AutoSize = true;
        _resumeButton.Location = new Point(0, 0);
        _resumeButton.Margin = new Padding(0, 0, 4, 4);
        _resumeButton.Name = "_resumeButton";
        _resumeButton.Padding = new Padding(10, 5, 10, 5);
        _resumeButton.Size = new Size(77, 32);
        _resumeButton.TabIndex = 2;
        _resumeButton.Text = "▶  Resume";
        _resumeButton.Click += ResumeButton_Click;
        // 
        // _sendToKitchenButton
        // 
        _sendToKitchenButton.AutoSize = true;
        _sendToKitchenButton.Location = new Point(81, 0);
        _sendToKitchenButton.Margin = new Padding(0, 0, 4, 4);
        _sendToKitchenButton.Name = "_sendToKitchenButton";
        _sendToKitchenButton.Padding = new Padding(10, 5, 10, 5);
        _sendToKitchenButton.Size = new Size(80, 32);
        _sendToKitchenButton.TabIndex = 3;
        _sendToKitchenButton.Text = "🍳  Kitchen";
        _sendToKitchenButton.Click += SendToKitchenButton_Click;
        // 
        // _completeButton
        // 
        _completeButton.Appearance.BackColor = Color.FromArgb(22, 163, 74);
        _completeButton.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _completeButton.Appearance.ForeColor = Color.White;
        _completeButton.Appearance.Options.UseBackColor = true;
        _completeButton.Appearance.Options.UseFont = true;
        _completeButton.Appearance.Options.UseForeColor = true;
        _completeButton.AutoSize = true;
        _completeButton.Location = new Point(165, 0);
        _completeButton.Margin = new Padding(0, 0, 4, 0);
        _completeButton.Name = "_completeButton";
        _completeButton.Padding = new Padding(10, 5, 10, 5);
        _completeButton.Size = new Size(110, 32);
        _completeButton.TabIndex = 4;
        _completeButton.Text = "✓  Complete";
        _completeButton.Click += CompleteButton_Click;
        // 
        // _voidOrderButton
        // 
        _voidOrderButton.AutoSize = true;
        _voidOrderButton.Location = new Point(0, 36);
        _voidOrderButton.Margin = new Padding(0, 0, 4, 0);
        _voidOrderButton.Name = "_voidOrderButton";
        _voidOrderButton.Padding = new Padding(10, 5, 10, 5);
        _voidOrderButton.Size = new Size(59, 32);
        _voidOrderButton.TabIndex = 5;
        _voidOrderButton.Text = "⊘  Void";
        _voidOrderButton.Click += VoidOrderButton_Click;
        // 
        // _reopenButton
        // 
        _reopenButton.AutoSize = true;
        _reopenButton.Location = new Point(63, 36);
        _reopenButton.Margin = new Padding(0);
        _reopenButton.Name = "_reopenButton";
        _reopenButton.Padding = new Padding(10, 5, 10, 5);
        _reopenButton.Size = new Size(78, 32);
        _reopenButton.TabIndex = 6;
        _reopenButton.Text = "↺  Reopen";
        _reopenButton.Click += ReopenButton_Click;
        // 
        // _customerDetailsLabel
        // 
        _customerDetailsLabel.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _customerDetailsLabel.Appearance.Options.UseFont = true;
        _customerDetailsLabel.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _customerDetailsLabel.Dock = DockStyle.Fill;
        _customerDetailsLabel.Location = new Point(0, 46);
        _customerDetailsLabel.Margin = new Padding(0, 0, 0, 4);
        _customerDetailsLabel.MinimumSize = new Size(0, 16);
        _customerDetailsLabel.Name = "_customerDetailsLabel";
        _customerDetailsLabel.Size = new Size(325, 16);
        _customerDetailsLabel.TabIndex = 1;
        // 
        // pnlSearch
        // 
        pnlSearch.AutoSize = true;
        pnlSearch.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pnlSearch.Controls.Add(tlpSearch);
        pnlSearch.Dock = DockStyle.Top;
        pnlSearch.Location = new Point(0, 43);
        pnlSearch.Margin = new Padding(0);
        pnlSearch.Name = "pnlSearch";
        pnlSearch.Padding = new Padding(6, 3, 6, 4);
        pnlSearch.Size = new Size(683, 39);
        pnlSearch.TabIndex = 1;
        // 
        // tlpSearch
        // 
        tlpSearch.AutoSize = true;
        tlpSearch.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        tlpSearch.ColumnCount = 4;
        tlpSearch.ColumnStyles.Add(new ColumnStyle());
        tlpSearch.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
        tlpSearch.ColumnStyles.Add(new ColumnStyle());
        tlpSearch.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
        tlpSearch.Controls.Add(_addQuantityEdit, 0, 0);
        tlpSearch.Controls.Add(_barcodeEdit, 1, 0);
        tlpSearch.Controls.Add(_addByBarcodeButton, 2, 0);
        tlpSearch.Dock = DockStyle.Top;
        tlpSearch.Location = new Point(6, 3);
        tlpSearch.Margin = new Padding(0);
        tlpSearch.Name = "tlpSearch";
        tlpSearch.RowCount = 1;
        tlpSearch.RowStyles.Add(new RowStyle());
        tlpSearch.Size = new Size(671, 32);
        tlpSearch.TabIndex = 0;
        // 
        // _addQuantityEdit
        // 
        _addQuantityEdit.Dock = DockStyle.Fill;
        _addQuantityEdit.EditValue = new decimal(new int[] { 1, 0, 0, 0 });
        _addQuantityEdit.Location = new Point(0, 0);
        _addQuantityEdit.Margin = new Padding(0, 0, 6, 0);
        _addQuantityEdit.Name = "_addQuantityEdit";
        _addQuantityEdit.Properties.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _addQuantityEdit.Properties.Appearance.Options.UseFont = true;
        _addQuantityEdit.Properties.MaxValue = new decimal(new int[] { 999, 0, 0, 0 });
        _addQuantityEdit.Properties.MinValue = new decimal(new int[] { 1, 0, 0, 0 });
        _addQuantityEdit.Size = new Size(52, 24);
        _addQuantityEdit.TabIndex = 0;
        // 
        // _barcodeEdit
        // 
        _barcodeEdit.Dock = DockStyle.Fill;
        _barcodeEdit.Location = new Point(58, 0);
        _barcodeEdit.Margin = new Padding(0, 0, 6, 0);
        _barcodeEdit.Name = "_barcodeEdit";
        _barcodeEdit.Properties.Appearance.Font = new Font("Segoe UI", 10F);
        _barcodeEdit.Properties.Appearance.Options.UseFont = true;
        _barcodeEdit.Properties.NullValuePrompt = "Scan barcode...";
        _barcodeEdit.Size = new Size(202, 24);
        _barcodeEdit.TabIndex = 1;
        _barcodeEdit.KeyDown += BarcodeEdit_KeyDown;
        // 
        // _addByBarcodeButton
        // 
        _addByBarcodeButton.AutoSize = true;
        _addByBarcodeButton.Dock = DockStyle.Fill;
        _addByBarcodeButton.Location = new Point(266, 0);
        _addByBarcodeButton.Margin = new Padding(0, 0, 6, 0);
        _addByBarcodeButton.Name = "_addByBarcodeButton";
        _addByBarcodeButton.Padding = new Padding(10, 5, 10, 5);
        _addByBarcodeButton.Size = new Size(58, 32);
        _addByBarcodeButton.TabIndex = 2;
        _addByBarcodeButton.Text = "➕ Add";
        _addByBarcodeButton.Click += AddByBarcodeButton_Click;
        // 
        // _categorySortFlow
        // 
        _categorySortFlow.AutoSize = true;
        _categorySortFlow.Controls.Add(_sortByNameButton);
        _categorySortFlow.Controls.Add(_sortByColorButton);
        _categorySortFlow.Location = new Point(9, 8);
        _categorySortFlow.Name = "_categorySortFlow";
        _categorySortFlow.Size = new Size(110, 26);
        _categorySortFlow.TabIndex = 0;
        // 
        // _sortByNameButton
        // 
        _sortByNameButton.AutoSize = true;
        _sortByNameButton.Location = new Point(0, 0);
        _sortByNameButton.Margin = new Padding(0, 0, 6, 4);
        _sortByNameButton.Name = "_sortByNameButton";
        _sortByNameButton.Size = new Size(42, 22);
        _sortByNameButton.TabIndex = 0;
        _sortByNameButton.Text = "🔤  A-Z";
        _sortByNameButton.Click += SortByNameButton_Click;
        // 
        // _sortByColorButton
        // 
        _sortByColorButton.AutoSize = true;
        _sortByColorButton.Location = new Point(48, 0);
        _sortByColorButton.Margin = new Padding(0, 0, 6, 4);
        _sortByColorButton.Name = "_sortByColorButton";
        _sortByColorButton.Size = new Size(56, 22);
        _sortByColorButton.TabIndex = 1;
        _sortByColorButton.Text = "🎨  Colour";
        _sortByColorButton.Click += SortByColorButton_Click;
        // 
        // _allCategoriesButton
        // 
        _allCategoriesButton.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _allCategoriesButton.Appearance.Options.UseBackColor = true;
        _allCategoriesButton.Appearance.Options.UseFont = true;
        _allCategoriesButton.Appearance.Options.UseForeColor = true;
        _allCategoriesButton.Appearance.Options.UseTextOptions = true;
        _allCategoriesButton.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        _allCategoriesButton.Location = new Point(122, 5);
        _allCategoriesButton.Margin = new Padding(0, 0, 6, 4);
        _allCategoriesButton.Name = "_allCategoriesButton";
        _allCategoriesButton.Size = new Size(84, 32);
        _allCategoriesButton.TabIndex = 0;
        _allCategoriesButton.Text = "▦  All Items";
        _allCategoriesButton.Click += AllCategoriesButton_Click;
        // 
        // tlpMain
        // 
        tlpMain.ColumnCount = 1;
        tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpMain.Controls.Add(pnlHeader, 0, 0);
        tlpMain.Controls.Add(_tlpBody, 0, 1);
        tlpMain.Dock = DockStyle.Fill;
        tlpMain.Location = new Point(0, 0);
        tlpMain.Margin = new Padding(0);
        tlpMain.Name = "tlpMain";
        tlpMain.RowCount = 2;
        tlpMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 45F));
        tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tlpMain.Size = new Size(1366, 768);
        tlpMain.TabIndex = 2;
        // 
        // _customerPickerColumnCode
        // 
        _customerPickerColumnCode.Caption = "Code";
        _customerPickerColumnCode.FieldName = "CustomerCode";
        _customerPickerColumnCode.MinWidth = 50;
        _customerPickerColumnCode.Name = "_customerPickerColumnCode";
        _customerPickerColumnCode.Visible = true;
        _customerPickerColumnCode.VisibleIndex = 0;
        _customerPickerColumnCode.Width = 150;
        // 
        // _customerPickerColumnName
        // 
        _customerPickerColumnName.Caption = "Customer";
        _customerPickerColumnName.FieldName = "Name";
        _customerPickerColumnName.MinWidth = 50;
        _customerPickerColumnName.Name = "_customerPickerColumnName";
        _customerPickerColumnName.Visible = true;
        _customerPickerColumnName.VisibleIndex = 1;
        _customerPickerColumnName.Width = 320;
        // 
        // _customerPickerColumnPhone
        // 
        _customerPickerColumnPhone.Caption = "Phone";
        _customerPickerColumnPhone.FieldName = "Phone";
        _customerPickerColumnPhone.MinWidth = 50;
        _customerPickerColumnPhone.Name = "_customerPickerColumnPhone";
        _customerPickerColumnPhone.Visible = true;
        _customerPickerColumnPhone.VisibleIndex = 2;
        _customerPickerColumnPhone.Width = 200;
        // 
        // _customerPickerColumnBalance
        // 
        _customerPickerColumnBalance.Caption = "Balance";
        _customerPickerColumnBalance.FieldName = "BalanceDisplay";
        _customerPickerColumnBalance.MinWidth = 50;
        _customerPickerColumnBalance.Name = "_customerPickerColumnBalance";
        _customerPickerColumnBalance.Visible = true;
        _customerPickerColumnBalance.VisibleIndex = 3;
        _customerPickerColumnBalance.Width = 180;
        // 
        // _moreActionsMenu
        // 
        _moreActionsMenu.ImageScalingSize = new Size(40, 40);
        _moreActionsMenu.Items.AddRange(new ToolStripItem[] { _transferTableButton, _mergeTablesButton, _splitBillButton, _orderNotesButton, _customerNotesButton, _addDiscountButton, _removeDiscountButton, _addServiceChargeButton, _removeServiceChargeButton });
        _moreActionsMenu.Name = "_moreActionsMenu";
        _moreActionsMenu.Size = new Size(217, 202);
        // 
        // _transferTableButton
        // 
        _transferTableButton.Name = "_transferTableButton";
        _transferTableButton.Size = new Size(216, 22);
        _transferTableButton.Text = "🔀  Transfer Table";
        _transferTableButton.Click += TransferTableButton_Click;
        // 
        // _mergeTablesButton
        // 
        _mergeTablesButton.Name = "_mergeTablesButton";
        _mergeTablesButton.Size = new Size(216, 22);
        _mergeTablesButton.Text = "🔗  Merge Tables";
        _mergeTablesButton.Click += MergeTablesButton_Click;
        // 
        // _splitBillButton
        // 
        _splitBillButton.Name = "_splitBillButton";
        _splitBillButton.Size = new Size(216, 22);
        _splitBillButton.Text = "➗  Split Bill";
        _splitBillButton.Click += SplitBillButton_Click;
        // 
        // _orderNotesButton
        // 
        _orderNotesButton.Name = "_orderNotesButton";
        _orderNotesButton.Size = new Size(216, 22);
        _orderNotesButton.Text = "📝  Order Notes";
        _orderNotesButton.Click += OrderNotesButton_Click;
        // 
        // _customerNotesButton
        // 
        _customerNotesButton.Name = "_customerNotesButton";
        _customerNotesButton.Size = new Size(216, 22);
        _customerNotesButton.Text = "👤  Customer Notes";
        _customerNotesButton.Click += CustomerNotesButton_Click;
        // 
        // _addDiscountButton
        // 
        _addDiscountButton.Name = "_addDiscountButton";
        _addDiscountButton.Size = new Size(216, 22);
        _addDiscountButton.Text = "🏷  Add Discount";
        _addDiscountButton.Click += AddDiscountButton_Click;
        // 
        // _removeDiscountButton
        // 
        _removeDiscountButton.Name = "_removeDiscountButton";
        _removeDiscountButton.Size = new Size(216, 22);
        _removeDiscountButton.Text = "🏷  Remove Discount";
        _removeDiscountButton.Click += RemoveDiscountButton_Click;
        // 
        // _addServiceChargeButton
        // 
        _addServiceChargeButton.Name = "_addServiceChargeButton";
        _addServiceChargeButton.Size = new Size(216, 22);
        _addServiceChargeButton.Text = "➕  Add Service Charge";
        _addServiceChargeButton.Click += AddServiceChargeButton_Click;
        // 
        // _removeServiceChargeButton
        // 
        _removeServiceChargeButton.Name = "_removeServiceChargeButton";
        _removeServiceChargeButton.Size = new Size(216, 22);
        _removeServiceChargeButton.Text = "➖  Remove Service Charge";
        _removeServiceChargeButton.Click += RemoveServiceChargeButton_Click;
        // 
        // RestaurantPosForm
        // 
        ClientSize = new Size(1366, 768);
        ControlBox = false;
        Controls.Add(tlpMain);
        IconOptions.ShowIcon = false;
        MinimumSize = new Size(1040, 700);
        Name = "RestaurantPosForm";
        Text = "Restaurant POS";
        WindowState = FormWindowState.Maximized;
        Load += RestaurantPosForm_Load;
        Resize += RestaurantPosForm_Resize;
        _quickOrdersStrip.ResumeLayout(false);
        _togglePanel.ResumeLayout(false);
        _productViewport.ResumeLayout(false);
        _paginationPanel.ResumeLayout(false);
        _paginationPanel.PerformLayout();
        _pnlPageButtons.ResumeLayout(false);
        _pnlPageButtons.PerformLayout();
        _tlpBody.ResumeLayout(false);
        _sidebarPanel.ResumeLayout(false);
        _tlpSidebar.ResumeLayout(false);
        pnlSidebarHeader.ResumeLayout(false);
        tlpHeaderLayout.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_cboSidebarFilter.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)pnlProducts).EndInit();
        pnlProducts.ResumeLayout(false);
        _tlpCenterRows.ResumeLayout(false);
        pnlFoodiesMenuHeader.ResumeLayout(false);
        pnlFoodiesMenuHeader.PerformLayout();
        _categoriesScrollContainer.ResumeLayout(false);
        tlpCategories.ResumeLayout(false);
        pnlCategoryButtonsWrapper.ResumeLayout(false);
        pnlCategoryButtonsWrapper.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)pnlCurrentOrder).EndInit();
        pnlCurrentOrder.ResumeLayout(false);
        _tlpRightRows.ResumeLayout(false);
        _tlpRightRows.PerformLayout();
        pnlOrderContext.ResumeLayout(false);
        tlpOrderContext.ResumeLayout(false);
        _customerContainer.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_customerPicker.Properties).EndInit();
        pnlCartHeaderCombined.ResumeLayout(false);
        pnlCartHeaderCombined.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_tablePicker.Properties).EndInit();
        _pnlOrderedItemsContainer.ResumeLayout(false);
        _pnlOrderedItemsContainer.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_lineGrid).EndInit();
        _lineContextMenu.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_lineGridView).EndInit();
        ((System.ComponentModel.ISupportInitialize)_lineRemoveEdit).EndInit();
        pnlCartActions.ResumeLayout(false);
        tlpCartActions.ResumeLayout(false);
        tlpCartActions.PerformLayout();
        pnlTotals.ResumeLayout(false);
        tlpSummary.ResumeLayout(false);
        tlpSummary.PerformLayout();
        pnlPaymentMethods.ResumeLayout(false);
        pnlPaymentMethods.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_paymentMethodLookup.Properties).EndInit();
        pnlAmountTendered.ResumeLayout(false);
        pnlAmountTendered.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_amountEdit.Properties).EndInit();
        pnlCashModule.ResumeLayout(false);
        pnlCashModule.PerformLayout();
        pnlKeypad.ResumeLayout(false);
        pnlQuickCash.ResumeLayout(false);
        pnlRightBottomActions.ResumeLayout(false);
        pnlHoldRecallRow.ResumeLayout(false);
        pnlHoldRecallRow.PerformLayout();
        pnlCheckoutRow.ResumeLayout(false);
        _headerTable.ResumeLayout(false);
        _headerTable.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_productSearchEdit.Properties).EndInit();
        _headerActions.ResumeLayout(false);
        _headerActions.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)pnlHeader).EndInit();
        pnlHeader.ResumeLayout(false);
        tlpHeader.ResumeLayout(false);
        tlpHeader.PerformLayout();
        _actionsButtonsFlow.ResumeLayout(false);
        _actionsButtonsFlow.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)pnlPayment).EndInit();
        tlpTotals.ResumeLayout(false);
        tlpTotals.PerformLayout();
        pnlTotalsRow1.ResumeLayout(false);
        pnlTotalsRow1.PerformLayout();
        pnlTotalsRow2.ResumeLayout(false);
        pnlTotalsRow2.PerformLayout();
        _lifecycleFlow.ResumeLayout(false);
        _lifecycleFlow.PerformLayout();
        pnlSearch.ResumeLayout(false);
        pnlSearch.PerformLayout();
        tlpSearch.ResumeLayout(false);
        tlpSearch.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_addQuantityEdit.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)_barcodeEdit.Properties).EndInit();
        _categorySortFlow.ResumeLayout(false);
        _categorySortFlow.PerformLayout();
        tlpMain.ResumeLayout(false);
        _moreActionsMenu.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    // The styling helpers this file used to call from InitializeComponent are
    // gone: ADR-007 forbids them there, because the Designer's CodeDom parser
    // abandons the whole method at the first one. Every call site above is now
    // written out in full. StyleCategoryButton survives - moved to
    // RestaurantPosForm.cs, where it belongs - because the category buttons
    // built from the menu at runtime still need it; the rest had no runtime
    // caller and were deleted rather than left as dead code.

    private void LineGridView_RowStyle(object sender, RowStyleEventArgs e)
    {
        if (_lineGridView.GetRow(e.RowHandle) is not OrderLineRow row)
        {
            return;
        }

        if (row.IsVoided)
        {
            e.Appearance.FontStyleDelta = FontStyle.Strikeout;
            e.Appearance.ForeColor = NeutralColor;
            e.Appearance.Options.UseFont = true;
            e.Appearance.Options.UseForeColor = true;
        }
        else if (row.IsPriceOverridden)
        {
            e.Appearance.ForeColor = WarningColor;
            e.Appearance.Options.UseForeColor = true;
        }
    }

    private void UpdateBillEmptyState(bool isEmpty)
    {
        // The empty-state message is painted by the grid itself via
        // LineGridView_CustomDrawEmptyForeground, which only fires when the
        // grid has no rows, so there is nothing to toggle here.
    }

    private void LineGridView_CustomDrawEmptyForeground(object sender, DevExpress.XtraGrid.Views.Base.CustomDrawEventArgs e)
    {
        e.Handled = true;
        using var font = new Font("Segoe UI", 11F);
        TextRenderer.DrawText(e.Graphics, "No active order lines.", font, e.Bounds, Color.Gray,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }


    // Major panel and layout controls declared as fields
    private PanelControl pnlHeader;
    private PanelControl pnlPayment;

    private TableLayoutPanel tlpMain;

    private TableLayoutPanel tlpHeader;
    private LabelControl _logoLabel;
    private LabelControl _cashierLabel;
    private LabelControl _orderStatusLabel;
    private FlowLayoutPanel _actionsButtonsFlow;
    private SimpleButton _refreshButton;
    private SimpleButton _printBillButton;
    private SimpleButton _paymentHistoryButton;
    private SimpleButton _moreActionsButton;
    private SimpleButton _operationsButton;
    private SimpleButton _logoutButton;

    private PanelControl pnlProducts;
    private FlowLayoutPanel _categoryButtonsPanel;
    private SimpleButton _allCategoriesButton;
    private Panel pnlSearch;
    private TableLayoutPanel tlpSearch;
    private SpinEdit _addQuantityEdit;
    private TextEdit _barcodeEdit;
    private SimpleButton _addByBarcodeButton;
    private TextEdit _productSearchEdit;
    private TableLayoutPanel _productTilesFlow;
    private LabelControl _tilesEmptyLabel;
    private FlowLayoutPanel _categorySortFlow;
    private SimpleButton _sortByNameButton;
    private SimpleButton _sortByColorButton;

    private PanelControl pnlCurrentOrder;
    private Panel pnlOrderContext;
    private TableLayoutPanel tlpOrderContext;
    private TableLayoutPanel _customerContainer;
    private DevExpress.XtraEditors.SearchLookUpEdit _customerPicker;
    private GridColumn _customerPickerColumnCode;
    private GridColumn _customerPickerColumnName;
    private GridColumn _customerPickerColumnPhone;
    private GridColumn _customerPickerColumnBalance;
    private SimpleButton _newCustomerButton;
    private LabelControl _customerDetailsLabel;
    private FlowLayoutPanel _orderTypeButtonsFlow;
    private SimpleButton _newTakeAwayButton;

    private Panel pnlCart;
    private GridControl _lineGrid;
    private GridView _lineGridView;
    private GridColumn _lineGridColumnName;
    private GridColumn _lineGridColumnQuantity;
    private GridColumn _lineGridColumnUnitPrice;
    private GridColumn _lineGridColumnLineTotal;
    private GridColumn _lineGridColumnNotes;
    private GridColumn _lineGridColumnRemove;
    private DevExpress.XtraEditors.Repository.RepositoryItemButtonEdit _lineRemoveEdit;

    private TableLayoutPanel pnlCartActions;
    private FlowLayoutPanel flowCartActions;
    private SimpleButton _decreaseQuantityButton;
    private SimpleButton _increaseQuantityButton;
    private SimpleButton _editQuantityButton;
    private SimpleButton _editLineNotesButton;
    private SimpleButton _overridePriceButton;
    private SimpleButton _voidLineButton;
    private SimpleButton _removeLineButton;

    private Panel pnlTotals;
    private TableLayoutPanel tlpTotals;
    private TableLayoutPanel pnlTotalsRow1;
    private TableLayoutPanel pnlTotalsRow2;
    private LabelControl _subtotalLabel;
    private LabelControl _discountLabel;
    private LabelControl _taxLabel;
    private LabelControl _serviceChargeLabel;
    private Panel _totalsDividerPanel;
    private LabelControl _grandTotalLabel;
    private LabelControl _paidLabel;
    private LabelControl _balanceLabel;

    private FlowLayoutPanel _lifecycleFlow;
    private SimpleButton _cancelOrderButton;
    private SimpleButton _holdButton;
    private SimpleButton _resumeButton;
    private SimpleButton _recallButton;
    private SimpleButton _clearButton;
    private SimpleButton _sendToKitchenButton;
    private SimpleButton _completeButton;
    private SimpleButton _voidOrderButton;
    private SimpleButton _reopenButton;

    private TableLayoutPanel tlpPayment;
    private TableLayoutPanel pnlPaymentMethods;
    private LabelControl _paymentBalanceLabel;
    private LabelControl _methodsHeaderLabel;
    private FlowLayoutPanel _methodButtonsFlow;

    private TableLayoutPanel pnlAmountTendered;
    private LabelControl _amountTitleLabel;
    private LabelControl _changeTitleLabel;
    private TableLayoutPanel _amountContainerLayout;
    private TextEdit _amountEdit;
    private SimpleButton _exactAmountButton;
    private LabelControl _changeValueLabel;

    private TableLayoutPanel pnlKeypad;
    private SimpleButton _keypad7Button;
    private SimpleButton _keypad8Button;
    private SimpleButton _keypad9Button;
    private SimpleButton _keypad4Button;
    private SimpleButton _keypad5Button;
    private SimpleButton _keypad6Button;
    private SimpleButton _keypad1Button;
    private SimpleButton _keypad2Button;
    private SimpleButton _keypad3Button;
    private SimpleButton _keypadDecimalButton;
    private SimpleButton _keypad0Button;
    private SimpleButton _keypadBackspaceButton;
    private SimpleButton _keypadClearButton;

    private TableLayoutPanel pnlQuickCash;
    private SimpleButton _quickCash100Button;
    private SimpleButton _quickCash200Button;
    private SimpleButton _quickCash500Button;
    private SimpleButton _quickCash1000Button;
    private SimpleButton _quickCash2000Button;
    private SimpleButton _quickCash5000Button;
    private SimpleButton _recordButton;
    private SimpleButton _splitPaymentButton;

    private ContextMenuStrip _moreActionsMenu;
    private ToolStripMenuItem _transferTableButton;
    private ToolStripMenuItem _mergeTablesButton;
    private ToolStripMenuItem _splitBillButton;
    private ToolStripMenuItem _orderNotesButton;
    private ToolStripMenuItem _customerNotesButton;
    private ToolStripMenuItem _addDiscountButton;
    private ToolStripMenuItem _removeDiscountButton;
    private ToolStripMenuItem _addServiceChargeButton;
    private ToolStripMenuItem _removeServiceChargeButton;

    private ContextMenuStrip _lineContextMenu;
    private ToolStripMenuItem _lineMenuEditQuantity;
    private ToolStripMenuItem _lineMenuEditNotes;
    private ToolStripMenuItem _lineMenuOverridePrice;
    private ToolStripSeparator _lineMenuSeparator;
    private ToolStripMenuItem _lineMenuVoidLine;
    private ToolStripMenuItem _lineMenuRemoveLine;
}
