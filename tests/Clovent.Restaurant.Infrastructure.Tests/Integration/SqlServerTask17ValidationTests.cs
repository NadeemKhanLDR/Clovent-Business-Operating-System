using Clovent.Platform.Execution;
using Clovent.Restaurant.Application.Security;
using System.Security.Cryptography;
using Clovent.Identity.Branches;
using Clovent.Identity.Users;
using Clovent.MasterData.Terminals;
using Clovent.Restaurant.Application.Customers.Commands;
using Clovent.Restaurant.Application.DayClose.Commands;
using Clovent.Restaurant.Application.DayClose.Queries;
using Clovent.Restaurant.Application.Orders.Commands;
using Clovent.Restaurant.Application.Orders.Queries;
using Clovent.Restaurant.Application.Payments.Commands;
using Clovent.Restaurant.Application.Shifts.Commands;
using Clovent.Restaurant.Application.Shifts.Services;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.Shifts;
using System.Text.Json;
using Clovent.Inventory.Application.DependencyInjection;
using Clovent.Inventory.Infrastructure.DependencyInjection;
using Clovent.Restaurant.Application.Continuity;
using Clovent.Restaurant.Application.Outbox.Handlers;
using Clovent.Restaurant.Continuity;
using Clovent.Restaurant.Infrastructure.Continuity;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Clovent.Catalog.Variants;
using Clovent.Inventory.Application.WarehouseStocks.Commands;
using Clovent.Inventory.Infrastructure.Persistence;
using Clovent.Inventory.Infrastructure.Repositories;
using Clovent.Inventory.Transactions;
using Clovent.Inventory.WarehouseStocks;
using Clovent.MasterData.Shared.ValueObjects;
using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.DiningAreas;
using Clovent.Restaurant.Infrastructure.Persistence;
using Clovent.Restaurant.Infrastructure.Repositories;
using Clovent.Restaurant.KitchenTickets;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Outbox;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Tables;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Clovent.Restaurant.Infrastructure.Tests.Integration;

/// <summary>
/// TASK-17 Real SQL Server Integration, Multi-Terminal Concurrency &amp; Data Integrity Validation.
/// Executes against a disposable isolated database on <c>(localdb)\MSSQLLocalDB</c>.
/// </summary>
public sealed class SqlServerTask17ValidationTests : IAsyncLifetime
{
    private readonly string _databaseName;
    private readonly string _connectionString;
    private readonly DbContextOptions<RestaurantDbContext> _restaurantOptions;
    private readonly DbContextOptions<InventoryDbContext> _inventoryOptions;

    public SqlServerTask17ValidationTests()
    {
        _databaseName = $"CBOS_Task17_{Guid.NewGuid():N}";
        _connectionString = $"Server=(localdb)\\MSSQLLocalDB;Database={_databaseName};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=30;";

        _restaurantOptions = new DbContextOptionsBuilder<RestaurantDbContext>()
            .UseSqlServer(_connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "Restaurant"))
            .Options;

