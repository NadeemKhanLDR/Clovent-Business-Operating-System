using System.ComponentModel;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Forms.Base.Appearance;
using Clovent.Desktop.Sessions;
using Clovent.Restaurant.Application.ActivityLogs.Commands;
using Clovent.Restaurant.Application.PaymentMethods;
using Clovent.Restaurant.Application.PaymentMethods.Commands;
using Clovent.Restaurant.Application.PaymentMethods.Dtos;
using Clovent.Restaurant.Application.PaymentMethods.Queries;
using Clovent.Restaurant.PaymentMethods;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Clovent.Desktop.Forms.Restaurant.Setup;

/// <summary>Maintains payment methods through a single inline edit row.</summary>
[DesignerCategory("Code")]
public sealed partial class PaymentMethodsView : XtraUserControl
{
    private readonly IServiceScopeFactory? _scopeFactory;
    private readonly ICurrentSession? _session;
    private readonly ILogger<PaymentMethodsView> _logger;
    private readonly BindingList<PaymentMethodRow> _rows = [];
    private PaymentMethodRow? _draft;
    private PaymentMethodDto? _original;
    private IReadOnlyList<PaymentMethodTransaction> _paymentPage = [];
    private int _page;
    private bool _hasMore;
    private Guid? _historyMethod;
    private bool _busy;
    private List<MethodRow> _methods = [];
    private readonly Label _notice = new() { Dock=DockStyle.Bottom, AutoSize=true, ForeColor=Color.Firebrick, Padding=new Padding(6) };
    private readonly TextBox _search = new() { PlaceholderText="Search", Width=200 };
    private DevExpress.XtraGrid.Columns.GridColumn _deleteColumn = null!;
    private MethodRow Item(Guid id) => _methods.Single(x => x.Id == id);
    private async Task<MethodResult> Send(ManageMethods request)
    {
        using var scope = _scopeFactory!.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request);
    }
    private async Task Committed(Guid? id)
    {
        using var scope = _scopeFactory!.CreateScope();
        await LoadRowsAsync(scope.ServiceProvider.GetRequiredService<IMediator>(), id);
    }

    private bool _canCreate;
    private bool _canEdit;
    private bool _canActivate;
    private bool _canDeactivate;
    private bool _canViewTransactions;

    /// <summary>Constructs the layout for the designer.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public PaymentMethodsView() : this(null, null, Microsoft.Extensions.Logging.Abstractions.NullLogger<PaymentMethodsView>.Instance) { }

    /// <summary>Creates the Back Office payment method screen.</summary>
    public PaymentMethodsView(IServiceScopeFactory? scopeFactory, ICurrentSession? session, ILogger<PaymentMethodsView> logger)
    {
        _scopeFactory = scopeFactory;
        _session = session;
        _logger = logger;
        InitializeComponent();
    }

    private async void ScreenLoaded(object? sender, EventArgs e)
    {
        if (DesignModeHelper.IsInDesignMode || _scopeFactory is null)
            return;

        AppearanceManager.Apply(this, "Restaurant", nameof(PaymentMethodsView));
        await RunAsync(ReloadAsync, "load payment methods");
        if (IsDisposed) return;
        SizeColumns(_methodView);
        SizeColumns(_historyView);
        _methodGrid.Resize += (_,_) => FillNameColumn();
        FillNameColumn();
    }

    private static void SizeColumns(GridView view)
    {
        var font = view.Appearance.Row.Font;
        foreach (DevExpress.XtraGrid.Columns.GridColumn col in view.Columns)
        {
            var example = col.FieldName switch
            {
                "CreatedAt" or "RecordedAt" => BusinessDateTimeFormatter.Format(DateTimeOffset.UtcNow),
                "PaymentId" => Guid.Empty.ToString(),
                _ => col.Caption
            };
            var width = Math.Max(TextRenderer.MeasureText(col.Caption,font).Width, TextRenderer.MeasureText(example,font).Width);
            col.MinWidth = Math.Max(col.MinWidth, width + font.Height);
            col.Width = col.MinWidth;
        }
    }

    private void FillNameColumn()
    {
        var reserved = _methodView.VisibleColumns.Cast<DevExpress.XtraGrid.Columns.GridColumn>()
            .Where(c => c != _nameColumn).Sum(c => c.Width);
        _nameColumn.Width = Math.Max(_nameColumn.MinWidth,
            _methodGrid.ClientSize.Width - reserved - _methodView.IndicatorWidth - SystemInformation.VerticalScrollBarWidth - 8);
    }

    private async Task RunAsync(Func<IServiceProvider, Task> operation, string description)
    {
        if (_busy || _scopeFactory is null)
            return;

        _busy = true;
        UpdateActions();
        try
        {
            using var scope = _scopeFactory.CreateScope();
            await GuardedAction.RunAsync(this, _logger, () => operation(scope.ServiceProvider), description);
        }
        finally
        {
            _busy = false;
            if (!IsDisposed && !Disposing)
                UpdateActions();
        }
    }

    private async Task ReloadAsync(IServiceProvider services)
    {
        var access = services.GetRequiredService<IPaymentMethodManagementAccess>();
        _canCreate = await access.CanAsync("create", default);
        _canEdit = await access.CanAsync("edit", default);
        _canActivate = await access.CanAsync("activate", default);
        _canDeactivate = await access.CanAsync("deactivate", default);
        _canViewTransactions = await access.CanAsync("viewtransactions", default);
        await LoadRowsAsync(services.GetRequiredService<IMediator>(), FocusedRow?.Id);
    }

    private PaymentMethodRow? FocusedRow => _methodView.GetFocusedRow() as PaymentMethodRow;

    private async Task LoadRowsAsync(IMediator mediator, Guid? selection)
    {
        var results = await mediator.Send(new ListPaymentMethodManagementQuery());
        _methods = results.Select(x => new MethodRow(x.Method.PaymentMethodId, x.Method.Name,
            x.Method.Status == "Active", x.Method.CreatedAtUtc, x.TransactionCount ?? 0,
            PaymentMethod.RequiredCoreNames.Contains(x.Method.Name,StringComparer.OrdinalIgnoreCase) ||
            !Clovent.Restaurant.Application.Customers.Commands.CustomerCollectionTender.IsReceivable(x.Method.Name))).ToList();
        if (IsDisposed || Disposing)
            return;

        _methodView.BeginDataUpdate();
        try
        {
            _rows.Clear();
            foreach (var item in _methods)
                _rows.Add(new PaymentMethodRow(new PaymentMethodDto(item.Id, item.Name, item.Active ? "Active" : "Inactive", item.Created),
                    _canViewTransactions ? item.Transactions : null));
        }
        finally
        {
            _methodView.EndDataUpdate();
        }
        if (selection.HasValue)
        {
            var handle = _methodView.LocateByValue(nameof(PaymentMethodRow.Id), selection.Value);
            if (handle != DevExpress.XtraGrid.GridControl.InvalidRowHandle)
                _methodView.FocusedRowHandle = handle;
        }
    }

    private void BeginInlineEdit(PaymentMethodRow row, bool isNew)
    {
        if (_busy || _draft is not null || (isNew ? !_canCreate : !_canEdit))
            return;

        _notice.Text = "";
        if (!isNew && Item(row.Id).Required && row.Active)
        {
            _notice.Text = "This system tender is required for payments. Keep its name and active status.";
            return;
        }
        _original = row.Method;
        _draft = row;
        if (isNew)
        {
            _search.Clear();
            _methodView.ActiveFilter.Clear();
            _rows.Add(row);
            _methodView.FocusedRowHandle = _methodView.GetRowHandle(_rows.Count - 1);
            _methodView.MakeRowVisible(_methodView.FocusedRowHandle);
        }
        _methodView.FocusedColumn = row.IsProtected ? _activeColumn : _nameColumn;
        _methodGrid.Focus();
        _methodView.ShowEditor();
        UpdateActions();
    }

    private void MethodShowingEditor(object? sender, CancelEventArgs e)
    {
        if (_methodView.FocusedRowHandle == DevExpress.XtraGrid.GridControl.AutoFilterRowHandle)
        {
            e.Cancel = _busy || _draft is not null;
            return;
        }

        if (_methodView.FocusedColumn == _deleteColumn)
        {
            e.Cancel = _busy || _draft != null || !_canEdit || !_canDeactivate || !_canViewTransactions || FocusedRow == null;
            return;
        }
        if (_methodView.FocusedColumn == _editColumn || _methodView.FocusedColumn == _historyColumn)
        {
            e.Cancel = _busy || _draft is not null || FocusedRow is null ||
                (_methodView.FocusedColumn == _editColumn ? !_canEdit : !_canViewTransactions);
            return;
        }

        if (!_busy && _draft == null && _canEdit && FocusedRow is { } selected &&
            (_methodView.FocusedColumn == _activeColumn || _methodView.FocusedColumn == _nameColumn))
        {
            if (selected.IsProtected && selected.Active)
            {
                _notice.Text = "This system tender is required for checkout and cannot be renamed or deactivated.";
                e.Cancel = true;
                return;
            }
            _original = selected.Method;
            _draft = selected;
            _notice.Text = "";
            UpdateActions();
        }
        if (_busy || _draft is not { } draft || !ReferenceEquals(draft, FocusedRow))
        {
            e.Cancel = true;
            return;
        }

        var wasInactive = _original?.Status == "Inactive";
        e.Cancel = _methodView.FocusedColumn == _activeColumn
            ? wasInactive ? !_canActivate : draft.IsProtected || !_canDeactivate
            : draft.IsProtected;
    }

    private void CancelEdit()
    {
        _notice.Text = "";
        _methodView.HideEditor();
        if (_draft is { } row)
        {
            if (_original is null)
                _rows.Remove(row);
            else
                row.Restore(_original);
        }
        _draft = null;
        _original = null;
        _methodView.RefreshData();
        UpdateActions();
    }

    private async Task SaveEditAsync(IServiceProvider services)
    {
        if (_draft is not { } row)
            return;

        var mediator = services.GetRequiredService<IMediator>();
        PaymentMethodDto saved;
        try
        {
            if (_original != null && (_original.Name != (row.Name ?? "").Trim() || (_original.Status == "Active" && !row.Active)))
                CheckDefault(Item(row.Id));
            saved = await mediator.Send(new SavePaymentMethodCommand(_original, row.Name ?? "", row.Active));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            if (_original != null) CancelEdit();
            _notice.Text = ex.Message;
            return;
        }
        row.Restore(saved);
        _draft = null;
        _original = null;
        _notice.Text = "";
        _search.Clear();
        _methodView.ActiveFilter.Clear();
        await LoadRowsAsync(mediator, saved.PaymentMethodId);
    }

    private async Task OpenHistoryAsync(IServiceProvider services, Guid methodId, int page)
    {
        var result = await services.GetRequiredService<IMediator>().Send(new ManageMethods(History:new(methodId,"",null,null,"",page)));
        var rows = result.Rows!.Select(t => new PaymentMethodTransaction(t.SourceId,t.Reference,t.Amount,t.Status=="Voided",t.Posted)).ToList();
        _hasMore = result.Count > (page+1)*ListPaymentMethodTransactionsQuery.PageSize;
        if (IsDisposed || Disposing)
            return;

        _historyMethod = methodId;
        _page = page;
        _paymentPage = rows;
        _historyGrid.DataSource = rows.Take(ListPaymentMethodTransactionsQuery.PageSize).Select(payment => new
        {
            payment.OrderNumber,
            payment.Amount,
            Status = payment.IsVoided ? "Voided" : "Recorded",
            RecordedAt = BusinessDateTimeFormatter.Format(payment.RecordedAtUtc),
            payment.PaymentId
        }).ToList();
        _pageLabel.Text = $"Page {page + 1}   •   {result.Count} transactions   •   Rs. {result.Total:N2}";
        _historyPanel.Visible = true;
        _methodGrid.Visible = false;
    }

    private void UpdateActions()
    {
        var listing = _historyMethod is null;
        var editing = _draft is not null;
        _newButton.Enabled = !_busy && listing && !editing && _canCreate;
        _saveButton.Enabled = !_busy && listing && editing;
        _cancelButton.Enabled = !_busy && listing && editing;
        _refreshButton.Enabled = !_busy && listing && !editing;
        _backButton.Enabled = !_busy && !listing;
        _previousButton.Enabled = !_busy && !listing && _page > 0;
        _nextButton.Enabled = !_busy && !listing && _hasMore;
        _idsButton.Visible = _canViewTransactions;
        _idsButton.Enabled = !_busy && listing && !editing;
        _search.Enabled = !_busy && !editing && listing;
        _deleteColumn.Visible = _canEdit && _canDeactivate && _canViewTransactions;
        _editColumn.Visible = _canEdit;
        _historyColumn.Visible = _canViewTransactions;
    }

    private sealed class PaymentMethodRow(PaymentMethodDto? method, int? transactionCount)
    {
        public PaymentMethodDto? Method { get; private set; } = method;
        public Guid Id => Method?.PaymentMethodId ?? Guid.Empty;
        public string Name { get; set; } = method?.Name ?? string.Empty;
        public bool Active { get; set; } = method?.Status != "Inactive";
        public string CreatedAt => Method is { } saved ? BusinessDateTimeFormatter.Format(saved.CreatedAtUtc) : string.Empty;
        public int? TransactionCount { get; } = transactionCount;
        public bool IsProtected => Method is not null &&
            PaymentMethod.RequiredCoreNames.Contains(Method.Name, StringComparer.OrdinalIgnoreCase);

        public void Restore(PaymentMethodDto original)
        {
            Method = original;
            Name = original.Name;
            Active = original.Status == "Active";
        }
    }
}
