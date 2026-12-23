using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Sessions;
using Clovent.Restaurant.Application.ActivityLogs.Commands;
using Clovent.Restaurant.Orders;
using System.Text.Json;
using Clovent.Identity.Application.Authorization;
using Clovent.Restaurant.Application.Orders.Dtos;
using Clovent.Restaurant.Application.Orders.Queries;
using Clovent.Restaurant.Application.Refunds.Queries;
using Clovent.Restaurant.Application.Tables.Queries;
using DevExpress.XtraEditors;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Windows.Forms;

namespace Clovent.Desktop.Restaurant.Orders;

/// <summary>
/// Order History screen: looks up orders that have already closed
/// (Completed/Cancelled/Voided) and opens the existing
/// <see cref="PaymentHistoryDialog"/> against one of them.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why this screen exists.</b> Every route into
/// <see cref="PaymentHistoryDialog"/> ran through
/// <see cref="RestaurantPosForm"/>, whose only way of loading an existing
/// order is <c>GetOpenOrHeldOrderByTableQuery</c> - Open and Held only.
/// Running Orders lists open orders and Held Orders lists held ones, so once
/// an order closed, its payments became unreachable: a payment recorded in
/// error on a completed or cancelled bill could never be voided, however
/// plainly wrong it was. Orders ORD-35, ORD-4 and ORD-2 are all in exactly
/// that state.
/// </para>
/// <para>
/// <b>What it deliberately does not do.</b> It is a lookup, not a second POS.
/// It cannot reopen, re-complete, edit or re-price an order, and it issues no
/// inventory movement - the only thing it can change is a payment, through
/// <c>VoidPaymentCommand</c>, which the dialog it opens already owns. That
/// restraint is not incidental: re-completing a historical order would issue
/// its stock a second time (those orders' inventory transactions predate
/// reference stamping, so the idempotency check in
/// <c>CompleteOrderCommandHandler</c> cannot see them) and would then fail on
/// <c>AssignDailySalesNumber</c>, leaving the order stuck. There is
/// intentionally no code path here that could start that sequence.
/// </para>
/// </remarks>
[System.ComponentModel.DesignerCategory("Code")]
public sealed partial class OrderHistoryView : XtraUserControl
{
    private const string FeatureCode = "pos";

    private readonly IServiceScope _scope;
    private readonly ScreenOperationGate _gate = new();
    private readonly IMediator _mediator;
    private readonly IFeatureAuthorizationPolicy _featurePolicy;
    private readonly ICurrentSession _currentSession;
    private readonly ILogger<OrderHistoryView> _logger;
    private Dictionary<Guid, string> _tableCodesById = [];

    /// <summary>Design-time-only constructor for the Visual Studio WinForms Designer - never used at runtime.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [Obsolete("Designer only", true)]
    public OrderHistoryView()
    {
        _scope = null!;
        _mediator = null!;
        _featurePolicy = null!;
        _currentSession = null!;
        _logger = null!;

        InitializeComponent();
    }

    /// <summary>Builds the screen and starts its own DI scope for the Scoped services it needs, matching <see cref="RunningOrdersView"/>.</summary>
    public OrderHistoryView(IServiceScopeFactory scopeFactory, ICurrentSession currentSession, ILogger<OrderHistoryView> logger) : base()
    {
        InitializeComponent();

        if (DesignModeHelper.IsInDesignMode)
        {
            _scope = null!;
            _mediator = null!;
            _featurePolicy = null!;
            _currentSession = null!;
            _logger = null!;
            return;
        }

        _scope = scopeFactory.CreateScope();
        _mediator = new SerializedMediator(_scope.ServiceProvider.GetRequiredService<IMediator>(), _gate);
        _featurePolicy = new SerializedFeatureAuthorizationPolicy(_scope.ServiceProvider.GetRequiredService<IFeatureAuthorizationPolicy>(), _gate);
        _currentSession = currentSession;
        _logger = logger;

        _listView.GridView.CustomColumnDisplayText += GridView_CustomColumnDisplayText;
    }

