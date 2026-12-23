using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Execution;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.Customers.Commands;
using Clovent.Restaurant.Application.PaymentMethods;
using Clovent.Restaurant.Infrastructure.Persistence;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using Clovent.Restaurant.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Clovent.Restaurant.Infrastructure.Repositories;

/// <summary>Enforces scoped payment history access and guarded payment method changes.</summary>
public sealed class MethodAdministration(RestaurantDbContext db, IExecutionContextAccessor context,
    IFeatureAuthorizationPolicy features, IMenuAuthorizationPolicy menu,
    Clovent.Restaurant.Application.Shifts.Services.IBusinessDateProvider? businessClock = null) : IMethodAdministration
{
    // Only these two payout types have an unambiguous tender in ProcessRefundCommand.
    private const string Facts = """
        SELECT p.PaymentMethodId MethodId,p.Id SourceId,o.OrderNumber Reference,p.CreatedAtUtc Posted,
          COALESCE(c.Name,o.DeliveryCustomerName) Customer,'Sale' Kind,
          CASE WHEN p.IsVoided=1 THEN 0 ELSE p.Amount END Amount,
          CASE WHEN p.IsVoided=1 THEN 'Voided' ELSE o.Status END Status,
          s.CashierName Cashier,b.Name Branch,o.ReceiptSnapshotJson Snapshot
        FROM Restaurant.Payments p
        JOIN Restaurant.Orders o ON o.Id=p.OrderId
        JOIN MasterData.Warehouses w ON w.Id=o.WarehouseId
        JOIN [Identity].Branches b ON b.Id=w.BranchId
        LEFT JOIN Restaurant.Customers c ON c.Id=o.CustomerId AND c.CompanyId=@company
        LEFT JOIN Restaurant.Shifts s ON s.Id=p.ShiftId AND s.BranchId=b.Id
        WHERE b.CompanyId=@company AND (@branch IS NULL OR b.Id=@branch)
          AND (o.CustomerId IS NULL OR c.Id IS NOT NULL)
        UNION ALL
        SELECT m.Id,r.Id,o.OrderNumber,r.RefundedAtUtc,COALESCE(c.Name,o.DeliveryCustomerName),
          'Refund',-r.GrandTotalRefunded,r.SettlementMethod,r.CashierName,b.Name,o.ReceiptSnapshotJson
        FROM Restaurant.Refunds r JOIN Restaurant.Orders o ON o.Id=r.OrderId
        JOIN MasterData.Warehouses w ON w.Id=o.WarehouseId AND w.BranchId=r.BranchId
        JOIN [Identity].Branches b ON b.Id=r.BranchId
        LEFT JOIN Restaurant.Customers c ON c.Id=o.CustomerId AND c.CompanyId=@company
        JOIN Restaurant.PaymentMethods m ON m.Name=CASE r.SettlementMethod
          WHEN 'CashPayout' THEN @cash WHEN 'ExternalCardRefund' THEN @card END
        WHERE b.CompanyId=@company AND (@branch IS NULL OR b.Id=@branch)
          AND (o.CustomerId IS NULL OR c.Id IS NOT NULL)
        UNION ALL
        SELECT m.Id,l.Id,l.Reference,l.[Date],c.Name,'Collection',l.Credit-l.Debit,
          'Posted',s.CashierName,b.Name,NULL
        FROM Restaurant.CustomerLedgerEntries l
        JOIN Restaurant.Customers c ON c.Id=l.CustomerId AND c.CompanyId=@company
        JOIN Restaurant.PaymentMethods m ON m.Name=l.PaymentMethod
        LEFT JOIN Restaurant.Shifts s ON s.Id=l.ShiftId
        LEFT JOIN [Identity].Branches b ON b.Id=s.BranchId AND b.CompanyId=@company
        WHERE l.CompanyId=@company AND (@branch IS NULL OR b.Id=@branch)
          AND (l.CollectionAttemptId IS NOT NULL OR l.Credit>0)
          AND l.PaymentMethod NOT IN (SELECT value FROM OPENJSON(@ledger))
        """;

    private static bool Protected(string name) => PaymentMethodSeeder.RequiredCoreMethods.Contains(name,
        StringComparer.OrdinalIgnoreCase) || !CustomerCollectionTender.IsReceivable(name);

    /// <inheritdoc/>
    public async Task<MethodResult> Execute(ManageMethods request, CancellationToken ct)
    {
        var scope = context.Current;
        if (scope?.UserId is not Guid user || user == Guid.Empty || scope.CompanyId is not Guid company || company == Guid.Empty ||
            !await menu.CanViewMenuItemAsync(user, "paymentmethods", ct))
            throw new UnauthorizedAccessException("Payment method access requires an authorized company session.");

        async Task Demand(string operation)
        {
            if (!await features.CanUseFeatureAsync(user, "paymentmethods." + operation, ct))
                throw new UnauthorizedAccessException("You do not have permission to " + operation + " payment methods.");
        }


        async Task<bool> Ledger(string name) => await db.CustomerLedgerEntries.IgnoreQueryFilters()
            .AnyAsync(x => x.PaymentMethod != null && x.PaymentMethod.Trim().ToUpper() == name.ToUpper(), ct);
        async Task<bool> Used(PaymentMethod m) =>
            await db.Payments.AnyAsync(p => p.PaymentMethodId == m.Id, ct) || await Ledger(m.Name.Value);

        if (request.History != null || request.Check != null) await Demand("viewtransactions");
        if (request.Check is Guid check)
        {
            var id = new PaymentMethodId(check);
            var item = await db.PaymentMethods.AsNoTracking().SingleAsync(x => x.Id == id,ct);
            return new(Referenced: await Used(item));
        }
        if (request.Change is { } change)
        {
            var old = change.Original;
            var name = PaymentMethodName.Create(change.Name);
            if (old == null) await Demand("create");
            else await Demand("edit");
            if (change.Delete) await Demand("viewtransactions");
            if (change.Delete || change.Active != (old?.Active ?? true))
                await Demand(change.Active && !change.Delete ? "activate" : "deactivate");

            var enclosing = db.Database.CurrentTransaction;
            if (enclosing is not null && enclosing.GetDbTransaction().IsolationLevel != IsolationLevel.Serializable)
                throw new InvalidOperationException("Payment method maintenance requires a serializable transaction.");

            // The Save command's pipeline owns its transaction. Direct
            // maintenance requests own their transaction here.
            await using var tx = enclosing is null
                ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
                : null;
            var current = await db.PaymentMethods.FromSqlRaw("SELECT * FROM Restaurant.PaymentMethods WITH (UPDLOCK,HOLDLOCK)").ToListAsync(ct);
            var m = old == null ? PaymentMethod.Create(name) : current.SingleOrDefault(x => x.Id.Value == old.Id);
            if (m == null || old != null && (m.Name.Value != old.Name || (m.Status == RestaurantStatus.Active) != old.Active))
                throw new InvalidOperationException("This method changed on another terminal. Refresh and try again.");
            var renamed = name.Value != m.Name.Value;
            if (old != null && !renamed && !change.Delete && change.Active == old.Active)
                return new(Selected: m.Id.Value, Saved: Clovent.Restaurant.Application.PaymentMethods.Dtos.PaymentMethodDto.FromDomain(m));
            if (Protected(m.Name.Value) && (change.Delete || renamed || !change.Active))
                throw new InvalidOperationException("This system tender is required for payments, refunds or customer balances. Keep its name and active status.");
            if (change.Delete)
            {
                if (old == null || await Used(m)) throw new InvalidOperationException("This method is now in use. Review its transactions or deactivate it.");
                db.Remove(m);
            }
            else
            {
                if (current.Any(x => x.Id != m.Id && string.Equals(x.Name.Value.Trim(), name.Value, StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("A payment method with this name already exists.");
                if ((renamed || old == null && !change.Active) && Protected(name.Value)) throw new InvalidOperationException("This name would change the tender classification.");
                if ((renamed && await Ledger(m.Name.Value)) || ((renamed || old == null) && await Ledger(name.Value)))
                    throw new InvalidOperationException("Customer ledger entries use this name. Keep the original name to preserve payment history. You can still change Active.");
                if (old == null) db.Add(m);
                if (renamed) m.Rename(name);
                if (change.Active != (m.Status == RestaurantStatus.Active))
                {
                    if (change.Active) m.Activate(); else m.Deactivate();
                }
            }
            var action = change.Delete ? "Deleted" : old == null ? "Added" : "Updated";
            db.Add(ActivityLogEntry.Record("Setup Changes", $"{action} payment method {m.Id.Value} {old?.Name} → {name.Value} ({m.Status})", user.ToString(), Environment.MachineName));
            await db.SaveChangesAsync(ct);
            if (tx is not null)
                await tx.CommitAsync(ct);
            return new(Selected: m.Id.Value, Saved: Clovent.Restaurant.Application.PaymentMethods.Dtos.PaymentMethodDto.FromDomain(m));
        }

        var methods = await db.PaymentMethods.AsNoTracking().ToListAsync(ct);
        object[] Parameters() => [
            new SqlParameter("@company", company),
            new SqlParameter("@branch", System.Data.SqlDbType.UniqueIdentifier){Value=(object?)scope.BranchId ?? DBNull.Value},
            new SqlParameter("@cash", PaymentMethod.CashName),
            new SqlParameter("@card", PaymentMethod.CardName),
            new SqlParameter("@ledger", System.Text.Json.JsonSerializer.Serialize(methods.Where(x=>!CustomerCollectionTender.IsReceivable(x.Name.Value)).Select(x=>x.Name.Value)))
        ];
        if (request.History is not { } filter)
        {
            if (!await features.CanUseFeatureAsync(user, "paymentmethods.viewtransactions",ct))
                return new(Methods: methods.OrderBy(x=>x.Name.Value).Select(x=>new MethodRow(x.Id.Value,x.Name.Value,x.Status==RestaurantStatus.Active,x.CreatedAtUtc,0,Protected(x.Name.Value))).ToList());
            var counts = await db.Database.SqlQueryRaw<CountRow>("SELECT MethodId,COUNT(*) Visits FROM (" + Facts + ") f GROUP BY MethodId", Parameters()).ToDictionaryAsync(x=>x.MethodId,x=>x.Visits,ct);
            return new(Methods: methods.OrderBy(x=>x.Name.Value).Select(x=>new MethodRow(x.Id.Value,x.Name.Value,x.Status==RestaurantStatus.Active,x.CreatedAtUtc,counts.GetValueOrDefault(x.Id.Value),Protected(x.Name.Value))).ToList());
        }
        if (filter.Page < 0 || filter.Page > int.MaxValue / 50 || filter.Start?.Date > filter.End?.Date)
            throw new ArgumentException("Check the page and date range.");
        var query = db.Database.SqlQueryRaw<MethodTransaction>("SELECT SourceId,Reference,Posted,Customer,Kind,Amount,Status,Cashier,Branch,Snapshot FROM (" + Facts + ") f WHERE MethodId=@method",
            [..Parameters(),new SqlParameter("@method",filter.Id)]);
        if (filter.Search.Length>0) query=query.Where(x=>x.Reference.Contains(filter.Search));
        if (filter.Kind.Length>0) query=query.Where(x=>x.Kind==filter.Kind);
        var dates = businessClock ?? new Clovent.Restaurant.Application.Shifts.Services.BusinessDateProvider(TimeZoneInfo.Utc);
        if (filter.Start is DateTime from)
        {
            var startUtc = dates.GetUtcRangeForBusinessDate(DateOnly.FromDateTime(from)).StartUtc;
            query = query.Where(x => x.Posted >= startUtc);
        }
        if (filter.End is DateTime end)
        {
            var endUtc = dates.GetUtcRangeForBusinessDate(DateOnly.FromDateTime(end)).EndUtc;
            query = query.Where(x => x.Posted <= endUtc);
        }
        var totals=await query.GroupBy(x=>1).Select(g=>new {Count=g.Count(),Total=g.Sum(x=>x.Amount)}).SingleOrDefaultAsync(ct);
        var page=await query.OrderByDescending(x=>x.Posted).ThenBy(x=>x.SourceId).Skip(filter.Page*50).Take(50).ToListAsync(ct);
        return new(Rows:page,Count:totals?.Count??0,Total:totals?.Total??0);
    }
    private record CountRow(Guid MethodId,int Visits);
}
