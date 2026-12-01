using System.Diagnostics;
using System.Text.Json;
using Clovent.Catalog.Variants;
using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Infrastructure.Persistence;
using Clovent.Restaurant.Infrastructure.Tests.TestSupport;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Xunit.Abstractions;

namespace Clovent.Restaurant.Infrastructure.Tests.Concurrency;

public sealed class CrossProcessPaymentTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("different-keys")]
    [InlineData("same-key")]
    [InlineData("shared-customer")]
    [InlineData("closing-shift")]
    public async Task IndependentProcesses_RespectOrderCustomerAndShiftCommitBoundaries(string scenario)
    {
        var sameKey = scenario == "same-key";
        var database = $"CBOS_CrossProcess_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<RestaurantDbContext>().UseSqlServer(SqlTestDatabaseGuard.ConnectionString(database)).Options;
        var directory = Path.Combine(Path.GetTempPath(), $"cbos-process-barrier-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        await using var db = new RestaurantDbContext(options);
        var workers = new List<(Process Process, Task<string> Stdout, Task<string> Stderr)>();
        var elapsed = Stopwatch.StartNew();
        try
        {
            await db.Database.EnsureCreatedAsync();
            await SqlTestDatabaseGuard.CreatedAsync(db);
            var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
            var line = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 500m, 0m, false);
            order.AddOrderLine(line.Id);
            var method = PaymentMethod.Create(PaymentMethodName.Create("Cash"));
            db.AddRange(order, line, method);
            var secondOrderId = order.Id.Value;
            Guid? shiftId = null;
            if (scenario == "shared-customer")
            {
                var customer = Clovent.Restaurant.Customers.Customer.Create(Clovent.MasterData.Shared.ValueObjects.EntityCode.Create("PROCESS-CUSTOMER"),
                    "Synthetic customer", "03000000000", "Synthetic address", null, 0m, 500m, null);
                order.SetCustomer(customer.Id);
                method.Rename(PaymentMethodName.Create("On Account"));
                var other = Order.Create(OrderType.TakeAway, order.WarehouseId);
                other.SetCustomer(customer.Id);
                var otherLine = OrderLine.Create(other.Id, ProductVariantId.New(), 1m, 500m, 0m, false);
                other.AddOrderLine(otherLine.Id);
                db.AddRange(customer, other, otherLine);
                secondOrderId = other.Id.Value;
            }
            if (scenario == "closing-shift")
            {
                var shift = Clovent.Restaurant.Shifts.Shift.Open(1, new(Guid.NewGuid()), order.WarehouseId, new(Guid.NewGuid()), new(Guid.NewGuid()), "Synthetic cashier", 0m);
                db.Shifts.Add(shift);
                shiftId = shift.Id.Value;
            }
            await db.SaveChangesAsync();
            Process Start(Guid targetId, string key, string mode)
            {
                var info = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                foreach (var argument in new[] { Path.Combine(AppContext.BaseDirectory, "TransactionWorker", "Clovent.Transaction.TestWorker.dll"), database,
                    targetId.ToString(), method.Id.Value.ToString(), key, directory, mode, shiftId?.ToString() ?? "" }) info.ArgumentList.Add(argument);
                var child = Process.Start(info) ?? throw new InvalidOperationException("Could not start the transaction worker.");
                workers.Add((child, child.StandardOutput.ReadToEndAsync(), child.StandardError.ReadToEndAsync()));
                output.WriteLine($"Worker {child.Id} ({mode}) started at {elapsed.Elapsed} in {database}.");
                return child;
            }
            var first = Start(shiftId ?? order.Id.Value, "first", scenario == "closing-shift" ? "close-pause" : "pause");
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
            {
                while (!File.Exists(Path.Combine(directory, "ready")))
                {
                    Assert.False(first.HasExited, "The first worker exited before staging its changes.");
                    await Task.Delay(20, timeout.Token);
                }
            }
            var second = Start(secondOrderId, sameKey ? "first" : "second", "run");
            Assert.NotEqual(first.Id, second.Id);
            // The first worker must observe the real database wait before committing.
            // The parent can leave both workers running independently until they exit.
            await Task.WhenAll(first.WaitForExitAsync(), second.WaitForExitAsync()).WaitAsync(TimeSpan.FromSeconds(25));
            var firstText = await workers[0].Stdout;
            var secondText = await workers[1].Stdout;
            Assert.Equal(0, first.ExitCode);
            Assert.Equal(0, second.ExitCode);
            Assert.True(File.Exists(Path.Combine(directory, "contender-waiting")), "No SQL application-lock wait was observed before the first worker committed.");
            using var firstResult = JsonDocument.Parse(firstText);
            using var secondResult = JsonDocument.Parse(secondText);
            Assert.Equal("committed", firstResult.RootElement.GetProperty("outcome").GetString());
            await using var verify = new RestaurantDbContext(options);
            if (scenario == "closing-shift")
            {
                Assert.Empty(await verify.Payments.ToListAsync());
                Assert.Equal(Clovent.Restaurant.Shifts.ShiftStatus.Closed, (await verify.Shifts.SingleAsync()).Status);
            }
            else Assert.Equal(500m, Assert.Single(await verify.Payments.ToListAsync()).Amount);
            if (scenario == "shared-customer")
            {
                Assert.Equal(500m, (await verify.Customers.SingleAsync()).OutstandingBalance);
                Assert.Single(await verify.CustomerLedgerEntries.ToListAsync());
            }
            Assert.Equal(sameKey ? "committed" : "rejected", secondResult.RootElement.GetProperty("outcome").GetString());
            if (sameKey)
            {
                Assert.Equal(firstResult.RootElement.GetProperty("PaymentId").GetGuid(), secondResult.RootElement.GetProperty("PaymentId").GetGuid());
            }
            else
            {
                var (type, reason) = scenario switch
                {
                    "closing-shift" => (nameof(Clovent.Restaurant.RestaurantDomainException), "is closed or no longer exists"),
                    "shared-customer" => (nameof(InvalidOperationException), "but the credit limit is"),
                    _ => (nameof(InvalidOperationException), "still outstanding on this bill")
                };
                Assert.Equal(type, secondResult.RootElement.GetProperty("error").GetString());
                Assert.Contains(reason, secondResult.RootElement.GetProperty("message").GetString());
            }
        }
        finally
        {
            try
            {
                // Stop every worker before draining its diagnostics or dropping the database.
                foreach (var (child, _, _) in workers)
                {
                    if (!child.HasExited)
                    {
                        try { child.Kill(entireProcessTree: true); }
                        catch (InvalidOperationException) when (child.HasExited) { }
                    }
                }

                foreach (var (child, stdout, stderr) in workers)
                {
                    await Task.WhenAll(child.WaitForExitAsync(), stdout, stderr).WaitAsync(TimeSpan.FromSeconds(5));
                    output.WriteLine($"Worker {child.Id} exit={child.ExitCode}, elapsed={elapsed.Elapsed}.");
                    output.WriteLine($"stdout: {await stdout}");
                    output.WriteLine($"stderr: {await stderr}");
                }
            }
            finally
            {
                foreach (var (child, _, _) in workers) child.Dispose();
                try
                {
                    await SqlTestDatabaseGuard.DeleteAndVerifyAsync(db);
                    output.WriteLine($"Cleanup verified for {database} at {elapsed.Elapsed}.");
                }
                finally
                {
                    Directory.Delete(directory, recursive: true);
                }
            }
        }
    }
}
