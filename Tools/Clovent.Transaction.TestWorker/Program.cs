using System.Text.Json;
using System.Text.RegularExpressions;
using Clovent.Restaurant.Application;
using Clovent.Restaurant.Application.Concurrency;
using Clovent.Restaurant.Application.Payments.Commands;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.Infrastructure.Persistence;
using Clovent.Restaurant.Infrastructure.Repositories;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.ServiceCharges;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Test-only worker: accepts a GUID-scoped database name, never a connection string.
if (args.Length != 7 || !Regex.IsMatch(args[0], "^CBOS_CrossProcess_[a-f0-9]{32}$"))
    throw new InvalidOperationException("Only a GUID-isolated LocalDB test target is accepted.");
var options = new DbContextOptionsBuilder<RestaurantDbContext>()
    .UseSqlServer($"Server=(localdb)\\MSSQLLocalDB;Database={args[0]};Integrated Security=true;TrustServerCertificate=true").Options;
var services = new ServiceCollection();
services.AddSingleton<Clovent.Restaurant.Application.Security.IFinancialCompanyScope, DisposableWorkerScope>();
services.AddSingleton(options);
services.AddScoped<RestaurantDbContext>();
services.AddScoped<ITransactionLockProvider, SqlTransactionLockProvider>();
services.AddScoped<IOrderRepository, OrderRepository>();
services.AddScoped<IPaymentRepository, PaymentRepository>();
services.AddScoped<IPaymentMethodRepository, PaymentMethodRepository>();
services.AddScoped<IOrderLineRepository, OrderLineRepository>();
services.AddScoped<IDiscountRepository, DiscountRepository>();
services.AddScoped<IServiceChargeRepository, ServiceChargeRepository>();
services.AddScoped<ICustomerRepository, CustomerRepository>();
services.AddScoped<ICustomerLedgerEntryRepository, CustomerLedgerEntryRepository>();
services.AddScoped<ICustomerPaymentAllocationRepository, CustomerPaymentAllocationRepository>();
services.AddScoped<Clovent.Restaurant.Shifts.IShiftRepository, ShiftRepository>();
services.AddScoped<Clovent.Restaurant.ActivityLogs.IActivityLogEntryRepository, ActivityLogEntryRepository>();
services.AddScoped(sp => new UnitOfWork(sp.GetRequiredService<RestaurantDbContext>()));
services.AddScoped<IUnitOfWork>(sp => new BarrierUnitOfWork(
    sp.GetRequiredService<UnitOfWork>(), sp.GetRequiredService<RestaurantDbContext>(), args[4], args[5].Contains("pause")));
services.AddMediatR(c => c.RegisterServicesFromAssemblyContaining<RecordPaymentCommand>());
services.AddScoped(typeof(IPipelineBehavior<,>), typeof(TransactionSerializationBehavior<,>));
services.AddScoped(typeof(IPipelineBehavior<,>), typeof(UnitOfWorkBehavior<,>));
using var provider = services.BuildServiceProvider();
using var scope = provider.CreateScope();
await scope.ServiceProvider.GetRequiredService<RestaurantDbContext>().Orders.AsNoTracking().FirstAsync();
try
{
    if (args[5] == "close-pause")
    {
        await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new Clovent.Restaurant.Application.Shifts.Commands.CloseShiftCommand(Guid.Parse(args[1]), 0m));
        Console.WriteLine(JsonSerializer.Serialize(new { outcome = "committed", processId = Environment.ProcessId }));
        return;
    }
    var result = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(
        new RecordPaymentCommand(Guid.Parse(args[1]), Guid.Parse(args[2]), 500m,
            ShiftId: string.IsNullOrEmpty(args[6]) ? null : Guid.Parse(args[6]), IdempotencyKey: args[3]));
    Console.WriteLine(JsonSerializer.Serialize(new { outcome = "committed", result.PaymentId, processId = Environment.ProcessId }));
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex);
    Console.WriteLine(JsonSerializer.Serialize(new { outcome = "rejected", error = ex.GetType().Name, message = ex.Message, processId = Environment.ProcessId }));
}

sealed class BarrierUnitOfWork(UnitOfWork inner, RestaurantDbContext db, string directory, bool pause) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (pause)
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "ready"), "staged", cancellationToken);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            // The production lock provider keeps this SQL session open while the
            // handler and unit of work run. Wait for contention on a lock it owns.
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = """
                SELECT TOP (1) CONVERT(int, waiter.request_session_id)
                FROM sys.dm_tran_locks AS owner
                INNER JOIN sys.dm_tran_locks AS waiter
                    ON waiter.resource_database_id = owner.resource_database_id
                    AND waiter.resource_type = owner.resource_type
                    AND waiter.resource_description = owner.resource_description
                WHERE owner.resource_database_id = DB_ID()
                    AND owner.resource_type = N'APPLICATION'
                    AND owner.request_session_id = @@SPID
                    AND owner.request_status = N'GRANT'
                    AND waiter.request_session_id <> @@SPID
                    AND waiter.request_status = N'WAIT';
                """;
            object? contenderSession;
            while ((contenderSession = await command.ExecuteScalarAsync(timeout.Token)) is null)
                await Task.Delay(20, timeout.Token);
            var evidence = $"SQL session {contenderSession} is waiting on an application lock held by the first worker.";
            Console.Error.WriteLine(evidence);
            await File.WriteAllTextAsync(Path.Combine(directory, "contender-waiting"), evidence, cancellationToken);
        }
        await inner.SaveChangesAsync(cancellationToken);
    }
}

// This executable already rejects all targets except generated disposable LocalDB databases.
sealed class DisposableWorkerScope : Clovent.Restaurant.Application.Security.IFinancialCompanyScope
{
    public Task<Guid> AuthorizeOrderAsync(Guid order, Guid? branch, CancellationToken ct, Guid? shiftId = null, Guid? organizationId = null) => Task.FromResult(branch ?? Guid.Empty);
    public Task AuthorizeCollectionAsync(Guid customer, Guid? shift, CancellationToken ct) => Task.CompletedTask;
    public Task AuthorizeWarehouseAsync(Guid warehouse, CancellationToken ct) => Task.CompletedTask;
}
