using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Catalog.Variants;
using Clovent.Identity.Application.Authorization;
using Clovent.Inventory.Adjustments;
using Clovent.Inventory.Application;
using Clovent.Inventory.Application.Adjustments.Commands;
using Clovent.Inventory.Application.WarehouseStocks.Commands;
using Clovent.Inventory.Infrastructure.Persistence;
using Clovent.Inventory.Infrastructure.Repositories;
using Clovent.Inventory.Transactions;
using Clovent.Inventory.WarehouseStocks;
using Clovent.MasterData.Warehouses;
using Clovent.Platform.Execution;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clovent.Inventory.Infrastructure.Tests.Adjustments;

/// <summary>
/// TASK-37B (P0): Verifies ApplyStockAdjustmentCommandHandler atomicity, concurrency safety
/// (no lost updates under concurrent SQL Server execution), idempotency, and rollback on failure.
/// </summary>
public sealed class AtomicStockAdjustmentSqlServerTests
{
    private sealed class StockAdjustmentPolicy(Guid actorId) : IFeatureAuthorizationPolicy
    {
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(userId == actorId && featureCode == "stockadjustments.apply");
    }

    private sealed class FailingTransactionRepository(IInventoryTransactionRepository inner) : IInventoryTransactionRepository
    {
        public Task<InventoryTransaction?> GetByIdAsync(InventoryTransactionId id, CancellationToken ct = default) => inner.GetByIdAsync(id, ct);
        public Task<IReadOnlyCollection<InventoryTransaction>> GetByWarehouseIdAsync(WarehouseId warehouseId, CancellationToken ct = default) => inner.GetByWarehouseIdAsync(warehouseId, ct);
        public Task<IReadOnlyCollection<InventoryTransaction>> GetByProductVariantIdAsync(ProductVariantId productVariantId, CancellationToken ct = default) => inner.GetByProductVariantIdAsync(productVariantId, ct);
        public Task<IReadOnlyCollection<InventoryTransaction>> GetByReferenceAsync(string referenceType, Guid referenceId, CancellationToken ct = default) => inner.GetByReferenceAsync(referenceType, referenceId, ct);
        public Task<IReadOnlyCollection<InventoryTransaction>> GetRecentAsync(int count = 50, CancellationToken ct = default) => inner.GetRecentAsync(count, ct);

        public Task AddAsync(InventoryTransaction transaction, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Simulated ledger persistence failure.");
    }

