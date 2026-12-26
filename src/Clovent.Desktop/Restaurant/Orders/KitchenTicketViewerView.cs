using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Restaurant.Application.KitchenTickets.Dtos;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.Application.KitchenTickets.Queries;
using Clovent.Restaurant.Application.OrderLines.Queries;
using Clovent.Restaurant.Application.Orders.Queries;
using Clovent.Restaurant.Application.Tables.Queries;
using Clovent.Restaurant.Application;
using DevExpress.XtraEditors;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Clovent.Desktop.Restaurant.Orders;

/// <summary>
/// Kitchen Ticket Viewer: every ticket not yet served or cancelled, with
/// Start/Mark Ready/Serve/Cancel actions - the kitchen-facing counterpart to
/// <see cref="RunningOrdersView"/>'s front-of-house overview.
/// Feature-gated per <c>kitchentickets.{operation}</c>.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public sealed partial class KitchenTicketViewerView : XtraUserControl
{
    private const string FeatureCode = "kitchentickets";

    private readonly IServiceScope _scope;
    private readonly ScreenOperationGate _gate = new();
    private readonly IMediator _mediator;
    private readonly IFeatureAuthorizationPolicy _featurePolicy;
    private readonly ICurrentSession _currentSession;
    /// <summary>Design-time-only constructor for the Visual Studio WinForms Designer - never used at runtime.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [Obsolete("Designer only", true)]
    public KitchenTicketViewerView()
    {
        _scope = null!;
        _mediator = null!;
        _featurePolicy = null!;
        _currentSession = null!;

        InitializeComponent();
    }

    /// <summary>Builds the screen and starts its own DI scope for the Scoped services it needs.</summary>
    public KitchenTicketViewerView(IServiceScopeFactory scopeFactory, ICurrentSession currentSession) : base()
    {
        InitializeComponent();

        if (Clovent.Desktop.Forms.Base.DesignModeHelper.IsInDesignMode)
        {
            _scope = null!;
            _mediator = null!;
            _featurePolicy = null!;
            _currentSession = null!;
            return;
        }

        _scope = scopeFactory.CreateScope();
        _mediator = new SerializedMediator(_scope.ServiceProvider.GetRequiredService<IMediator>(), _gate);
        _featurePolicy = new SerializedFeatureAuthorizationPolicy(_scope.ServiceProvider.GetRequiredService<IFeatureAuthorizationPolicy>(), _gate);
        _currentSession = currentSession;
    }
    private async void KitchenTicketViewerView_Load(object? sender, EventArgs e)
    {
        if (Clovent.Desktop.Forms.Base.DesignModeHelper.IsInDesignMode)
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

    private async Task<IReadOnlyList<KitchenTicketRow>> LoadItemsAsync(CancellationToken cancellationToken)
    {
        var tickets = await _mediator.Send(new ListActiveKitchenTicketsQuery(), cancellationToken);
        return await BuildRowsAsync(_mediator, tickets, cancellationToken);
    }

    /// <summary>
    /// Maps each ticket to its grid row. A ticket whose order no longer
    /// exists (confirmed live data: one stale ticket from an earlier
    /// database reset) must not take the whole screen down. It is shown as
    /// "order unavailable" - visibly broken, never silently fabricated or
    /// hidden - so the kitchen can still see and Cancel it.
    /// </summary>
    internal static async Task<List<KitchenTicketRow>> BuildRowsAsync(
        IMediator mediator,
        IReadOnlyCollection<KitchenTicketDto> tickets,
        CancellationToken cancellationToken)
    {
        Dictionary<Guid, string> tableCodes = [];
        try
        {
            var tables = await mediator.Send(new ListAllTablesQuery(), cancellationToken);
            tableCodes = tables.ToDictionary(t => t.TableId, t => t.Code);
        }
        catch (NotSupportedException)
        {
            // Minimal test mediator fakes may not handle ListAllTablesQuery
        }

        var rows = new List<KitchenTicketRow>();

        foreach (var ticket in tickets)
        {
            var displayTicket = ticket;
            string orderNumber;
            string orderType = "-";
            string tableCode = "-";
            string notesSummary = "-";
            try
            {
                var order = await mediator.Send(new GetOrderByIdQuery(ticket.OrderId), cancellationToken);
                orderNumber = order.OrderNumber;
                orderType = order.OrderType;
                tableCode = order.TableId is { } tid ? tableCodes.GetValueOrDefault(tid, "-") : "-";

                var noteParts = new List<string>();
                if (!string.IsNullOrWhiteSpace(order.Notes))
                {
                    noteParts.Add(order.Notes.Trim());
                }

                try
                {
                    var lines = await mediator.Send(new ListOrderLinesByOrderQuery(ticket.OrderId), cancellationToken);
                    displayTicket = ExcludeVoidedLines(ticket, lines);
                    var ticketLineSet = displayTicket.OrderLineIds.ToHashSet();
                    var lineNotes = lines
                        .Where(l => ticketLineSet.Contains(l.OrderLineId) && !l.IsVoided && !string.IsNullOrWhiteSpace(l.Notes))
                        .Select(l => l.Notes!.Trim())
                        .Distinct();
                    noteParts.AddRange(lineNotes);
                }
                catch (NotSupportedException)
                {
                    // Minimal test mediator fakes may not handle ListOrderLinesByOrderQuery
                }

                if (noteParts.Count > 0)
                {
                    notesSummary = string.Join(" | ", noteParts);
                }
            }
            catch (NotFoundException)
            {
                orderNumber = "(order unavailable)";
            }

            rows.Add(ToRow(displayTicket, orderNumber, orderType, tableCode, notesSummary));
        }

        return rows;
    }

    private static KitchenTicketRow ToRow(
        KitchenTicketDto ticket,
        string orderNumber,
        string orderType,
        string tableCode,
        string notesSummary)
    {
        var elapsedMinutes = (int)Math.Max(0, (DateTimeOffset.UtcNow - ticket.CreatedAtUtc).TotalMinutes);
        var waitDisplay = elapsedMinutes >= 20 ? $"{elapsedMinutes}m (DELAYED)" : $"{elapsedMinutes}m";

        return new KitchenTicketRow(
            ticket.KitchenTicketId,
            orderNumber,
            orderType,
            tableCode,
            ticket.OrderLineIds.Count,
            notesSummary,
            ticket.Status,
            waitDisplay,
            ticket.CreatedAtUtc,
            ticket.StartedAtUtc,
            ticket.ReadyAtUtc);
    }

    internal static KitchenTicketDto ExcludeVoidedLines(KitchenTicketDto ticket, IEnumerable<OrderLineDto> lines)
    {
        var voided = lines.Where(l => l.IsVoided && l.OrderId == ticket.OrderId)
            .Select(l => l.OrderLineId).ToHashSet();
        return ticket with { OrderLineIds = [.. ticket.OrderLineIds.Where(id => !voided.Contains(id))] };
    }

    private Task<bool> CanUseFeatureAsync(string operation) =>
        _currentSession.UserId is { } userId
            ? _featurePolicy.CanUseFeatureAsync(userId, $"{FeatureCode}.{operation}")
            : Task.FromResult(false);

    internal sealed record KitchenTicketRow(
        Guid KitchenTicketId,
        string OrderNumber,
        string OrderType,
        string TableCode,
        int LineCount,
        string NotesSummary,
        string Status,
        string WaitDisplay,
        DateTimeOffset CreatedAtUtc,
        DateTimeOffset? StartedAtUtc,
        DateTimeOffset? ReadyAtUtc)
    {
        public string CreatedAtDisplay => DateTimeDisplay.Format(CreatedAtUtc);
        public string StartedAtDisplay => StartedAtUtc.HasValue ? DateTimeDisplay.Format(StartedAtUtc) : "-";
        public string ReadyAtDisplay => ReadyAtUtc.HasValue ? DateTimeDisplay.Format(ReadyAtUtc) : "-";
    }
}
