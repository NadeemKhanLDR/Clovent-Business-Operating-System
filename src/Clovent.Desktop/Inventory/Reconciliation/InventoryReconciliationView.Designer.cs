using Clovent.Desktop.MasterData;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace Clovent.Desktop.Inventory.Reconciliation;

partial class InventoryReconciliationView
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer components = null;

    private EntityPicker _warehousePicker;
    private TextEdit _searchEdit;
    private ComboBoxEdit _filterCombo;
    private SimpleButton _refreshButton;
    private SimpleButton _exportButton;
    private LabelControl _statusLabel;

    private GridControl _gridControl;
    private GridView _gridView;

    private PanelControl _adjustmentPanel;
    private LabelControl _selectedItemLabel;
    private LabelControl _physicalQuantityLabel;
    private SpinEdit _physicalQuantityEdit;
    private LabelControl _reasonLabel;
    private MemoEdit _reasonEdit;
    private LabelControl _previewLabel;
    private SimpleButton _applyButton;

    private LabelControl _historyHeadingLabel;
    private GridControl _historyGridControl;
    private GridView _historyGridView;

    #region Component Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify the contents of
    /// this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        Dock = DockStyle.Fill;
        Name = "InventoryReconciliationView";

        _warehousePicker = new EntityPicker("Warehouse:", comboWidth: 260, customPadding: new Padding(12, 12, 8, 8));

        _searchEdit = new TextEdit
        {
            Name = "_searchEdit",
            Width = 220,
            Margin = new Padding(6, 12, 12, 0)
        };
        _searchEdit.Properties.NullValuePrompt = "Search SKU / product...";

        _filterCombo = new ComboBoxEdit
        {
            Name = "_filterCombo",
            Width = 170,
            Margin = new Padding(6, 12, 12, 0)
        };
        _filterCombo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _filterCombo.Properties.Items.AddRange(new object[] { "All", "Discrepant", "Balanced", "Legacy Ambiguity" });
        _filterCombo.SelectedIndex = 0;

        _refreshButton = new SimpleButton
        {
            Name = "_refreshButton",
            Text = "Refresh",
            AutoSize = true,
            MinimumSize = new Size(100, 30),
            Margin = new Padding(4, 8, 8, 4),
            Cursor = Cursors.Hand
        };

        _exportButton = new SimpleButton
        {
            Name = "_exportButton",
            Text = "Export Excel",
            AutoSize = true,
            MinimumSize = new Size(120, 30),
            Margin = new Padding(4, 8, 8, 4),
            Cursor = Cursors.Hand
        };

        _statusLabel = new LabelControl
        {
            Name = "_statusLabel",
            Text = string.Empty,
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Fill,
            Height = 24,
            Margin = new Padding(12, 2, 12, 2)
        };

        _gridControl = new GridControl
        {
            Name = "_gridControl",
            Dock = DockStyle.Fill,
            Margin = new Padding(12, 4, 12, 6)
        };
        _gridView = new GridView
        {
            Name = "_gridView",
            OptionsBehavior = { Editable = false },
            OptionsSelection = { MultiSelect = false },
            OptionsView = { ShowGroupPanel = false, ColumnAutoWidth = true }
        };
        _gridControl.MainView = _gridView;
        _gridControl.ViewCollection.Add(_gridView);

        var warehouseCol = _gridView.Columns.AddVisible("WarehouseName", "Warehouse");
        warehouseCol.Width = 170;
        var skuCol = _gridView.Columns.AddVisible("Sku", "SKU");
        skuCol.Width = 120;
        var productCol = _gridView.Columns.AddVisible("ProductName", "Product");
        productCol.Width = 220;
        var onHandCol = _gridView.Columns.AddVisible("QuantityOnHand", "On Hand");
        onHandCol.Width = 95;
        var ledgerCol = _gridView.Columns.AddVisible("RawLedgerSum", "Ledger Sum");
        ledgerCol.Width = 95;
        var varianceCol = _gridView.Columns.AddVisible("Variance", "Variance");
        varianceCol.Width = 95;
        var legacyCol = _gridView.Columns.AddVisible("LegacyUnqualifiedAdjustmentCount", "Legacy Adj.");
        legacyCol.Width = 90;
        var txnCol = _gridView.Columns.AddVisible("TransactionCount", "Txns");
        txnCol.Width = 70;
        var statusCol = _gridView.Columns.AddVisible("Status", "Status");
        statusCol.Width = 140;

        _adjustmentPanel = new PanelControl
        {
            Name = "_adjustmentPanel",
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };

        var adjustmentLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(12, 6, 12, 6),
            Margin = new Padding(0)
        };
        adjustmentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        adjustmentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        adjustmentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        adjustmentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
        adjustmentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _selectedItemLabel = new LabelControl
        {
            Name = "_selectedItemLabel",
            Text = "Select a reconciliation row to review and adjust.",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 26,
            Margin = new Padding(0, 0, 0, 4)
        };

        var physicalRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 4)
        };
        physicalRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        physicalRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170F));
        physicalRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        physicalRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _physicalQuantityLabel = new LabelControl
        {
            Name = "_physicalQuantityLabel",
            Text = "Physical Qty:",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(0, 8, 8, 0)
        };

        _physicalQuantityEdit = new SpinEdit
        {
            Name = "_physicalQuantityEdit",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 12, 2)
        };
        _physicalQuantityEdit.Properties.MinValue = -1000000m;
        _physicalQuantityEdit.Properties.MaxValue = 1000000000m;
        _physicalQuantityEdit.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        _physicalQuantityEdit.EditValue = null;

        _previewLabel = new LabelControl
        {
            Name = "_previewLabel",
            Text = string.Empty,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 30,
            Margin = new Padding(0, 4, 0, 0)
        };

        physicalRow.Controls.Add(_physicalQuantityLabel, 0, 0);
        physicalRow.Controls.Add(_physicalQuantityEdit, 1, 0);
        physicalRow.Controls.Add(_previewLabel, 2, 0);

        var reasonRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 4)
        };
        reasonRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        reasonRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        reasonRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _reasonLabel = new LabelControl
        {
            Name = "_reasonLabel",
            Text = "Reason:",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(0, 6, 8, 0)
        };

        _reasonEdit = new MemoEdit
        {
            Name = "_reasonEdit",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 0)
        };
        _reasonEdit.Properties.NullValuePrompt = "Owner-confirmed count explanation (required)";

        reasonRow.Controls.Add(_reasonLabel, 0, 0);
        reasonRow.Controls.Add(_reasonEdit, 1, 0);

        var actionRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0)
        };

        _applyButton = new SimpleButton
        {
            Name = "_applyButton",
            Text = "Apply Adjustment",
            AutoSize = true,
            MinimumSize = new Size(150, 32),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 4, 0, 0)
        };
        _applyButton.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _applyButton.Appearance.Options.UseFont = true;
        _applyButton.Enabled = false;

        actionRow.Controls.Add(_applyButton);

        adjustmentLayout.Controls.Add(_selectedItemLabel, 0, 0);
        adjustmentLayout.Controls.Add(physicalRow, 0, 1);
        adjustmentLayout.Controls.Add(reasonRow, 0, 2);
        adjustmentLayout.Controls.Add(actionRow, 0, 3);
        _adjustmentPanel.Controls.Add(adjustmentLayout);

        _historyHeadingLabel = new LabelControl
        {
            Name = "_historyHeadingLabel",
            Text = "Session Reconciliation History (Before / After Audit)",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 26,
            Margin = new Padding(12, 4, 12, 2)
        };

        _historyGridControl = new GridControl
        {
            Name = "_historyGridControl",
            Dock = DockStyle.Fill,
            Margin = new Padding(12, 2, 12, 12)
        };
        _historyGridView = new GridView
        {
            Name = "_historyGridView",
            OptionsBehavior = { Editable = false },
            OptionsSelection = { MultiSelect = false },
            OptionsView = { ShowGroupPanel = false, ColumnAutoWidth = true }
        };
        _historyGridControl.MainView = _historyGridView;
        _historyGridControl.ViewCollection.Add(_historyGridView);

        var executedCol = _historyGridView.Columns.AddVisible("ExecutedAtUtc", "Executed (UTC)");
        executedCol.Width = 150;
        var histWarehouseCol = _historyGridView.Columns.AddVisible("WarehouseName", "Warehouse");
        histWarehouseCol.Width = 140;
        var histSkuCol = _historyGridView.Columns.AddVisible("Sku", "SKU");
        histSkuCol.Width = 100;
        var histProductCol = _historyGridView.Columns.AddVisible("ProductName", "Product");
        histProductCol.Width = 180;
        var beforeOnHandCol = _historyGridView.Columns.AddVisible("BeforeQuantityOnHand", "Before On Hand");
        beforeOnHandCol.Width = 105;
        var beforeLedgerCol = _historyGridView.Columns.AddVisible("BeforeRawLedgerSum", "Before Ledger");
        beforeLedgerCol.Width = 100;
        var beforeVarianceCol = _historyGridView.Columns.AddVisible("BeforeVariance", "Before Variance");
        beforeVarianceCol.Width = 105;
        var deltaCol = _historyGridView.Columns.AddVisible("AppliedDelta", "Delta");
        deltaCol.Width = 80;
        var afterLedgerCol = _historyGridView.Columns.AddVisible("AfterRawLedgerSum", "After Ledger");
        afterLedgerCol.Width = 100;
        var afterVarianceCol = _historyGridView.Columns.AddVisible("AfterVariance", "After Variance");
        afterVarianceCol.Width = 100;
        var resultCol = _historyGridView.Columns.AddVisible("Result", "Result");
        resultCol.Width = 130;
        var reasonCol = _historyGridView.Columns.AddVisible("Reason", "Reason");
        reasonCol.Width = 220;
        var keyCol = _historyGridView.Columns.AddVisible("ReconciliationKey", "Reconciliation Key");
        keyCol.Width = 230;

        var headerFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(8, 4, 8, 4),
            Margin = new Padding(0)
        };

        var searchLabel = new LabelControl
        {
            Text = "Search:",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(8, 16, 4, 0)
        };
        var filterLabel = new LabelControl
        {
            Text = "Filter:",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(4, 16, 4, 0)
        };

        headerFlow.Controls.Add(_warehousePicker);
        headerFlow.Controls.Add(searchLabel);
        headerFlow.Controls.Add(_searchEdit);
        headerFlow.Controls.Add(filterLabel);
        headerFlow.Controls.Add(_filterCombo);
        headerFlow.Controls.Add(_refreshButton);
        headerFlow.Controls.Add(_exportButton);

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));

        mainLayout.Controls.Add(headerFlow, 0, 0);
        mainLayout.Controls.Add(_gridControl, 0, 1);
        mainLayout.Controls.Add(_adjustmentPanel, 0, 2);
        mainLayout.Controls.Add(_historyHeadingLabel, 0, 3);
        mainLayout.Controls.Add(_historyGridControl, 0, 4);

        Controls.Add(mainLayout);

        _warehousePicker.SelectionChanged += WarehousePicker_SelectionChanged;
        _filterCombo.SelectedIndexChanged += FilterCombo_SelectedIndexChanged;
        _searchEdit.EditValueChanged += SearchEdit_EditValueChanged;
        _refreshButton.Click += RefreshButton_Click;
        _exportButton.Click += ExportButton_Click;
        _physicalQuantityEdit.EditValueChanged += AdjustmentInput_EditValueChanged;
        _reasonEdit.EditValueChanged += AdjustmentInput_EditValueChanged;
        _applyButton.Click += ApplyButton_Click;
        _gridView.FocusedRowChanged += GridView_FocusedRowChanged;
        Load += InventoryReconciliationView_Load;
    }

    #endregion
}
