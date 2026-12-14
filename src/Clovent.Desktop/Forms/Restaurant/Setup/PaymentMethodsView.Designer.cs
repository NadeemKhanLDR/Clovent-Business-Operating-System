using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace Clovent.Desktop.Forms.Restaurant.Setup;

partial class PaymentMethodsView
{
    private readonly GridControl _methodGrid = new();
    private readonly GridView _methodView = new();
    private readonly GridControl _historyGrid = new();
    private readonly GridView _historyView = new();
    private readonly Panel _historyPanel = new();
    private readonly SimpleButton _idsButton = new() { Text="Record IDs", ToolTip="Inspect source record identifiers" };
    private readonly SimpleButton _newButton = new() { Text = "New", ToolTip = "New Payment Method" };
    private readonly SimpleButton _saveButton = new() { Text = "Save" };
    private readonly SimpleButton _cancelButton = new() { Text = "Cancel" };
    private readonly SimpleButton _refreshButton = new() { Text = "Refresh" };
    private readonly SimpleButton _backButton = new() { Text = "Back to Payment Methods" };
    private readonly SimpleButton _previousButton = new() { Text = "Previous" };
    private readonly SimpleButton _nextButton = new() { Text = "Next" };
    private readonly LabelControl _pageLabel = new();
    private GridColumn _nameColumn = null!;
    private GridColumn _activeColumn = null!;
    private GridColumn _editColumn = null!;
    private GridColumn _historyColumn = null!;

    private void InitializeComponent()
    {
        SuspendLayout();
        Name = nameof(PaymentMethodsView);
        Dock = DockStyle.Fill;

        ConfigureGrid(_methodGrid, _methodView);
        _methodView.OptionsView.ShowAutoFilterRow = true;
        _methodView.OptionsBehavior.EditorShowMode = EditorShowMode.MouseDown;
        _methodGrid.DataSource = _rows;

        var active = new RepositoryItemCheckEdit();
        _methodGrid.RepositoryItems.Add(active);
        _nameColumn = AddColumn(_methodView, nameof(PaymentMethodRow.Name), "Payment Method Name", 235, true);
        _activeColumn = AddColumn(_methodView, nameof(PaymentMethodRow.Active), "Active", 65, true);
        _activeColumn.ColumnEdit = active;
        AddColumn(_methodView, nameof(PaymentMethodRow.CreatedAt), "Created Date", 155);
        AddColumn(_methodView, nameof(PaymentMethodRow.TransactionCount), "Transaction Count", 120);
        _historyColumn = AddActionColumn("View Transactions", 130);
        _editColumn = AddActionColumn("Edit", 70);
        _deleteColumn = AddActionColumn("Delete", 85);
        _methodView.ShowingEditor += MethodShowingEditor;
        _methodView.DoubleClick += (_,_) =>
        {
            if (FocusedRow is { } row && (_methodView.FocusedColumn == _nameColumn || _methodView.FocusedColumn.FieldName == "CreatedAt"))
                BeginInlineEdit(row, false);
        };
        _methodView.RowCellClick += async (_,e) =>
        {
            if (e.Column.FieldName == "TransactionCount" && _draft == null && _canViewTransactions && FocusedRow is { } row)
                await RunAsync(_ => History(Item(row.Id),false), "view payment transactions");
        };
        ((RepositoryItemButtonEdit)_deleteColumn.ColumnEdit).ButtonClick += async (_,_) =>
        {
            if (FocusedRow is { } row && _draft == null && _canEdit && _canDeactivate && _canViewTransactions)
                await RunAsync(_ => Delete(Item(row.Id),_methodView.FocusedRowHandle), "delete this payment method");
        };

        ((RepositoryItemButtonEdit)_editColumn.ColumnEdit).ButtonClick += (_, _) =>
        {
            if (FocusedRow is { } row)
                BeginInvoke(() => BeginInlineEdit(row, isNew: false));
        };
        ((RepositoryItemButtonEdit)_historyColumn.ColumnEdit).ButtonClick += async (_, _) =>
        {
            if (_draft is null && FocusedRow is { } row)
                await RunAsync(_ => History(Item(row.Id),false), "view payment transactions");
        };

        ConfigureGrid(_historyGrid, _historyView);
        _historyView.OptionsBehavior.Editable = false;
        AddColumn(_historyView, "OrderNumber", "Order / Invoice", 160);
        var amount = AddColumn(_historyView, "Amount", "Amount", 110);
        amount.DisplayFormat.FormatType = FormatType.Numeric;
        amount.DisplayFormat.FormatString = "N2";
        AddColumn(_historyView, "Status", "Payment Status", 100);
        AddColumn(_historyView, "RecordedAt", "Recorded Date", 160);
        AddColumn(_historyView, "PaymentId", "Payment ID", 250);

        var ids = _idsButton;
        ids.Click += async (_,_) =>
        {
            if (_canViewTransactions && FocusedRow is { } row && _draft == null)
                await RunAsync(services => OpenHistoryAsync(services,row.Id,0), "view payment identifiers");
        };
        _search.TextChanged += (_,_) => _methodView.ApplyFindFilter(_search.Text);
        var toolbar = BuildToolbar(new LabelControl {Text="Search"}, _search, _newButton, _saveButton, _cancelButton, _refreshButton, ids);
        var historyToolbar = BuildToolbar(_backButton, _previousButton, _nextButton, _pageLabel);
        _historyPanel.Dock = DockStyle.Fill;
        _historyPanel.Visible = false;
        _historyPanel.Controls.Add(_historyGrid);
        _historyPanel.Controls.Add(historyToolbar);

        Controls.Add(_methodGrid);
        Controls.Add(_historyPanel);
        Controls.Add(toolbar);
        Controls.Add(_notice);

        _newButton.Click += (_, _) => BeginInlineEdit(new PaymentMethodRow(null, null), isNew: true);
        _saveButton.Click += async (_, _) =>
        {
            _methodView.PostEditor();
            _methodView.CloseEditor();
            await RunAsync(SaveEditAsync, "save the payment method");
        };
        _cancelButton.Click += (_, _) => CancelEdit();
        _refreshButton.Click += async (_, _) => await RunAsync(ReloadAsync, "refresh payment methods");
        _backButton.Click += (_, _) =>
        {
            _historyMethod = null;
            _historyPanel.Visible = false;
            _methodGrid.Visible = true;
            UpdateActions();
        };
        _previousButton.Click += async (_, _) =>
        {
            if (_historyMethod is { } id && _page > 0)
                await RunAsync(services => OpenHistoryAsync(services, id, _page - 1), "load previous payments");
        };
        _nextButton.Click += async (_, _) =>
        {
            if (_historyMethod is { } id && _hasMore)
                await RunAsync(services => OpenHistoryAsync(services, id, _page + 1), "load more payments");
        };

        Load += ScreenLoaded;
        UpdateActions();
        ResumeLayout(true);
    }