        _inventoryOptions = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseSqlServer(_connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "Inventory"))
            .Options;
    }

    public async Task InitializeAsync()
    {
        await using var restaurantDb = new RestaurantDbContext(_restaurantOptions);
        await restaurantDb.Database.MigrateAsync();

        await using var inventoryDb = new InventoryDbContext(_inventoryOptions);
        await inventoryDb.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        try
        {
            await using var restaurantDb = new RestaurantDbContext(_restaurantOptions);
            await restaurantDb.Database.EnsureDeletedAsync();
        }
        catch
        {
            // Best-effort cleanup of disposable test DB
        }
    }

    [Fact]
    public async Task CleanDatabase_MigrateAsync_AppliesIsolatedSchemaMigrationHistories()
    {
        await using var db = new RestaurantDbContext(_restaurantOptions);
        var restaurantMigrations = await db.Database.GetAppliedMigrationsAsync();
        Assert.Contains("20261111220000_AddCustomerCompanyOwnership", restaurantMigrations);
        Assert.Contains("20261112010000_PreventCompanyOwnershipReassignment", restaurantMigrations);
        Assert.Contains("20261205101357_AddDeliveryPackingAndCollectionReconciliation", restaurantMigrations);

        await using var invDb = new InventoryDbContext(_inventoryOptions);
        var inventoryMigrations = await invDb.Database.GetAppliedMigrationsAsync();
        Assert.NotEmpty(inventoryMigrations);
    }

    [Fact]
    public async Task CompanyOwnership_ScopesCustomerAndLedgerAndBlocksDirectReassignment()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var accessor = new ExecutionContextAccessor();
        await using var db = new RestaurantDbContext(_restaurantOptions, accessor);
        Customer MakeCustomer(string code) => Customer.Create(EntityCode.Create(code), "Synthetic customer",
            "03000000000", "Fixture address", null, 0m, 500m, null);

        var customerA = MakeCustomer("OWN-A");
        var customerB = MakeCustomer("OWN-B");
        using (accessor.BeginScope(new PlatformExecutionContext { CompanyId = companyA }))
        {
            db.Customers.Add(customerA);
            db.CustomerLedgerEntries.Add(CustomerLedgerEntry.Create(customerA.Id, "OWN-A", "Synthetic sale", 180m, 0m, 180m));
            await db.SaveChangesAsync();
        }

        db.ChangeTracker.Clear();
        using (accessor.BeginScope(new PlatformExecutionContext { CompanyId = companyB }))
        {
            db.Customers.Add(customerB);
            await db.SaveChangesAsync();
            Assert.Equal(customerB.Id, (await db.Customers.SingleAsync()).Id);
            Assert.Empty(await db.CustomerLedgerEntries.ToListAsync());

            // This customer has no ledger rows, so the trigger is the protection that rejects the update.
            var error = await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() =>
                db.Customers.ExecuteUpdateAsync(set => set.SetProperty(c => c.CompanyId, companyA)));
            Assert.Equal(51012, error.Number);
        }

        db.ChangeTracker.Clear();
        Assert.Empty(await db.Customers.ToListAsync());
        using (accessor.BeginScope(new PlatformExecutionContext { CompanyId = companyA }))
        {
            Assert.Equal(customerA.Id, (await db.Customers.SingleAsync()).Id);
            Assert.Equal(companyA, (await db.CustomerLedgerEntries.SingleAsync()).CompanyId);
        }
    }

    [Fact]
    public async Task PaymentIdempotencyKey_UniqueIndex_EnforcedBySqlServer()
    {
        var orderId = OrderId.New();
        var tender = PaymentMethod.Create(PaymentMethodName.Create("Idempotency QA"));
        var methodId = tender.Id;
        var key = $"idem-{Guid.NewGuid():N}";

        await using (var db1 = new RestaurantDbContext(_restaurantOptions))
        {
            db1.PaymentMethods.Add(tender);
            db1.Payments.Add(Payment.Create(orderId, methodId, 25.00m, idempotencyKey: key));
            await db1.SaveChangesAsync();
        }

        await using (var db2 = new RestaurantDbContext(_restaurantOptions))
        {
            db2.Payments.Add(Payment.Create(orderId, methodId, 25.00m, idempotencyKey: key));
            await Assert.ThrowsAsync<DbUpdateException>(() => db2.SaveChangesAsync());
        }

        // Clean-context recovery loads original committed payment
        await using (var db3 = new RestaurantDbContext(_restaurantOptions))
        {
            var repo = new PaymentRepository(db3);
            var existing = await repo.GetByIdempotencyKeyAsync(key);
            Assert.NotNull(existing);
            Assert.Equal(25.00m, existing!.Amount);
        }
    }

    [Fact]
    public async Task ExplicitTransactionRollback_LeavesNoPartialOrderOrOutboxState()
    {
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await using (var setupDb = new RestaurantDbContext(_restaurantOptions))
        {
            setupDb.Orders.Add(order);
            await setupDb.SaveChangesAsync();
        }

        await using (var txDb = new RestaurantDbContext(_restaurantOptions))
        {
            await using var tx = await txDb.Database.BeginTransactionAsync();
            var trackedOrder = await txDb.Orders.FirstAsync(o => o.Id == order.Id);
            trackedOrder.Complete();
            txDb.OutboxMessages.Add(OutboxMessage.Create(
                OutboxMessageType.InventoryPosting,
                "Order",
                order.Id.Value.ToString(),
                order.Id.Value.ToString(),
                "{}",
                $"inv-{order.Id.Value}"));
            await txDb.SaveChangesAsync();

            await tx.RollbackAsync();
        }

        await using (var verifyDb = new RestaurantDbContext(_restaurantOptions))
        {
            var reloaded = await verifyDb.Orders.FirstAsync(o => o.Id == order.Id);
            Assert.Equal(OrderStatus.Open, reloaded.Status);
            Assert.Empty(await verifyDb.OutboxMessages.Where(m => m.AggregateId == order.Id.Value.ToString()).ToListAsync());
        }
    }

    [Fact]
    public async Task ConcurrentInventoryDeductions_WithSqlAppLock_SerializeWithZeroLostUpdates()
    {
        var warehouseId = WarehouseId.New();
        var variantId = ProductVariantId.New();
        var stock = WarehouseStock.Create(warehouseId, variantId, 0m, 500m, allowNegativeStock: false);
        stock.Receive(100m);

        await using (var setupDb = new InventoryDbContext(_inventoryOptions))
        {
            setupDb.WarehouseStocks.Add(stock);
            await setupDb.SaveChangesAsync();
        }

        const int workerCount = 5;
        const decimal deductPerWorker = 3m;

        var tasks = Enumerable.Range(0, workerCount).Select(async i =>
        {
            await using var db = new InventoryDbContext(_inventoryOptions);
            var uow = new Clovent.Inventory.Infrastructure.Persistence.UnitOfWork(db);
            var stockRepo = new WarehouseStockRepository(db);
            var txRepo = new InventoryTransactionRepository(db);

            await uow.ExecuteStockMovementAtomicallyAsync(
                warehouseId.Value,
                variantId.Value,
                async ct =>
                {
                    var currentStock = await stockRepo.GetByIdAsync(stock.Id, ct)
                        ?? throw new InvalidOperationException("Stock missing");
                    currentStock.Issue(deductPerWorker);
                    await txRepo.AddAsync(
                        InventoryTransaction.Create(
                            warehouseId,
                            variantId,
                            InventoryTransactionType.Issue,
                            deductPerWorker,
                            "Order",
                            Guid.NewGuid(),
                            $"Concurrent-{i}"),
                        ct);
                    return true;
                },
                _ => Task.FromResult(false));
        });

        await Task.WhenAll(tasks);

        await using (var verifyDb = new InventoryDbContext(_inventoryOptions))
        {
            var finalStock = await verifyDb.WarehouseStocks.FirstAsync(s => s.Id == stock.Id);
            var txCount = await verifyDb.InventoryTransactions.CountAsync(t => t.ProductVariantId == variantId);
            Assert.Equal(100m - (workerCount * deductPerWorker), finalStock.QuantityOnHand);
            Assert.Equal(workerCount, txCount);
        }
    }

    [Fact]
    public async Task ConcurrentDuplicateInventoryDeduction_SameReference_DeduplicatedByUniqueIndex()
    {
        var warehouseId = WarehouseId.New();
        var variantId = ProductVariantId.New();
        var orderId = Guid.NewGuid();
        var stock = WarehouseStock.Create(warehouseId, variantId, 0m, 500m, allowNegativeStock: false);
        stock.Receive(100m);

        await using (var setupDb = new InventoryDbContext(_inventoryOptions))
        {
            setupDb.WarehouseStocks.Add(stock);
            await setupDb.SaveChangesAsync();
        }

        var tasks = Enumerable.Range(0, 2).Select(async _ =>
        {
            await using var db = new InventoryDbContext(_inventoryOptions);
            var uow = new Clovent.Inventory.Infrastructure.Persistence.UnitOfWork(db);
            var stockRepo = new WarehouseStockRepository(db);
            var txRepo = new InventoryTransactionRepository(db);

            return await uow.ExecuteStockMovementAtomicallyAsync(
                warehouseId.Value,
                variantId.Value,
                async ct =>
                {
                    var existing = await txRepo.GetByReferenceAsync("Order", orderId, ct);
                    if (existing.Any(t => t.WarehouseId == warehouseId && t.ProductVariantId == variantId && t.TransactionType == InventoryTransactionType.Issue))
                    {
                        return "recovered-precheck";
                    }

                    var currentStock = await stockRepo.GetByIdAsync(stock.Id, ct)!;
                    currentStock!.Issue(5m);
                    await txRepo.AddAsync(
                        InventoryTransaction.Create(warehouseId, variantId, InventoryTransactionType.Issue, 5m, "Order", orderId, "Order"),
                        ct);
                    return "issued";
                },
                _ => Task.FromResult("recovered-unique-index"));
        });

        var results = await Task.WhenAll(tasks);

        await using (var verifyDb = new InventoryDbContext(_inventoryOptions))
        {
            var finalStock = await verifyDb.WarehouseStocks.FirstAsync(s => s.Id == stock.Id);
            var txCount = await verifyDb.InventoryTransactions.CountAsync(t => t.ReferenceId == orderId);
            Assert.Equal(95m, finalStock.QuantityOnHand);
            Assert.Equal(1, txCount);
            Assert.Contains("issued", results);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public async Task Task08_PersistedJournalReplay_RecoversReceiptAndPostsSalePaymentAndStockOnce(bool includesFoodHeating)
    {
        var warehouseId = WarehouseId.New();
        var variantId = ProductVariantId.New();
        var branchId = Guid.NewGuid();
        var recordedAt = DateTimeOffset.UtcNow;
        var transactionId = Guid.NewGuid();
        const string terminal = "TASK08-POS";
        const string cashier = "Synthetic cashier";
        const string receiptNumber = "TASK08-0001";
        const decimal cupPrice = 125m;
        const decimal heatingPrice = 30m;
        const decimal heatingTax = 1.50m;
        var serviceVariantId = ProductVariantId.New();
        var line = new EmergencyTransactionLine(variantId.Value, "TASK08-CUP", "Test cup",
            1m, cupPrice, cupPrice, null, 0m, 0m, false, 0m, "Purchased");
        var heating = new EmergencyTransactionLine(serviceVariantId.Value, "TASK08-HEAT", "Food Heating",
            1m, heatingPrice, heatingPrice, null, 5m, heatingTax, false, 0m, "Service");
        var subtotal = cupPrice + (includesFoodHeating ? heatingPrice : 0m);
        var tax = includesFoodHeating ? heatingTax : 0m;
        var total = subtotal + tax;
        var transaction = new EmergencyTransaction
        {
            TransactionId = transactionId,
            SequenceNumber = 1,
            PreviousTransactionHash = EmergencyTransaction.GenesisHash,
            TimestampUtc = recordedAt,
            TerminalId = terminal,
            BranchId = branchId,
            WarehouseId = warehouseId.Value,
            CashierId = Guid.NewGuid(),
            CashierName = cashier,
            OrderSnapshot = new EmergencyOrderSnapshot("TakeAway", null, null,
                includesFoodHeating ? [line, heating] : [line], subtotal,
                tax, 0m, 0m, total, "Synthetic sale", null, 0m, "PKR", "TASK-08"),
            PaymentType = "Cash",
            AmountTendered = total,
            ChangeGiven = 0m,
            Checksum = EmergencyTransaction.ComputeChecksum(transactionId, 1, recordedAt,
                terminal, branchId, warehouseId.Value, cashier, total, "Cash"),
            HmacSignature = EmergencyTransaction.ComputeHmacSignature(transactionId, 1, EmergencyTransaction.GenesisHash,
                recordedAt, terminal, branchId, warehouseId.Value, cashier, total, "Cash"),
            LocalReceiptNumber = receiptNumber,
            ReconciliationStatus = ReconciliationStatus.PendingReplay
        };

        await using (var setupRestaurant = new RestaurantDbContext(_restaurantOptions))
        {
            setupRestaurant.PaymentMethods.Add(PaymentMethod.Create(PaymentMethodName.Create("Cash")));
            await setupRestaurant.SaveChangesAsync();
        }

        await using (var setupInventory = new InventoryDbContext(_inventoryOptions))
        {
            var stock = WarehouseStock.Create(warehouseId, variantId, 0m, 100m, allowNegativeStock: false);
            stock.Receive(10m);
            setupInventory.WarehouseStocks.Add(stock);
            if (includesFoodHeating)
            {
                // A legacy stock row proves the service is excluded even when stock could be issued.
                var serviceStock = WarehouseStock.Create(warehouseId, serviceVariantId, 0m, 100m, allowNegativeStock: false);
                serviceStock.Receive(8m);
                setupInventory.WarehouseStocks.Add(serviceStock);
            }
            await setupInventory.SaveChangesAsync();
        }

        var path = Path.GetTempFileName();
        try
        {
            await new ProtectedContinuityJournalStore(path, DataProtectionScope.CurrentUser).AppendAsync(transaction);

            var journal = new ProtectedContinuityJournalStore(path, DataProtectionScope.CurrentUser);
            var first = await ReplayAsync(journal);
            Assert.Equal(1, first.SuccessCount);
            Assert.Empty(first.Errors);

            // Exercise payment idempotency even when the original pending journal
            // entry survives, as it would after a crash before journal acknowledgement.
            transaction.ReconciliationStatus = ReconciliationStatus.PendingReplay;
            await journal.UpdateAsync(transaction);
            var retry = await ReplayAsync(new ProtectedContinuityJournalStore(path, DataProtectionScope.CurrentUser));
            Assert.Equal(1, retry.DuplicateIgnoredCount);
            Assert.Equal(0, retry.SuccessCount);
            Assert.Empty(retry.Errors);

            await using var restaurant = new RestaurantDbContext(_restaurantOptions);
            var order = await restaurant.Orders.SingleAsync();
            var payment = await restaurant.Payments.SingleAsync();
            Assert.Equal(total, payment.Amount);
            Assert.Equal(order.Id, payment.OrderId);
            Assert.Equal($"emergency:{transactionId}", payment.IdempotencyKey);
            Assert.Contains(receiptNumber, order.Notes);

            var receipt = JsonSerializer.Deserialize<ReceiptSnapshot>(Assert.IsType<string>(order.ReceiptSnapshotJson));
            Assert.NotNull(receipt);
            Assert.Equal(recordedAt, receipt.CompletedAtUtc);
            Assert.Equal(cashier, receipt.CashierName);
            Assert.Equal(terminal, receipt.TerminalName);
            Assert.Equal(total, receipt.GrandTotal);
            Assert.Equal(tax, receipt.TaxTotal);
            Assert.Equal(includesFoodHeating ? 2 : 1, receipt.Items.Count);
            var item = Assert.Single(receipt.Items, item => item.ProductVariantId == variantId.Value);
            Assert.Equal((line.Sku, line.Name, line.Quantity, line.UnitPrice, line.TaxAmount),
                (item.Sku, item.Name, item.Quantity, item.UnitPrice, item.TaxAmount));
            if (includesFoodHeating)
            {
                var service = Assert.Single(receipt.Items, item => item.ProductVariantId == serviceVariantId.Value);
                Assert.Equal((heating.Name, heating.UnitPrice, heating.TaxRatePercentage, heating.TaxAmount),
                    (service.Name, service.UnitPrice, service.TaxRatePercentage, service.TaxAmount));
            }
            Assert.Equal(new ReceiptSnapshotPayment(total, "Cash"), Assert.Single(receipt.Payments));

            var outbox = await restaurant.OutboxMessages.SingleAsync(m => m.MessageType == OutboxMessageType.InventoryPosting);
            var config = new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:Default"] = _connectionString }).Build();
            var services = new ServiceCollection().AddLogging();
            services.AddApplication(config);
            services.AddInfrastructure(config);
            services.AddPersistence(config);
            await using var provider = services.BuildServiceProvider();
            for (var attempt = 0; attempt < 2; attempt++)
            {
                await using var scope = provider.CreateAsyncScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                await new InventoryPostingOutboxHandler(mediator, NullLogger<InventoryPostingOutboxHandler>.Instance)
                    .HandleAsync(outbox, CancellationToken.None);
            }

            await using var inventory = new InventoryDbContext(_inventoryOptions);
            var movement = await inventory.InventoryTransactions.SingleAsync();
            Assert.Equal(order.Id.Value, movement.ReferenceId);
            Assert.Equal(InventoryTransactionType.Issue, movement.TransactionType);
            Assert.Equal(1m, movement.Quantity);
            Assert.Equal(variantId, movement.ProductVariantId);
            var stocks = await inventory.WarehouseStocks.ToListAsync();
            Assert.Equal(9m, Assert.Single(stocks, stock => stock.ProductVariantId == variantId).QuantityOnHand);
            if (includesFoodHeating)
                Assert.Equal(8m, Assert.Single(stocks, stock => stock.ProductVariantId == serviceVariantId).QuantityOnHand);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private async Task<EmergencyReplayResult> ReplayAsync(IContinuityJournalStore journal)
    {
        await using var db = new RestaurantDbContext(_restaurantOptions);
        return await new EmergencyJournalReplayer(journal, new OrderRepository(db), new OrderLineRepository(db),
            new PaymentRepository(db), new PaymentMethodRepository(db),
            new Clovent.Restaurant.Infrastructure.Persistence.UnitOfWork(db), new OutboxRepository(db))
            .ReplayPendingAsync();
    }

    [Fact]
    public async Task RestaurantWorkflow_DeliveryPackingRoundTripsWithoutChangingDeliveryFee()
    {
        await using var provider = CreateRestaurantServices();
        Guid orderId;
        await using (var scope = provider.CreateAsyncScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var order = await mediator.Send(new CreateOrderCommand(OrderType.Delivery, Guid.NewGuid(),
                OrderSource: OrderSource.Phone, DeliveryCustomerName: "Test customer", DeliveryPhone: "03000000000",
                DeliveryAddress: "Fixture address", DeliveryFee: 100m, DeliveryPacking: true));
            orderId = order.OrderId;
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            Assert.True((await mediator.Send(new GetOrderByIdQuery(orderId))).DeliveryPacking);
            await mediator.Send(new UpdateDeliveryDetailsCommand(orderId, OrderSource.Phone, "Test customer",
                "03000000000", "Fixture address", null, 100m, DeliveryStatus: DeliveryStatus.Preparing));
            Assert.True((await mediator.Send(new GetOrderByIdQuery(orderId))).DeliveryPacking);
            await mediator.Send(new UpdateDeliveryDetailsCommand(orderId, OrderSource.Phone, "Test customer",
                "03000000000", "Fixture address", null, 100m, DeliveryPacking: false));
        }

        await using var verify = new RestaurantDbContext(_restaurantOptions);
        var saved = await verify.Orders.SingleAsync();
        Assert.False(saved.DeliveryPacking);
        Assert.Equal(DeliveryStatus.Preparing, saved.DeliveryStatus);
        Assert.Equal(100m, saved.DeliveryFee);
        Assert.Single(await verify.ServiceCharges.ToListAsync());
    }

    [Fact]
    public async Task RestaurantWorkflow_PartialCollectionRetryReconcilesCustomerShiftAndBusinessDayOnce()
    {
        var warehouseId = WarehouseId.New();
        var branchId = BranchId.New();
        var cashierId = UserId.New();
        var shift = Shift.Open(1, branchId, warehouseId, TerminalId.New(), cashierId, "Test cashier", 50m);
        var customer = Customer.Create(EntityCode.Create("SHOP1"), "Test shop", "03000000000", "Fixture address",
            null, 0m, 500m, null, shopNo: "1");
        var companyId = Guid.NewGuid();
        customer.AssignCompany(companyId);
        var credit = PaymentMethod.Create(PaymentMethodName.Create("On Account"));
        var order = Order.Create(OrderType.TakeAway, warehouseId, null);
        order.SetCustomer(customer.Id);
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 180m, 0m, false, null);
        order.AddOrderLine(line.Id);
        await using (var setup = new RestaurantDbContext(_restaurantOptions))
        {
            setup.AddRange(shift, customer, credit, order, line);
            setup.PaymentMethods.Add(PaymentMethod.Create(PaymentMethodName.Create("Cash")));
            await setup.SaveChangesAsync();
        }

        await using var provider = CreateRestaurantServices(new CollectionFixtureScope());
        var context = provider.GetRequiredService<IExecutionContextAccessor>();
        using var operation = context.BeginScope(new PlatformExecutionContext { CompanyId = companyId, BranchId = branchId.Value });
        async Task<T> Invoke<T>(IRequest<T> request)
        {
            await using var scope = provider.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request);
        }

        await Invoke(new RecordPaymentCommand(order.Id.Value, credit.Id.Value, 180m,
            ShiftId: shift.Id.Value, IdempotencyKey: "workflow-credit"));
        await using (var completion = new RestaurantDbContext(_restaurantOptions))
        {
            (await completion.Orders.SingleAsync()).Complete();
            await completion.SaveChangesAsync();
        }

        var collection = new RecordCustomerPaymentCommand(customer.Id.Value, 60m, "Cash",
            ShiftId: shift.Id.Value, CollectionAttemptId: Guid.NewGuid());
        var first = await Invoke(collection);
        Assert.Equal(180m, first.OutstandingBefore);
        Assert.Equal(120m, first.OutstandingAfter);
        Assert.Equal(first, await Invoke(collection));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Invoke(collection with { AmountReceived = 61m }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Invoke(collection with { CustomerId = Guid.NewGuid() }));
        await Invoke(new CloseShiftCommand(shift.Id.Value, 110m));
        Assert.Equal(first, await Invoke(collection));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Invoke(collection with { CollectionAttemptId = Guid.NewGuid() }));

        var date = provider.GetRequiredService<IBusinessDateProvider>().GetCurrentBusinessDate();
        var summary = await Invoke(new GetBusinessDaySummaryQuery(branchId.Value, date));
        Assert.Equal(60m, summary.CustomerCollections);
        Assert.Equal(180m, summary.TotalSales);
        Assert.Equal(0m, summary.CashSales);
        Assert.Equal(110m, Assert.Single(summary.ClosedShifts).ExpectedCash);
        await Invoke(new CloseBusinessDayCommand(branchId.Value, date, cashierId.Value, "Test cashier"));

        await using var verify = new RestaurantDbContext(_restaurantOptions);
        Assert.Equal(120m, (await verify.Customers.SingleAsync()).OutstandingBalance);
        Assert.Single(await verify.Payments.ToListAsync());
        Assert.Single(await verify.CustomerLedgerEntries.Where(e => e.CollectionAttemptId != null).ToListAsync());
        Assert.Single(await verify.CustomerPaymentAllocations.ToListAsync());
        Assert.Equal(60m, (await verify.BusinessDayCloses.SingleAsync()).CustomerCollections);
    }

    // The fixture tests relational collection behavior without provisioning a separate Identity hierarchy.
    private sealed class CollectionFixtureScope : IFinancialCompanyScope
    {
        public Task<Guid> AuthorizeOrderAsync(Guid orderId, Guid? claimedBranch, CancellationToken cancellationToken,
            Guid? shiftId = null, Guid? organizationId = null) => Task.FromResult(Guid.Empty);

        public Task RequireOpenDrawerAsync(Guid shiftId, Guid? warehouseId, CancellationToken cancellationToken)
        {
            Assert.NotEqual(Guid.Empty, shiftId);
            return Task.CompletedTask;
        }

        public Task AuthorizeCollectionAsync(Guid customerId, Guid? shiftId, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task AuthorizeWarehouseAsync(Guid warehouseId, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private ServiceProvider CreateRestaurantServices(IFinancialCompanyScope? financialScope = null)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:Default"] = _connectionString }).Build();
        var services = new ServiceCollection().AddLogging();
        if (financialScope is not null)
            services.AddSingleton(financialScope);
        Clovent.Restaurant.Application.DependencyInjection.ApplicationServiceCollectionExtensions.AddApplication(services, config);
        Clovent.Restaurant.Infrastructure.DependencyInjection.InfrastructureServiceCollectionExtensions.AddInfrastructure(services, config);
        Clovent.Restaurant.Infrastructure.DependencyInjection.PersistenceServiceCollectionExtensions.AddPersistence(services, config);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Task12_OrderKitchenTicketAndTableState_PersistAcrossContextRestart()
    {
        var diningArea = DiningArea.Create(Clovent.Identity.Branches.BranchId.New(), Clovent.Restaurant.DiningAreas.ValueObjects.DiningAreaName.Create("Main Hall"));
        var table = Table.Create(diningArea.Id, EntityCode.Create("T-17"), 4);
        table.Occupy();
        var order = Order.Create(OrderType.DineIn, WarehouseId.New(), table.Id);
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 15.00m, 16m, false, "No spice");
        order.AddOrderLine(line.Id);
        var ticket = KitchenTicket.Create(order.Id, [line.Id]);

        await using (var db1 = new RestaurantDbContext(_restaurantOptions))
        {
            db1.DiningAreas.Add(diningArea);
            db1.Tables.Add(table);
            db1.Orders.Add(order);
            db1.OrderLines.Add(line);
            db1.KitchenTickets.Add(ticket);
            await db1.SaveChangesAsync();
        }

        // Context 2 simulates application restart
        await using (var db2 = new RestaurantDbContext(_restaurantOptions))
        {
            var loadedOrder = await db2.Orders.FirstAsync(o => o.Id == order.Id);
            var loadedTicket = await db2.KitchenTickets.FirstAsync(t => t.Id == ticket.Id);
            var loadedTable = await db2.Tables.FirstAsync(t => t.Id == table.Id);

            Assert.Equal(OrderStatus.Open, loadedOrder.Status);
            Assert.Equal(KitchenTicketStatus.New, loadedTicket.Status);
            Assert.Equal(TableOccupancyStatus.Occupied, loadedTable.OccupancyStatus);

            loadedOrder.Cancel("Customer left");
            loadedTicket.Cancel();
            loadedTable.Vacate();
            await db2.SaveChangesAsync();
        }

        await using (var db3 = new RestaurantDbContext(_restaurantOptions))
        {
            var loadedOrder = await db3.Orders.FirstAsync(o => o.Id == order.Id);
            var loadedTicket = await db3.KitchenTickets.FirstAsync(t => t.Id == ticket.Id);
            var loadedTable = await db3.Tables.FirstAsync(t => t.Id == table.Id);

            Assert.Equal(OrderStatus.Cancelled, loadedOrder.Status);
            Assert.Equal(KitchenTicketStatus.Cancelled, loadedTicket.Status);
            Assert.Equal(TableOccupancyStatus.Available, loadedTable.OccupancyStatus);
        }
    }
}