    private void GridView_CustomColumnDisplayText(object? sender, DevExpress.XtraGrid.Views.Base.CustomColumnDisplayTextEventArgs e)
    {
        if (e.Column.FieldName is "GrandTotal" or "PaidTotal" or "Balance" && e.Value != null && e.Value != DBNull.Value)
        {
            try
            {
                var val = Convert.ToDecimal(e.Value);
                e.DisplayText = CurrencyDisplay.FormatPlain(val);
            }
            catch
            {
                // Fallback
            }
        }
        else if (e.Column.FieldName is "CreatedAtUtc" or "UpdatedAtUtc" && e.Value is DateTimeOffset dt)
        {
            e.DisplayText = DateTimeDisplay.Format(dt);
        }
    }

    private async void OrderHistoryView_Load(object? sender, EventArgs e)
    {
        if (DesignModeHelper.IsInDesignMode)
            return;
        await _listView.RefreshAsync();
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
            _scope.Dispose();
            _gate.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <remarks>
    /// Totals come from <c>GetOrderSummaryQuery</c> - the same figures the POS
    /// and the receipt show, rather than a second arithmetic - which costs one
    /// query per listed order. That is fine at the current scale and keeps this
    /// screen free of its own totals logic; if closed-order history grows large
    /// enough for the load to be felt, the fix is a projection query in the
    /// Application layer, not a private calculation here.
    /// </remarks>
    private async Task<IReadOnlyList<ClosedOrderRow>> LoadItemsAsync(CancellationToken cancellationToken)
    {
        var tables = await _mediator.Send(new ListAllTablesQuery(), cancellationToken);
        _tableCodesById = tables.ToDictionary(t => t.TableId, t => t.Code);

        var orders = await _mediator.Send(new ListAllOrdersQuery(), cancellationToken);
        var closed = orders.Where(o => OrderHistoryRules.IsClosed(o.Status)).OrderByDescending(o => o.UpdatedAtUtc).ToList();

        var rows = new List<ClosedOrderRow>(closed.Count);
        foreach (var order in closed)
        {
            var totals = await _mediator.Send(new GetOrderSummaryQuery(order.OrderId), cancellationToken);
            rows.Add(ToRow(order, totals.GrandTotal, totals.PaidTotal, totals.Balance));
        }

        return rows;
    }

    private ClosedOrderRow ToRow(OrderDto order, decimal grandTotal, decimal paidTotal, decimal balance) => new(
        order.OrderId,
        order.OrderNumber,
        order.DailySalesNumber,
        order.Status,
        order.OrderType,
        order.TableId is { } tableId ? _tableCodesById.GetValueOrDefault(tableId, "-") : "-",
        grandTotal,
        paidTotal,
        balance,
        order.PaymentIds.Count,
        order.CreatedAtUtc,
        order.UpdatedAtUtc);

    /// <summary>
    /// Opens <see cref="RefundOrderDialog"/> allowing the cashier/manager to process
    /// a full or partial refund against the selected completed order.
    /// </summary>
    private async Task ShowRefundDialogAsync(ClosedOrderRow row)
    {
        if (row.Status != "Completed")
        {
            XtraMessageBox.Show(this, "Only completed financial orders can be refunded.", "Refund Not Allowed", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var cashierId = _currentSession.UserId ?? Guid.Empty;
        var cashierName = _currentSession.DisplayName ?? "Cashier";
        Guid? branchId = null;
        Guid? terminalId = null;
        Guid? shiftId = null;

        try
        {
            var termResService = _scope.ServiceProvider.GetService<Clovent.Desktop.Restaurant.Services.ITerminalResolutionService>();
            if (termResService != null)
            {
                var termRes = await termResService.ResolveCurrentTerminalAsync();
                if (termRes.IsConfigured)
                {
                    terminalId = termRes.TerminalId;
                    branchId = termRes.BranchId;
                }
            }

            var activeShift = await _mediator.Send(new Clovent.Restaurant.Application.Shifts.Queries.GetActiveShiftQuery(
                terminalId,
                cashierId != Guid.Empty ? cashierId : null));
            if (activeShift != null)
            {
                shiftId = activeShift.ShiftId;
                terminalId ??= activeShift.TerminalId;
                branchId ??= activeShift.BranchId;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to resolve active terminal/shift context for refund dialog.");
        }

        var managerAuthService = _scope.ServiceProvider.GetService<Clovent.Desktop.Authorization.IManagerAuthorizationService>();

        using var dialog = new RefundOrderDialog(
            _mediator,
            _logger,
            row.OrderId,
            row.OrderNumber,
            cashierId,
            cashierName,
            branchId,
            shiftId,
            terminalId,
            managerAuthService,
            _currentSession.UserName);

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            await _listView.RefreshAsync();
        }
    }

    /// <summary>
    /// Displays the formatted refund credit note / receipt preview for any
    /// refunds processed against the selected completed order.
    /// </summary>
    private async Task ShowRefundReceiptsAsync(ClosedOrderRow row)
    {
        var refunds = await _mediator.Send(new ListRefundsByOrderQuery(row.OrderId));
        if (refunds.Count == 0)
        {
            XtraMessageBox.Show(this, $"No refunds have been processed for order {row.OrderNumber}.", "Refund Receipts", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var latestRefund = refunds.OrderByDescending(r => r.RefundedAtUtc).First();
        var creditNoteText = ReceiptFormatter.FormatRefundCreditNote(latestRefund, row.OrderNumber);
        using var preview = new ReceiptPreviewForm(creditNoteText);
        preview.ShowDialog(this);
    }

    /// <summary>
    /// Opens the existing <see cref="PaymentHistoryDialog"/> for the selected
    /// closed order - the same dialog, the same <c>VoidPaymentCommand</c> and
    /// the same "Refund" activity log entry the POS route already uses. No
    /// payment logic is duplicated here.
    /// </summary>
    private async Task ShowPaymentHistoryAsync(ClosedOrderRow row)
    {
        using var dialog = new PaymentHistoryDialog(_mediator, _logger, row.OrderId, _currentSession.DisplayName ?? "Unknown");
        dialog.ShowDialog(this);

        // A void changes this screen's Paid/Balance columns, so re-read after
        // the dialog closes. The order's own status is untouched by voiding a
        // payment and is re-read here only because the whole row is.
        await _listView.RefreshAsync();
    }

    private async Task ShowInvoiceAsync(ClosedOrderRow row)
    {
        if (row.Status != "Completed" || _currentSession.UserId is null) return;
        var order = await _mediator.Send(new GetOrderByIdQuery(row.OrderId));
        var invoice = ReadInvoice(order.ReceiptSnapshotJson, row.OrderId, row.OrderNumber, row.GrandTotal);
        if (order.Status != "Completed" || invoice is null)
        {
            XtraMessageBox.Show(this, "The saved invoice is missing, incomplete or differs from the selected sale. Please check the original records.", "Invoice unavailable");
            return;
        }

        using var preview = ReceiptPreviewForm.ForInvoice(invoice.OrderNumber, ReceiptFormatter.FormatFromSnapshot(invoice));
        preview.ShowDialog(this);
        await _mediator.Send(new RecordActivityCommand("Invoice Preview", invoice.OrderNumber,
            _currentSession.DisplayName ?? "Unknown", Environment.MachineName));
    }

    internal static ReceiptSnapshot? ReadInvoice(string? json, Guid id, string number, decimal total)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var sale = JsonSerializer.Deserialize<ReceiptSnapshot>(json);
            return sale != null && sale.OrderId == id && sale.OrderNumber == number && sale.GrandTotal == total
                && sale.Items?.All(x => x != null) == true && sale.Payments?.All(x => x != null) == true
                && sale.IsValid(out _) ? sale : null;
        }
        catch (JsonException) { return null; }
    }

    private Task<bool> CanUseFeatureAsync(string operation) =>
        _currentSession.UserId is { } userId
            ? _featurePolicy.CanUseFeatureAsync(userId, $"{FeatureCode}.{operation}")
            : Task.FromResult(false);

    /// <summary>One closed order as listed by this screen.</summary>
    private sealed record ClosedOrderRow(
        Guid OrderId,
        string OrderNumber,
        int? DailySalesNumber,
        string Status,
        string OrderType,
        string TableCode,
        decimal GrandTotal,
        decimal PaidTotal,
        decimal Balance,
        int PaymentCount,
        DateTimeOffset CreatedAtUtc,
        DateTimeOffset UpdatedAtUtc);
}
