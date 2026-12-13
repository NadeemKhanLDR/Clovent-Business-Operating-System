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
    private Guid? _historyMethod;
    private bool _busy;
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
        if (IsDisposed || Disposing)
            return;

        _methodView.BeginDataUpdate();
        try
        {
            _rows.Clear();
            foreach (var result in results)
                _rows.Add(new PaymentMethodRow(result.Method, result.TransactionCount));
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

        _original = row.Method;
        _draft = row;
        if (isNew)
        {
            _methodView.ActiveFilter.Clear();
            _rows.Add(row);
            _methodView.FocusedRowHandle = _methodView.GetRowHandle(_rows.Count - 1);
            _methodView.MakeRowVisible(_methodView.FocusedRowHandle);
        }
        _methodView.FocusedColumn = _nameColumn;
        _methodGrid.Focus();
        _methodView.ShowEditor();
        UpdateActions();
    }

    private void MethodShowingEditor(object? sender, CancelEventArgs e)
    {
        if (_methodView.FocusedColumn == _editColumn || _methodView.FocusedColumn == _historyColumn)
        {
            e.Cancel = _busy || _draft is not null || FocusedRow is null ||
                (_methodView.FocusedColumn == _editColumn ? !_canEdit : !_canViewTransactions);
            return;
        }

        e.Cancel = _busy || _draft is null || !ReferenceEquals(_draft, FocusedRow) || _draft.IsProtected ||
            (_methodView.FocusedColumn == _activeColumn &&
                (_original?.Status == "Inactive" ? !_canActivate : !_canDeactivate));
    }

    private void CancelEdit()
    {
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
        var saved = await mediator.Send(new SavePaymentMethodCommand(_original, row.Name, row.Active));
        var created = _original is null;
        row.Restore(saved);
        _draft = null;
        _original = null;
        try
        {
            await mediator.Send(new RecordActivityCommand("Setup Changes",
                $"{(created ? "Added" : "Updated")} payment method \"{saved.Name}\" ({saved.Status}).",
                _session?.DisplayName ?? "Unknown", Environment.MachineName));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _logger.LogError(ex, "Unable to record activity for a saved payment method");
        }
        await LoadRowsAsync(mediator, saved.PaymentMethodId);
    }

    private async Task OpenHistoryAsync(IServiceProvider services, Guid methodId, int page)
    {
        var rows = await services.GetRequiredService<IMediator>().Send(new ListPaymentMethodTransactionsQuery(methodId, page));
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
        _pageLabel.Text = $"Page {page + 1}";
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
        _nextButton.Enabled = !_busy && !listing && _paymentPage.Count > ListPaymentMethodTransactionsQuery.PageSize;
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
