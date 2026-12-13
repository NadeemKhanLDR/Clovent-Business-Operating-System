using Clovent.Restaurant.Application.Attendance.Commands;
using Clovent.Restaurant.Application.Shifts.Commands;
using Clovent.Restaurant.Application.Shifts.Queries;
using Clovent.Restaurant.Infrastructure.Persistence;
using Clovent.Restaurant.Infrastructure.Repositories;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Shifts;
using Clovent.Restaurant.Refunds;
using Clovent.MasterData.Shared.ValueObjects;
using Clovent.MasterData.Warehouses;
using Clovent.MasterData.Terminals;
using Clovent.Identity.Branches;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Shifts;

public sealed class DrawerPersistenceTests
{
    // Explicit local QA opt-in only. No migration, commit, existing employee or terminal.
    private sealed class QaSqlFactAttribute : FactAttribute
    {
        public QaSqlFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CBOS_DRAWER_QA_SQL")))
                Skip = "Requires isolated QA SQL opt-in.";
        }
    }

    [QaSqlFact]
    public async Task Shift_QaSql_ReloadsAfterEachPostingAndRollsBack()
    {
        await Replay(1200, "BALANCED");
        await Replay(1150, "SHORTAGE");
        await Replay(1250, "EXCESS");
    }

    private static async Task Replay(decimal count, string classification)
    {
        var connection = Environment.GetEnvironmentVariable("CBOS_DRAWER_QA_SQL");
        Assert.False(string.IsNullOrEmpty(connection));
        var options = new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlServer(connection).Options;
        await using var db = new RestaurantDbContext(options);
        var user = Guid.NewGuid();
        var terminal = Guid.NewGuid();
        var branch = Guid.NewGuid();
        var warehouse = Guid.NewGuid();
        var audit = new ActivityLogEntryRepository(db);
        var shifts = new ShiftRepository(db);
        var attendance = new AttendanceSessionRepository(db);
        var methods = new PaymentMethodRepository(db);
        var payments = new PaymentRepository(db);
        var ledger = new CustomerLedgerEntryRepository(db);
        var refunds = new RefundRepository(db);
        var query = new GetShiftSummaryQueryHandler(shifts, payments, methods, ledger, refunds);
        var evidence = new List<string>();
        var order = OrderId.New();
        var code = "QA" + user.ToString("N")[..8].ToUpperInvariant();
        var customer = Customer.Create(EntityCode.Create(code), "QA rollback", "00000000000", "QA", null, 1000, 5000, null);
        var company = Guid.NewGuid();
        customer.AssignCompany(company);
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var punch = new PunchInCommandHandler(attendance, audit, shifts);
            await punch.Handle(new PunchInCommand(user, "QA rollback", branch, "QA", terminal, null, 500, warehouse), default);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            var shift = await db.Shifts.AsNoTracking().SingleAsync(s => s.TerminalId == new TerminalId(terminal));
            var id = shift.Id;
            async Task Check(string step, decimal expected)
            {
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();
                var row = await query.Handle(new GetShiftSummaryQuery(id.Value), default);
                Assert.Equal(expected, row.ExpectedCash);
                Assert.Equal(expected, row.DrawerLines.Last().Balance);
                evidence.Add($"{step} | {row.ExpectedCash:F2} | {row.Shift.Status} | {row.TotalSales:F2} | {row.TotalRefunds:F2}");
            }
            await Check("Opening", 500);
            var tenders = await methods.GetAllAsync(default);
            foreach (var (name, amount) in new[] { ("Cash", 3000m), ("On Account", 1000m), ("Mobile Wallet", 800m) })
            {
                var method = tenders.First(m => name == "On Account"
                    ? m.Name.Value.Trim().ToUpperInvariant() is "ON ACCOUNT" or "CUSTOMER ACCOUNT" or "CUSTOMER CREDIT" or "CREDIT"
                    : string.Equals(m.Name.Value.Trim(), name, StringComparison.OrdinalIgnoreCase));
                db.Payments.Add(Payment.Create(order, method.Id, amount, id));
                await Check(name, 3500);
            }
            customer.AdjustBalance(-400);
            db.Customers.Add(customer);
            var collected = CustomerLedgerEntry.Create(customer.Id, code, "QA old debt", 0, 400, 600, id, "Cash");
            collected.AssignCompany(company);
            db.CustomerLedgerEntries.Add(collected);
            await Check("Debt", 3900);
            Assert.Equal(600m, (await db.Customers.AsNoTracking().SingleAsync(c => c.Id == customer.Id)).OutstandingBalance);
            Assert.Equal(600m, (await db.CustomerLedgerEntries.AsNoTracking().SingleAsync(c => c.CustomerId == customer.Id)).RunningBalance);
            var refund = Refund.Create(new RefundNumber(code), order, new BranchId(branch), new WarehouseId(warehouse),
                user, "QA", "QA return", code, RefundSettlementMethod.CashPayout, shiftId: id, terminalId: new TerminalId(terminal));
            refund.FinalizeFinancials(200, 0, 0, 200, "{}");
            db.Refunds.Add(refund);
            await Check("Refund", 3700);
            var post = new RecordCashMovementCommandHandler(shifts, audit);
            var cost = new RecordCashMovementCommand(id.Value, CashMovementType.OperatingExpense, 500, "QA gas", user, AttemptId: Guid.NewGuid());
            await post.Handle(cost, default);
            await Check("Expense", 3200);
            await post.Handle(cost, default);
            await Check("Retry", 3200);
            await post.Handle(new RecordCashMovementCommand(id.Value, CashMovementType.OwnerWithdrawal, 2000, "QA owner", user), default);
            await Check("Owner", 1200);
            var close = new CloseShiftCommandHandler(shifts, payments, methods, audit, ledger, null, refunds);
            await close.Handle(new CloseShiftCommand(id.Value, count, count == 1200 ? null : "QA count difference", ReviewedExpected: 1200, HandedOver: count - 500), default);
            await Check("Closing", 1200);
            var final = await query.Handle(new GetShiftSummaryQuery(id.Value), default);
            Assert.Equal(500m, final.Retained);
            Assert.Equal(1000m, final.CreditSales);
            Assert.Equal(800m, final.OnlineSales);
            Assert.Equal(4800m, final.TotalSales);
            Assert.Equal(4600m, final.TotalSales - final.TotalRefunds);
            Assert.Equal(classification, final.BalanceStatus);
            Assert.Equal(count - 1200, final.Variance);
            evidence.Add($"Count {count} | {classification} | {final.Variance} | retained {final.Retained}");
            foreach (var line in final.DrawerLines)
                evidence.Add($"{line.Type} | {line.CashIn} | {line.CashOut} | {line.Balance}");
            await new PunchOutCommandHandler(attendance, shifts, audit).Handle(new PunchOutCommand(user, "QA rollback", terminal), default);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            Assert.Null(await attendance.GetOpenSessionForUserAsync(new Clovent.Identity.Users.UserId(user), default));
            await tx.RollbackAsync();
        }
        Assert.False(await db.Shifts.AnyAsync(s => s.TerminalId == new TerminalId(terminal)));
        Assert.False(await db.Payments.AnyAsync(p => p.OrderId == order));
        Assert.False(await db.Customers.AnyAsync(c => c.Id == customer.Id));
        evidence.Add("Rollback verified for QA shift, payments and customer");
        var dir = Environment.GetEnvironmentVariable("CBOS_DRAWER_EVIDENCE");
        if (dir != null) await System.IO.File.WriteAllLinesAsync(System.IO.Path.Combine(dir, $"SQL_{classification}.txt"), evidence);
    }
}
