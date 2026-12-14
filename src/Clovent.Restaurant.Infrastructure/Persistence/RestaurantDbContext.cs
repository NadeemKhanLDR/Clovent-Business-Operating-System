using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.DiningAreas;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.KitchenTickets;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.QuickOrderTemplates;
using Clovent.Restaurant.SmartRecommendations;
using Clovent.Restaurant.Sales;
using Clovent.Restaurant.ServiceCharges;
using Clovent.Restaurant.Shifts;
using Clovent.Restaurant.Outbox;
using Clovent.Restaurant.Tables;
using Microsoft.EntityFrameworkCore;

namespace Clovent.Restaurant.Infrastructure.Persistence;

/// <summary>
/// EF Core persistence context for the Restaurant POS bounded context
/// (Milestone 15, "Restaurant POS Core"). Tables live under the
/// <c>Restaurant</c> schema, mirroring how <c>CatalogDbContext</c> uses the
/// <c>Catalog</c> schema.
/// </summary>
public sealed class RestaurantDbContext(DbContextOptions<RestaurantDbContext> options,
    Clovent.Platform.Execution.IExecutionContextAccessor? companyScope = null) : DbContext(options)
{
    // The application DI supplies the accessor. Explicit contexts without it are reserved
    // for migration tooling and disposable test harnesses, not interactive data access.
    private bool ScopeEnforced => companyScope is not null;
    private Guid? ScopedCompanyId => companyScope?.Current?.CompanyId;

    private void EnforceCompanyWrites()
    {
        if (!ScopeEnforced) return;
        var customerChanges = ChangeTracker.Entries<Customer>().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray();
        var ledgerChanges = ChangeTracker.Entries<CustomerLedgerEntry>().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray();
        var orderChanges = ChangeTracker.Entries<Order>().Where(e => e.State is EntityState.Added or EntityState.Modified)
            .Where(e => e.Entity.CustomerId.HasValue).ToArray();
        var allocationChanges = ChangeTracker.Entries<CustomerPaymentAllocation>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray();
        if (customerChanges.Length + ledgerChanges.Length + orderChanges.Length + allocationChanges.Length == 0) return;
        var company = ScopedCompanyId;
        if (!company.HasValue || company.Value == Guid.Empty)
            throw new Clovent.Platform.Execution.ScopeUnresolvedException("Company scope is required for Restaurant persistence.");
        foreach (var entry in customerChanges)
        {
            if (entry.State == EntityState.Deleted) throw new InvalidOperationException("Customer history cannot be physically deleted.");
            if (entry.State == EntityState.Added && entry.Entity.CompanyId is null) entry.Entity.AssignCompany(company.Value);
            if (entry.Entity.CompanyId != company || (entry.State == EntityState.Modified && entry.Property(c => c.CompanyId).IsModified))
                throw new Clovent.Platform.Execution.ScopeMismatchException("Customer ownership does not match the active company.");
        }
        foreach (var entry in ledgerChanges)
        {
            if (entry.State == EntityState.Deleted) throw new InvalidOperationException("Ledger history cannot be physically deleted.");
            var customer = Customers.Local.FirstOrDefault(c => c.Id == entry.Entity.CustomerId)
                ?? Customers.SingleOrDefault(c => c.Id == entry.Entity.CustomerId);
            if (customer?.CompanyId != company)
                throw new Clovent.Platform.Execution.ScopeMismatchException("Ledger customer is not owned by the active company.");
            if (entry.State == EntityState.Added && entry.Entity.CompanyId is null) entry.Entity.AssignCompany(company.Value);
            if (entry.Entity.CompanyId != company || (entry.State == EntityState.Modified && entry.Property(e => e.CompanyId).IsModified))
                throw new Clovent.Platform.Execution.ScopeMismatchException("Ledger ownership does not match the active company.");
        }
        foreach (var order in orderChanges)
        {
            if (order.Entity.CustomerId is not { } customerId) continue;
            var customer = Customers.Local.FirstOrDefault(c => c.Id == customerId)
                ?? Customers.SingleOrDefault(c => c.Id == customerId);
            if (customer?.CompanyId != company)
                throw new Clovent.Platform.Execution.ScopeMismatchException("Order customer is not owned by the active company.");
        }
        foreach (var allocation in allocationChanges)
        {
            var customer = Customers.Local.FirstOrDefault(c => c.Id == allocation.Entity.CustomerId)
                ?? Customers.SingleOrDefault(c => c.Id == allocation.Entity.CustomerId);
            if (customer?.CompanyId != company)
                throw new Clovent.Platform.Execution.ScopeMismatchException("Allocation customer is not owned by the active company.");
            var order = Orders.Local.FirstOrDefault(o => o.Id == allocation.Entity.OrderId)
                ?? Orders.SingleOrDefault(o => o.Id == allocation.Entity.OrderId);
            if (order?.CustomerId != allocation.Entity.CustomerId)
                throw new Clovent.Platform.Execution.ScopeMismatchException("Allocation order does not belong to its customer.");
            if (allocation.Entity.CustomerLedgerEntryId is { } ledgerId)
            {
                var ledger = CustomerLedgerEntries.Local.FirstOrDefault(e => e.Id == ledgerId)
                    ?? CustomerLedgerEntries.SingleOrDefault(e => e.Id == ledgerId);
                if (ledger?.CustomerId != allocation.Entity.CustomerId || ledger.CompanyId != company)
                    throw new Clovent.Platform.Execution.ScopeMismatchException("Allocation ledger does not belong to its customer and company.");
            }
        }
    }

    /// <inheritdoc/>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceCompanyWrites();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <inheritdoc/>
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnforceCompanyWrites();
        if (!Database.IsSqlServer()) return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        // Serialize posting and closing on the same row. A post queued behind a close must fail.
        // A new shift and its first payment may be inserted in one atomic save.
        // Its primary key and active register indexes arbitrate concurrent inserts.
        var opening = ChangeTracker.Entries<Shift>()
            .Where(e => e.State == EntityState.Added && e.Entity.Status == ShiftStatus.Open)
            .Select(e => e.Entity.Id.Value).ToHashSet();
        var drawers = ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified)
            .Select(e => e.Entity switch
            {
                Payment payment => payment.ShiftId,
                CustomerLedgerEntry ledger => ledger.ShiftId,
                Clovent.Restaurant.Refunds.Refund refund => refund.ShiftId,
                CashMovement movement when e.State == EntityState.Added => movement.ShiftId,
                _ => (ShiftId?)null
            }).Where(id => id.HasValue).Select(id => id!.Value.Value).Where(id => !opening.Contains(id)).Distinct().Order().ToArray();
        var payments = ChangeTracker.Entries<Payment>().Where(e => e.State == EntityState.Added)
            .Select(e => e.Entity.PaymentMethodId).Distinct().ToArray();
        var collections = ChangeTracker.Entries<CustomerLedgerEntry>().Where(e => e.State == EntityState.Added &&
            e.Entity.Credit > 0 && e.Entity.PaymentMethod != null &&
            Clovent.Restaurant.Application.Customers.Commands.CustomerCollectionTender.IsReceivable(e.Entity.PaymentMethod))
            .Select(e => e.Entity.PaymentMethod!).Distinct().ToArray();
        if (drawers.Length == 0 && payments.Length == 0 && collections.Length == 0)
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        await using var tx = Database.CurrentTransaction == null ? await Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            // Hold shared locks until commit, even when the caller uses read committed.
            if (payments.Length != 0 || collections.Length != 0)
            {
                var active = await PaymentMethods.FromSqlRaw("SELECT * FROM Restaurant.PaymentMethods WITH (HOLDLOCK)")
                    .AsNoTracking().Where(m => m.Status == Clovent.Restaurant.Shared.RestaurantStatus.Active)
                    .ToListAsync(cancellationToken);
                // A new method can be posted together with its first payment, just like a newly opened drawer.
                active.AddRange(ChangeTracker.Entries<PaymentMethod>()
                    .Where(e => e.State == EntityState.Added && e.Entity.Status == Clovent.Restaurant.Shared.RestaurantStatus.Active)
                    .Select(e => e.Entity));
                if (payments.Any(id => !active.Any(m => m.Id == id)) ||
                    collections.Any(name => !active.Any(m => string.Equals(m.Name.Value, name, StringComparison.OrdinalIgnoreCase))))
                    throw new InvalidOperationException("Payment method unavailable. Refresh and select an active method.");
            }
            foreach (var id in drawers)
                await LockOpenDrawerAsync(id, cancellationToken);
            var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            if (tx != null) await tx.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            if (tx != null) ChangeTracker.Clear();
            throw;
        }
    }

    internal async Task LockOpenDrawerAsync(Guid id, CancellationToken token)
    {
        await Database.ExecuteSqlInterpolatedAsync(
            $"IF NOT EXISTS (SELECT 1 FROM [Restaurant].[Shifts] WITH (UPDLOCK, HOLDLOCK) WHERE [Id]={id} AND [Status]='Open') THROW 51000, 'The cashier shift is no longer open.', 1;", token);
    }
    /// <summary>DiningArea aggregates.</summary>
    public DbSet<DiningArea> DiningAreas => Set<DiningArea>();

    /// <summary>Table aggregates.</summary>
    public DbSet<Table> Tables => Set<Table>();

    /// <summary>Order aggregates.</summary>
    public DbSet<Order> Orders => Set<Order>();

    /// <summary>OrderLine aggregates.</summary>
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    /// <summary>KitchenTicket aggregates.</summary>
    public DbSet<KitchenTicket> KitchenTickets => Set<KitchenTicket>();

    /// <summary>Payment aggregates.</summary>
    public DbSet<Payment> Payments => Set<Payment>();

    /// <summary>PaymentMethod aggregates.</summary>
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();

    /// <summary>Discount aggregates.</summary>
    public DbSet<Discount> Discounts => Set<Discount>();

    /// <summary>ServiceCharge aggregates.</summary>
    public DbSet<ServiceCharge> ServiceCharges => Set<ServiceCharge>();

    /// <summary>DailySalesSequence aggregates.</summary>
    public DbSet<DailySalesSequence> DailySalesSequences => Set<DailySalesSequence>();

    /// <summary>The single OrderNumberSequence row.</summary>
    public DbSet<OrderNumberSequence> OrderNumberSequences => Set<OrderNumberSequence>();

    /// <summary>ActivityLogEntry aggregates.</summary>
    public DbSet<ActivityLogEntry> ActivityLogEntries => Set<ActivityLogEntry>();

    /// <summary>Customer aggregates.</summary>
    public DbSet<Customer> Customers => Set<Customer>();

    /// <summary>CustomerLedgerEntry aggregates.</summary>
    public DbSet<CustomerLedgerEntry> CustomerLedgerEntries => Set<CustomerLedgerEntry>();

    /// <summary>CustomerPaymentAllocation aggregates.</summary>
    public DbSet<CustomerPaymentAllocation> CustomerPaymentAllocations => Set<CustomerPaymentAllocation>();

    /// <summary>Shift aggregates.</summary>
    public DbSet<Shift> Shifts => Set<Shift>();

    /// <summary>CashMovement entities.</summary>
    public DbSet<CashMovement> CashMovements => Set<CashMovement>();

    /// <summary>RecommendationRule aggregates.</summary>
    public DbSet<RecommendationRule> RecommendationRules => Set<RecommendationRule>();

    /// <summary>SuggestionEvent analytics facts.</summary>
    public DbSet<SuggestionEvent> SuggestionEvents => Set<SuggestionEvent>();

    /// <summary>QuickOrderTemplate aggregates.</summary>
    public DbSet<QuickOrderTemplate> QuickOrderTemplates => Set<QuickOrderTemplate>();

    /// <summary>BusinessDayClose aggregates.</summary>
    public DbSet<Clovent.Restaurant.DayClose.BusinessDayClose> BusinessDayCloses => Set<Clovent.Restaurant.DayClose.BusinessDayClose>();

    /// <summary>EmployeeAttendanceSession aggregates.</summary>
    public DbSet<Clovent.Restaurant.Attendance.EmployeeAttendanceSession> AttendanceSessions => Set<Clovent.Restaurant.Attendance.EmployeeAttendanceSession>();

    /// <summary>Transactional OutboxMessage entities.</summary>
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    /// <summary>Compensating Refund aggregates.</summary>
    public DbSet<Clovent.Restaurant.Refunds.Refund> Refunds => Set<Clovent.Restaurant.Refunds.Refund>();

    /// <summary>Compensating RefundLine entities.</summary>
    public DbSet<Clovent.Restaurant.Refunds.RefundLine> RefundLines => Set<Clovent.Restaurant.Refunds.RefundLine>();

    /// <summary>Durable multi-terminal delta synchronization inbox records.</summary>
    public DbSet<Clovent.Platform.Sync.SyncInboxRecord> SyncInboxRecords => Set<Clovent.Platform.Sync.SyncInboxRecord>();

    /// <summary>Durable multi-terminal synchronization conflict records staged for manager review.</summary>
    public DbSet<Clovent.Platform.Sync.SyncConflictRecord> SyncConflicts => Set<Clovent.Platform.Sync.SyncConflictRecord>();

    /// <summary>Durable replicated terminal shift summaries across the branch.</summary>
    public DbSet<Clovent.Restaurant.Sync.TerminalShiftSyncSummary> TerminalShiftSyncSummaries => Set<Clovent.Restaurant.Sync.TerminalShiftSyncSummary>();

    /// <summary>Durable bidirectional QuickBooks transaction mapping ledger.</summary>
    public DbSet<Clovent.Restaurant.QuickBooks.QuickBooksSyncMap> QuickBooksSyncMaps => Set<Clovent.Restaurant.QuickBooks.QuickBooksSyncMap>();

    /// <summary>Durable cashier behavioral audit anomaly alerts and shrinkage flags.</summary>
    public DbSet<Clovent.Restaurant.AuditAlerts.CashierAuditAlert> CashierAuditAlerts => Set<Clovent.Restaurant.AuditAlerts.CashierAuditAlert>();


    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("Restaurant");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RestaurantDbContext).Assembly);
        modelBuilder.Entity<Customer>().HasQueryFilter(c =>
            !ScopeEnforced || (ScopedCompanyId != null && ScopedCompanyId != Guid.Empty && c.CompanyId == ScopedCompanyId));
        modelBuilder.Entity<CustomerLedgerEntry>().HasQueryFilter(e =>
            !ScopeEnforced || (ScopedCompanyId != null && ScopedCompanyId != Guid.Empty &&
                e.CompanyId == ScopedCompanyId && Customers.Any(c => c.Id == e.CustomerId)));
        modelBuilder.Entity<CustomerPaymentAllocation>().HasQueryFilter(e =>
            !ScopeEnforced || Customers.Any(c => c.Id == e.CustomerId));
    }
}