    private static TableLayoutPanel BuildToolbar(params Control[] controls)
    {
        var toolbar = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = controls.Length,
            RowCount = 1,
            Padding = new Padding(8)
        };
        toolbar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        foreach (var control in controls)
        {
            control.AutoSize = true;
            control.Anchor = AnchorStyles.Left;
            control.Margin = new Padding(0, 0, 8, 0);
            if (control is SimpleButton)
                control.Padding = new Padding(8, 4, 8, 4);
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            toolbar.Controls.Add(control);
        }
        return toolbar;
    }

    private static void ConfigureGrid(GridControl grid, GridView view)
    {
        grid.Dock = DockStyle.Fill;
        grid.ViewCollection.Add(view);
        grid.MainView = view;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ColumnAutoWidth = false;
        view.OptionsView.ShowButtonMode = DevExpress.XtraGrid.Views.Base.ShowButtonModeEnum.ShowAlways;
    }

    private static GridColumn AddColumn(GridView view, string field, string caption, int width, bool editable = false)
    {
        var column = view.Columns.AddVisible(field, caption);
        column.Width = width;
        column.MinWidth = width;
        column.OptionsColumn.AllowEdit = editable;
        column.OptionsColumn.ReadOnly = !editable;
        return column;
    }

    private GridColumn AddActionColumn(string caption, int width)
    {
        var column = AddColumn(_methodView, caption.Replace(" ", ""), caption, width, editable: true);
        column.UnboundDataType = typeof(string);
        column.OptionsColumn.AllowSort = DefaultBoolean.False;
        column.OptionsFilter.AllowFilter = false;
        column.OptionsFilter.AllowAutoFilter = false;
        var editor = new RepositoryItemButtonEdit { TextEditStyle = TextEditStyles.HideTextEditor };
        editor.Buttons.Clear();
        editor.Buttons.Add(new EditorButton(ButtonPredefines.Glyph) { Caption = caption });
        _methodGrid.RepositoryItems.Add(editor);
        column.ColumnEdit = editor;
        return column;
    }
}