    [Fact]
    public async Task DisposableSqlServer_ConcurrentAdjustments_PreventLostUpdates_AndSupportIdempotentRetryAndRollback()
    {
        var dbName = $"CBOS_Disposable_AdjConc_{Guid.NewGuid():N}";
        var cs = $"Server=.;Database={dbName};Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True;";
        var masterCs = "Server=.;Database=master;Integrated Security=True;TrustServerCertificate=True;";

        try
        {
            await using (var initDb = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlServer(cs).Options))
            {
                await initDb.Database.EnsureCreatedAsync();
                await initDb.Database.ExecuteSqlRawAsync("""
                    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InventoryTransactions_Reference_Deduplication' AND object_id = OBJECT_ID(N'[Inventory].[InventoryTransactions]'))
                    BEGIN
                        CREATE UNIQUE INDEX [IX_InventoryTransactions_Reference_Deduplication]
                        ON [Inventory].[InventoryTransactions] ([ReferenceType], [ReferenceId], [WarehouseId], [ProductVariantId])
                        WHERE [ReferenceType] IS NOT NULL AND [ReferenceId] IS NOT NULL;
                    END
                    """);
            }

            var services = new ServiceCollection();
            var actorId = Guid.NewGuid();
            var accessor = new ExecutionContextAccessor();
            using var actorScope = accessor.BeginScope(new PlatformExecutionContext { UserId = actorId });
            services.AddSingleton<IExecutionContextAccessor>(accessor);
            services.AddSingleton<IFeatureAuthorizationPolicy>(new StockAdjustmentPolicy(actorId));
            services.AddDbContext<InventoryDbContext>(o => o.UseSqlServer(cs));
            services.AddScoped<IWarehouseStockRepository, WarehouseStockRepository>();
            services.AddScoped<IInventoryTransactionRepository, InventoryTransactionRepository>();
            services.AddScoped<IStockAdjustmentRepository, StockAdjustmentRepository>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(UnitOfWorkBehavior<,>));
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ApplyStockAdjustmentCommand).Assembly));

            await using var provider = services.BuildServiceProvider();

            var warehouseId = Guid.NewGuid();
            var variantId = Guid.NewGuid();

            // 1. Seed initial stock = 100.0000 and 6 pending adjustments (-2, -3, +5, -1, -4, +10 => net +5 => 105)
            var adjIds = new List<Guid>();
            using (var seedScope = provider.CreateScope())
            {
                var med = seedScope.ServiceProvider.GetRequiredService<IMediator>();
                await med.Send(new OpenOrReceiveStockCommand(warehouseId, variantId, 100m, "Opening"));
                var specs = new (StockAdjustmentType Type, decimal Qty)[]
                {
                    (StockAdjustmentType.Decrease, 2m),
                    (StockAdjustmentType.Decrease, 3m),
                    (StockAdjustmentType.Increase, 5m),
                    (StockAdjustmentType.Decrease, 1m),
                    (StockAdjustmentType.Decrease, 4m),
                    (StockAdjustmentType.Increase, 10m)
                };
                foreach (var (type, qty) in specs)
                {
                    var dto = await med.Send(new CreateStockAdjustmentCommand(warehouseId, variantId, type, qty, $"Concurrent {type} {qty}"));
                    adjIds.Add(dto.StockAdjustmentId);
                }
            }

            // 2. Apply all 6 adjustments concurrently across separate DI scopes
            var tasks = adjIds.Select(id => Task.Run(async () =>
            {
                using var s = provider.CreateScope();
                var med = s.ServiceProvider.GetRequiredService<IMediator>();
                return await med.Send(new ApplyStockAdjustmentCommand(id));
            })).ToArray();

            var results = await Task.WhenAll(tasks);
            Assert.All(results, r => Assert.Equal("Applied", r.Status));

            // 3. Re-applying an already-committed adjustment is idempotent (no double-mutation)
            using (var retryScope = provider.CreateScope())
            {
                var med = retryScope.ServiceProvider.GetRequiredService<IMediator>();
                var retried = await med.Send(new ApplyStockAdjustmentCommand(adjIds[0]));
                Assert.Equal("Applied", retried.Status);
            }

            // 4. Rollback test: if ledger persistence fails, stock and adjustment remain unchanged
            Guid rollbackAdjId;
            using (var createScope = provider.CreateScope())
            {
                var med = createScope.ServiceProvider.GetRequiredService<IMediator>();
                var dto = await med.Send(new CreateStockAdjustmentCommand(warehouseId, variantId, StockAdjustmentType.Decrease, 7m, "Should rollback"));
                rollbackAdjId = dto.StockAdjustmentId;
            }

            await using (var failDb = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlServer(cs).Options))
            {
                var failHandler = new ApplyStockAdjustmentCommandHandler(
                    new StockAdjustmentRepository(failDb),
                    new WarehouseStockRepository(failDb),
                    new FailingTransactionRepository(new InventoryTransactionRepository(failDb)),
                    new UnitOfWork(failDb),
                    serviceProvider: provider);

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    failHandler.Handle(new ApplyStockAdjustmentCommand(rollbackAdjId), CancellationToken.None));
            }

            // Verify final database state: 105.0000 stock, 6 adjustment transactions, rollbackAdj still Pending
            await using var verifyDb = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlServer(cs).Options);
            var finalStock = await verifyDb.WarehouseStocks.AsNoTracking()
                .SingleAsync(s => s.WarehouseId == new WarehouseId(warehouseId) && s.ProductVariantId == new ProductVariantId(variantId));
            Assert.Equal(105.0000m, finalStock.QuantityOnHand);

            var adjTxs = await verifyDb.InventoryTransactions.AsNoTracking()
                .Where(t => t.TransactionType == InventoryTransactionType.Adjustment)
                .ToListAsync();
            Assert.Equal(6, adjTxs.Count);

            var unapplied = await verifyDb.StockAdjustments.AsNoTracking()
                .SingleAsync(a => a.Id == new StockAdjustmentId(rollbackAdjId));
            Assert.Equal(StockAdjustmentStatus.Pending, unapplied.Status);
        }
        finally
        {
            await using var masterConn = new SqlConnection(masterCs);
            await masterConn.OpenAsync();
            await using var dropCmd = masterConn.CreateCommand();
            dropCmd.CommandText = $"""
                IF DB_ID(N'{dbName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{dbName}];
                END
                """;
            await dropCmd.ExecuteNonQueryAsync();
        }
    }
}
