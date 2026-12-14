using Clovent.Identity.Application.Authorization;
using Clovent.MasterData.Warehouses;
using Clovent.Platform.Execution;
using Clovent.Restaurant.Application.PaymentMethods;
using Clovent.Restaurant.Application.PaymentMethods.Commands;
using Clovent.Restaurant.Application.PaymentMethods.Dtos;
using Clovent.Restaurant.Infrastructure.Persistence;
using Clovent.Restaurant.Infrastructure.Repositories;
using Clovent.Restaurant.Infrastructure.Tests.TestSupport;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Orders.ValueObjects;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using Clovent.Restaurant.Payments;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Clovent.Restaurant.Infrastructure.Tests.Repositories;

public sealed class PaymentMethodTransactionReaderTests : SqliteTestBase
{
    [Fact]
    public Task HistoryPagesAndCountsByMethodIdWithoutDroppingVoidedOrMissingOrderRows() =>
        VerifyHistoryAsync(CreateContext);

    [IsolatedPaymentHistorySqlFact]
    public async Task SqlServerHistoryReturnsTheOriginalPaymentLegs()
    {
        var connection = new SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable(IsolatedPaymentHistorySqlFact.ConnectionVariable));
        Assert.StartsWith("(localdb)\\", connection.DataSource, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith("Clovent_BackOfficeHistoryQA_", connection.InitialCatalog, StringComparison.Ordinal);
        Assert.EndsWith(".mdf", connection.AttachDBFilename, StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(connection.AttachDBFilename), "The SQL QA database file must be new.");

        var options = new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlServer(connection.ConnectionString).Options;
        RestaurantDbContext CreateSqlContext() => new(options);
        await using (var database = CreateSqlContext())
            Assert.True(await database.Database.EnsureCreatedAsync(), "The SQL QA database must be empty.");

        await VerifyHistoryAsync(CreateSqlContext);
        await VerifyMaintenanceAsync(CreateSqlContext);
    }

    private static async Task VerifyMaintenanceAsync(Func<RestaurantDbContext> createContext)
    {
        var context = new ExecutionContextAccessor();
        using var session = context.BeginScope(new PlatformExecutionContext
        {
            UserId = Guid.NewGuid(),
            CompanyId = Guid.NewGuid()
        });
        var access = new AllowMaintenance();

        PaymentMethodDto saved;
        await using (var db = createContext())
        {
            var administration = new MethodAdministration(db, context, access, access);
            var handler = new SavePaymentMethodCommandHandler(new PaymentMethodRepository(db), access, administration);
            var pipeline = new UnitOfWorkBehavior<SavePaymentMethodCommand, PaymentMethodDto>(new UnitOfWork(db), db);
            var create = new SavePaymentMethodCommand(null, "Unused QA Method", true);
            saved = await pipeline.Handle(create, () => handler.Handle(create, default), default);
            Assert.Equal("Active", saved.Status);
            Assert.Null(db.Database.CurrentTransaction);
        }

        await using (var db = createContext())
        {
            var administration = new MethodAdministration(db, context, access, access);
            var used = await db.PaymentMethods.FirstAsync(method => method.Name == PaymentMethodName.Create("QA Voucher"));
            var usedRow = new MethodRow(used.Id.Value, used.Name.Value, true, used.CreatedAtUtc, 2, false);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                administration.Execute(new(Change: new(usedRow, usedRow.Name, false, Delete: true)), default));
            Assert.Equal(2, await db.Payments.CountAsync(payment => payment.PaymentMethodId == used.Id));

            var unusedRow = new MethodRow(saved.PaymentMethodId, saved.Name, true, saved.CreatedAtUtc, 0, false);
            await administration.Execute(new(Change: new(unusedRow, unusedRow.Name, false, Delete: true)), default);
            Assert.False(await db.PaymentMethods.AnyAsync(method => method.Id == new PaymentMethodId(saved.PaymentMethodId)));
            Assert.True(await db.PaymentMethods.AnyAsync(method => method.Id == used.Id));
        }
    }

    private sealed class AllowMaintenance : IPaymentMethodManagementAccess, IFeatureAuthorizationPolicy, IMenuAuthorizationPolicy
    {
        public Task<bool> CanAsync(string operation, CancellationToken cancellationToken) => Task.FromResult(true);
        public Task DemandAsync(string operation, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken) => Task.FromResult(true);
        public Task<bool> CanViewMenuItemAsync(Guid userId, string menuItemCode, CancellationToken cancellationToken) => Task.FromResult(true);
    }

    private static async Task VerifyHistoryAsync(Func<RestaurantDbContext> createContext)
    {
        var method = PaymentMethod.Create(PaymentMethodName.Create("QA Voucher"));
        var other = PaymentMethod.Create(PaymentMethodName.Create("QA Wallet"));
        var order = Order.Create(OrderType.TakeAway, new WarehouseId(Guid.NewGuid()), null, OrderNumber.Create("QA-1001"));
        var voucherLeg = Payment.Create(order.Id, method.Id, 12.37m);
        var walletLeg = Payment.Create(order.Id, other.Id, 16.14m);
        var missingOrder = OrderId.New();
        var voided = Payment.Create(missingOrder, method.Id, 7.21m);
        voided.Void();

        await using (var write = createContext())
        {
            write.PaymentMethods.AddRange(method, other);
            write.Orders.Add(order);
            write.Payments.AddRange(voucherLeg, walletLeg, voided);
            await write.SaveChangesAsync();
        }

        await using var read = createContext();
        var reader = new PaymentMethodTransactionReader(read);
        var counts = await reader.CountAsync(default);
        var first = await reader.ReadAsync(method.Id, 0, 1, default);
        var second = await reader.ReadAsync(method.Id, 1, 1, default);
        var all = first.Concat(second).ToArray();

        Assert.Equal(2, counts[method.Id.Value]);
        Assert.Equal(1, counts[other.Id.Value]);
        Assert.Equal(2, all.Length);
        Assert.Contains(all, row => row.PaymentId == voucherLeg.Id.Value && row.Amount == 12.37m && row.OrderNumber == "QA-1001");
        Assert.Contains(all, row => row.PaymentId == voided.Id.Value && row.IsVoided && row.OrderNumber == missingOrder.Value.ToString());
        Assert.DoesNotContain(all, row => row.PaymentId == walletLeg.Id.Value);
    }
}

public sealed class IsolatedPaymentHistorySqlFact : FactAttribute
{
    public const string ConnectionVariable = "CBOS_BACKOFFICE_HISTORY_SQL";

    public IsolatedPaymentHistorySqlFact()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
            Skip = "Requires a disposable SQL Server LocalDB database. Set " + ConnectionVariable + ".";
    }
}
