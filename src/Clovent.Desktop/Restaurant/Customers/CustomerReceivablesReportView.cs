using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Forms.Base.Appearance;
using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Restaurant.Application.Customers.Commands;
using Clovent.Restaurant.Application.Customers.Dtos;
using Clovent.Restaurant.Application.Customers.Queries;
using Clovent.Restaurant.Application.PaymentMethods.Queries;
using Clovent.Restaurant.Application.Shifts.Queries;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Clovent.Desktop.Restaurant.Customers;

/// <summary>
/// Back-office Customer Receivables / Accounts Receivable Aging report view.
/// Shows current customer balances, advance credit, aging distribution,
/// and allows receiving individual or bulk payments and inspecting ledgers.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public sealed partial class CustomerReceivablesReportView : XtraUserControl
{
    private const string FeatureCode = "customerreceivables";

    private readonly IServiceScope? _scope;
    private readonly ScreenOperationGate _gate = new();
    private readonly IMediator? _mediator;
    private readonly IFeatureAuthorizationPolicy? _featurePolicy;
    private readonly ICurrentSession? _currentSession;
    private readonly CancellationTokenSource _disposeCts = new();

    private bool _isLoading;
    private bool _disposed;
    private bool _loaded;
    private readonly bool _collectionsOnly;
    private RecordCustomerPaymentCommand? _pendingCollection;

    private bool IsUnavailable => _disposed || IsDisposed || Disposing || _disposeCts.IsCancellationRequested;

    /// <summary>Builds the report view and starts its DI scope.</summary>
    public CustomerReceivablesReportView(IServiceScopeFactory scopeFactory, ICurrentSession currentSession)
        : this(scopeFactory, currentSession, false) { }

    internal CustomerReceivablesReportView(IServiceScopeFactory scopeFactory, ICurrentSession currentSession, bool collectionsOnly)
    {
        _collectionsOnly = collectionsOnly;
        _scope = scopeFactory.CreateScope();
        _mediator = new SerializedMediator(_scope.ServiceProvider.GetRequiredService<IMediator>(), _gate);
        _featurePolicy = new SerializedFeatureAuthorizationPolicy(_scope.ServiceProvider.GetRequiredService<IFeatureAuthorizationPolicy>(), _gate);
        _currentSession = currentSession;

        AppearanceManager.Changed += AppearanceManager_Changed;

        InitializeComponent();
    }

    /// <summary>Design-time only constructor.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [Obsolete("Designer only", true)]
    public CustomerReceivablesReportView()
    {
        InitializeComponent();
    }

    private void AppearanceManager_Changed(object? sender, EventArgs e)
    {
        if (IsUnavailable) return;
        AppearanceManager.Apply(this, "Restaurant", nameof(CustomerReceivablesReportView));
    }

    private async void CustomerReceivablesReportView_Load(object? sender, EventArgs e)
    {
        if (DesignModeHelper.IsInDesignMode || _mediator == null || IsUnavailable || _loaded) return;
        _loaded = true;
        if (_collectionsOnly)
        {
            _totalReceivablesLabel.Visible = _totalAdvancesLabel.Visible = false;
            _totalOverLimitLabel.Visible = _accountsWithBalanceLabel.Visible = false;
        }

        ScaleLayoutAtRuntime();
        DpiChangedAfterParent += (_, _) =>
        {
            if (!IsUnavailable) ScaleLayoutAtRuntime();
        };

        AppearanceManager.Apply(this, "Restaurant", nameof(CustomerReceivablesReportView));

        _btnReceivePayment.Click += async (_, _) => await ReceivePaymentSelectedAsync();
        _btnBulkReceive.Click += async (_, _) => await OpenBulkReceiveDialogAsync();
        _btnLedger.Click += async (_, _) => await ViewLedgerSelectedAsync();
        _btnStatement.Click += async (_, _) => await PrintStatementSelectedAsync();

        await ApplyPermissionsAsync();
        if (IsUnavailable) return;
        await RefreshReportAsync();
    }

    private async Task ApplyPermissionsAsync()
    {
        if (_featurePolicy == null || _currentSession?.UserId is not { } userId)
        {
            _btnReceivePayment.Enabled = false;
            _btnBulkReceive.Enabled = false;
            _btnBulkReceive.Visible = false;
            _btnLedger.Enabled = false;
            _btnStatement.Enabled = false;
            _previewButton.Enabled = false;
            _printButton.Enabled = false;
            _exportPdfButton.Enabled = false;
            _exportExcelButton.Enabled = false;
            return;
        }

        try
        {
            var ct = _disposeCts.Token;
            var canViewReceivables = !_collectionsOnly && await _featurePolicy.CanUseFeatureAsync(userId, "customerreceivables.view", ct);
            var canCollect = await _featurePolicy.CanUseFeatureAsync(userId, "pos.collect", ct) || canViewReceivables;
            var canExport = !_collectionsOnly && await _featurePolicy.CanUseFeatureAsync(userId, "customerreceivables.export", ct);
            var canViewLedger = !_collectionsOnly && await _featurePolicy.CanUseFeatureAsync(userId, "customers.viewledger", ct) || canViewReceivables;
            if (IsUnavailable) return;

            _btnReceivePayment.Enabled = canCollect;
            _btnReceivePayment.Visible = canCollect;
            _btnBulkReceive.Enabled = canViewReceivables && canExport;
            _btnBulkReceive.Visible = canViewReceivables && canExport;
            _btnLedger.Enabled = canViewLedger;
            _btnLedger.Visible = canViewLedger;
            _btnStatement.Enabled = canViewLedger;
            _btnStatement.Visible = canViewLedger;
            _previewButton.Enabled = canExport;
            _previewButton.Visible = canExport;
            _printButton.Enabled = canExport;
            _printButton.Visible = canExport;
            _exportPdfButton.Enabled = canExport;
            _exportPdfButton.Visible = canExport;
            _exportExcelButton.Enabled = canExport;
            _exportExcelButton.Visible = canExport;
        }
        catch (OperationCanceledException) when (IsUnavailable) { }
        catch (ObjectDisposedException) when (IsUnavailable) { }
    }

    /// <inheritdoc/>
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ScaleLayoutAtRuntime();
    }

    private async void RefreshReport()
    {
        await RefreshReportAsync();
    }

    internal Task RefreshBusinessClockAsync() => RefreshReportAsync();

    private async Task RefreshReportAsync()
    {
        if (_mediator == null || _isLoading || IsUnavailable) return;

        _isLoading = true;
        _refreshButton.Enabled = false;
        Cursor = Cursors.WaitCursor;

        try
        {
            var ct = _disposeCts.Token;
            await CurrencyDisplayLoader.ConfigureAsync(_mediator);
            if (IsUnavailable) return;

            var asOfDate = _asOfDateEdit.EditValue is DateTime dt
                ? DateRange.Day(dt).EndOfToUtcInclusive
                : DateTimeOffset.UtcNow;

            var filter = _filterCombo.SelectedIndex switch
            {
                1 => CustomerReceivablesFilter.HasBalanceOnly,
                2 => CustomerReceivablesFilter.OverLimitOnly,
                3 => CustomerReceivablesFilter.AdvanceOnly,
                _ => CustomerReceivablesFilter.All
            };

            var searchText = string.IsNullOrWhiteSpace(_searchEdit.Text) ? null : _searchEdit.Text.Trim();

            var query = new GetCustomerReceivablesReportQuery(asOfDate, filter, searchText);
            var report = await _mediator.Send(query, ct);
            if (report is null || IsUnavailable) return;

            _totalReceivablesLabel.Text = CurrencyDisplay.Format(report.TotalReceivables);
            _totalAdvancesLabel.Text = CurrencyDisplay.Format(report.TotalAdvances);
            _totalOverLimitLabel.Text = CurrencyDisplay.Format(report.TotalOverCreditLimit);
            _accountsWithBalanceLabel.Text = report.ActiveAccountsWithBalanceCount.ToString();

            _grid.DataSource = report.Rows;
            _gridView.Columns["LastTransactionDate"].MinWidth = LogicalToDeviceUnits(185);
        }
        catch (OperationCanceledException) when (IsUnavailable) { }
        catch (ObjectDisposedException) when (IsUnavailable) { }
        catch (Exception ex)
        {
            if (!IsUnavailable)
            {
                XtraMessageBox.Show(this, $"Failed to load receivables report: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        finally
        {
            _isLoading = false;
            if (!IsUnavailable)
            {
                _refreshButton.Enabled = true;
                Cursor = Cursors.Default;
            }
        }
    }

    private CustomerReceivableRowDto? GetFocusedRow() =>
        _gridView.GetFocusedRow() as CustomerReceivableRowDto;

    private async Task ReceivePaymentSelectedAsync()
    {
        if (_mediator == null || IsUnavailable) return;
        if (_featurePolicy == null || _currentSession?.UserId is not { } userId ||
            (!await _featurePolicy.CanUseFeatureAsync(userId, "pos.collect", _disposeCts.Token) &&
             !await _featurePolicy.CanUseFeatureAsync(userId, "customerreceivables.view", _disposeCts.Token)))
        {
            if (!IsUnavailable)
                XtraMessageBox.Show(this, "You do not have permission to record customer payments.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (IsUnavailable) return;
        var row = GetFocusedRow();
        if (_pendingCollection is not null)
        {
            if (XtraMessageBox.Show(this, "Retry the previous collection using the original payment details?",
                    "Retry Collection", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                await SubmitPendingCollectionAsync();
            return;
        }
        if (row == null)
        {
            XtraMessageBox.Show(this, "Select a customer from the grid first.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var customer = await _mediator.Send(new GetCustomerByIdQuery(row.CustomerId));
        if (customer == null) return;

        var paymentMethods = await _mediator.Send(new ListPaymentMethodsQuery());
        var activeMethodNames = paymentMethods
            .Where(m => m.Status == "Active" && CustomerCollectionTender.IsReceivable(m.Name))
            .Select(m => m.Name)
            .ToList();

        if (activeMethodNames.Count == 0)
        {
            XtraMessageBox.Show(this, "No active payment methods configured.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var form = new CustomerPaymentForm(customer, activeMethodNames);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            var shift = _currentSession?.UserId is { } cashierId
                ? await _mediator.Send(new GetActiveShiftQuery(CashierId: cashierId))
                : null;
            if (shift is null && string.Equals(form.PaymentMethod, "Cash", StringComparison.OrdinalIgnoreCase))
            {
                XtraMessageBox.Show(this, "Open your POS shift before receiving cash.", "Active Shift Required",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _pendingCollection = new RecordCustomerPaymentCommand(customer.CustomerId, form.Amount,
                form.PaymentMethod, form.Reference, form.Notes, shift?.ShiftId, Guid.NewGuid());
            await SubmitPendingCollectionAsync();
        }
    }

    private async Task SubmitPendingCollectionAsync()
    {
        if (_pendingCollection is not { } request || _scope is null || !_btnReceivePayment.Enabled || IsUnavailable)
            return;

        _btnReceivePayment.Enabled = false;
        try
        {
            await using var attemptScope = _scope.ServiceProvider.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
            var result = await attemptScope.ServiceProvider.GetRequiredService<IMediator>().Send(request, _disposeCts.Token);
            _pendingCollection = null;
            if (IsUnavailable) return;
            XtraMessageBox.Show(this,
                $"Received {CurrencyDisplay.FormatPlain(result.PaymentReceived)}. Outstanding: {CurrencyDisplay.FormatPlain(result.OutstandingAfter)}.",
                "Payment Recorded", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await RefreshReportAsync();
        }
        catch (OperationCanceledException) when (IsUnavailable) { }
        catch (ObjectDisposedException) when (IsUnavailable) { }
        catch (Exception ex)
        {
            if (!IsUnavailable)
            {
                XtraMessageBox.Show(this, $"Collection could not be confirmed. Select Receive Payment to retry the same collection.\n\n{ex.Message}",
                    "Collection Pending", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        finally
        {
            if (!IsUnavailable)
            {
                _btnReceivePayment.Enabled = true;
            }
        }
    }

    private async Task OpenBulkReceiveDialogAsync()
    {
        if (_collectionsOnly || IsUnavailable) return;
        if (_mediator == null || IsUnavailable) return;
        if (_featurePolicy == null || _currentSession?.UserId is not { } userId ||
            !await _featurePolicy.CanUseFeatureAsync(userId, "customerreceivables.view", _disposeCts.Token) ||
            !await _featurePolicy.CanUseFeatureAsync(userId, "customerreceivables.export", _disposeCts.Token))
        {
            if (!IsUnavailable)
                XtraMessageBox.Show(this, "You do not have permission to perform bulk customer collections.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (IsUnavailable) return;
        var focusedRow = GetFocusedRow();
        using var bulkDialog = new BulkCustomerPaymentForm(_mediator, focusedRow?.CustomerId, _currentSession?.UserId,
            _scope?.ServiceProvider.GetRequiredService<IServiceScopeFactory>());
        if (bulkDialog.ShowDialog(this) == DialogResult.OK)
        {
            await RefreshReportAsync();
        }
    }

    private async Task ViewLedgerSelectedAsync()
    {
        if (_collectionsOnly || IsUnavailable) return;
        if (_mediator == null || IsUnavailable) return;
        var row = GetFocusedRow();
        if (row == null)
        {
            XtraMessageBox.Show(this, "Select a customer from the grid first.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var customer = await _mediator.Send(new GetCustomerByIdQuery(row.CustomerId), _disposeCts.Token);
            if (IsUnavailable || customer == null) return;
            using var ledgerDialog = new CustomerLedgerDialog(_mediator, customer);
            ledgerDialog.ShowDialog(this);
            if (!IsUnavailable) await RefreshReportAsync();
        }
        catch (OperationCanceledException) when (IsUnavailable) { }
        catch (ObjectDisposedException) when (IsUnavailable) { }
    }

    private async Task PrintStatementSelectedAsync()
    {
        if (_collectionsOnly || IsUnavailable) return;
        if (_mediator == null || IsUnavailable) return;
        var row = GetFocusedRow();
        if (row == null)
        {
            XtraMessageBox.Show(this, "Select a customer from the grid first.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var customer = await _mediator.Send(new GetCustomerByIdQuery(row.CustomerId), _disposeCts.Token);
            if (IsUnavailable || customer == null) return;
            using var ledgerDialog = new CustomerLedgerDialog(_mediator, customer);
            ledgerDialog.ShowDialog(this);
            if (!IsUnavailable) await RefreshReportAsync();
        }
        catch (OperationCanceledException) when (IsUnavailable) { }
        catch (ObjectDisposedException) when (IsUnavailable) { }
    }

    private async void GridView_DoubleClick(object? sender, EventArgs e)
    {
        await ViewLedgerSelectedAsync();
    }

    private static readonly string[] MoneyColumns =
    [
        "CreditLimit", "Receivable", "Advance", "CurrentBalance", "AvailableCredit",
        "CurrentBucket", "Days1To7Bucket", "Days8To15Bucket",
        "Days16To30Bucket", "Days31To60Bucket", "Days60PlusBucket"
    ];

    private static readonly string[] AgingBucketColumns =
    [
        "CurrentBucket", "Days1To7Bucket", "Days8To15Bucket",
        "Days16To30Bucket", "Days31To60Bucket", "Days60PlusBucket"
    ];

    private void GridView_CustomColumnDisplayText(object sender, DevExpress.XtraGrid.Views.Base.CustomColumnDisplayTextEventArgs e)
    {
        if (e.Value != null && e.Value != DBNull.Value)
        {
            if (MoneyColumns.Contains(e.Column.FieldName))
            {
                try
                {
                    var val = Convert.ToDecimal(e.Value);
                    if (val == 0 && AgingBucketColumns.Contains(e.Column.FieldName))
                    {
                        e.DisplayText = "-";
                    }
                    else
                    {
                        e.DisplayText = CurrencyDisplay.FormatPlain(val);
                    }
                }
                catch { }
            }
            else if (e.Column.FieldName == "LastTransactionDate" && e.Value is DateTimeOffset dt)
            {
                e.DisplayText = DateTimeDisplay.Format(dt);
            }
        }
    }

    private void GridView_RowStyle(object sender, RowStyleEventArgs e)
    {
        if (_gridView.GetRow(e.RowHandle) is CustomerReceivableRowDto row)
        {
            if (row.IsOverCreditLimit)
            {
                e.Appearance.BackColor = Color.FromArgb(254, 242, 242); // Soft red background
                e.Appearance.ForeColor = Color.FromArgb(185, 28, 28);   // Dark red text
                e.Appearance.Options.UseBackColor = true;
                e.Appearance.Options.UseForeColor = true;
            }
        }
    }

    private void GridView_CustomDrawEmptyForeground(object? sender, DevExpress.XtraGrid.Views.Base.CustomDrawEventArgs e)
    {
        if (_gridView.RowCount > 0) return;
        e.Handled = true;
        using var font = new Font("Segoe UI", 10F);
        TextRenderer.DrawText(e.Graphics, "No customer receivables found matching criteria.", font, e.Bounds, Color.Gray,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void PreviewButton_Click(object? sender, EventArgs e)
    {
        var asOfText = _asOfDateEdit.EditValue is DateTime dt
            ? BusinessDateFormatter.Format(DateOnly.FromDateTime(dt))
            : BusinessDateFormatter.Format(BusinessDateTimeService.Instance.Today);
        GridReportingPrintService.ShowPreview(_grid, "CUSTOMER RECEIVABLES / A/R AGING", $"As of Date: {asOfText}", this);
    }

    private void PrintButton_Click(object? sender, EventArgs e)
    {
        var asOfText = _asOfDateEdit.EditValue is DateTime dt
            ? BusinessDateFormatter.Format(DateOnly.FromDateTime(dt))
            : BusinessDateFormatter.Format(BusinessDateTimeService.Instance.Today);
        GridReportingPrintService.Print(_grid, "CUSTOMER RECEIVABLES / A/R AGING", $"As of Date: {asOfText}", this);
    }

    private void ExportPdfButton_Click(object? sender, EventArgs e)
    {
        var asOfText = _asOfDateEdit.EditValue is DateTime dt
            ? BusinessDateFormatter.Format(DateOnly.FromDateTime(dt))
            : BusinessDateFormatter.Format(BusinessDateTimeService.Instance.Today);
        GridReportingPrintService.ExportToPdf(_grid, "CUSTOMER RECEIVABLES / A/R AGING", $"As of Date: {asOfText}", this);
    }

    private void ExportExcelButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new SaveFileDialog { Filter = "Excel files (*.xlsx)|*.xlsx", FileName = "CustomerReceivablesAging.xlsx" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _grid.ExportToXlsx(dialog.FileName, new DevExpress.XtraPrinting.XlsxExportOptionsEx
            {
                ExportType = DevExpress.Export.ExportType.WYSIWYG,
                TextExportMode = DevExpress.XtraPrinting.TextExportMode.Text
            });
            XtraMessageBox.Show(this, "Customer Receivables report exported to Excel successfully.", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing && !_disposed)
        {
            _disposed = true;
            try { _disposeCts.Cancel(); } catch (ObjectDisposedException) { }
            AppearanceManager.Changed -= AppearanceManager_Changed;
            components?.Dispose();
            _scope?.Dispose();
            _gate.Dispose();
            _disposeCts.Dispose();
        }

        base.Dispose(disposing);
    }
}
