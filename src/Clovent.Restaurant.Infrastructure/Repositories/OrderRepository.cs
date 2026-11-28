using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.Infrastructure.Persistence;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Tables;
using Microsoft.EntityFrameworkCore;

namespace Clovent.Restaurant.Infrastructure.Repositories;

/// <summary>EF Core implementation of <see cref="IOrderRepository"/>.</summary>
public sealed class OrderRepository(RestaurantDbContext dbContext) : IOrderRepository
{
    /// <inheritdoc/>
    public async Task<Order?> GetByIdAsync(OrderId id, CancellationToken cancellationToken = default)
    {
        var tracked = dbContext.Orders.Local.FirstOrDefault(o => o.Id == id);
        if (tracked is not null && dbContext.Entry(tracked).State == EntityState.Unchanged)
        {
            // A screen can outlive a completion in another scope. EF identity
            // resolution otherwise returns its old Open aggregate even when the
            // SELECT sees a Completed row. Preserve actual in-flight mutations.
            await dbContext.Entry(tracked).ReloadAsync(cancellationToken).ConfigureAwait(false);
        }
        return await dbContext.Orders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<Order>> GetOpenOrHeldByTableIdAsync(TableId tableId, CancellationToken cancellationToken = default) =>
        await dbContext.Orders.Where(o => o.TableId == tableId && (o.Status == OrderStatus.Open || o.Status == OrderStatus.Held)).ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public async Task<IReadOnlySet<TableId>> GetActiveTableIdsAsync(CancellationToken cancellationToken = default)
    {
        var ids = await dbContext.Orders
            .Where(o => o.TableId != null && (o.Status == OrderStatus.Open || o.Status == OrderStatus.Held))
            .Select(o => o.TableId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return ids.ToHashSet();
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<Order>> GetOpenAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Orders
            .Where(o => o.Status == OrderStatus.Open && dbContext.OrderLines.Any(l => l.OrderId == o.Id && !l.IsVoided && l.Quantity > 0))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<Order>> GetHeldAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Orders
            .Where(o => o.Status == OrderStatus.Held && dbContext.OrderLines.Any(l => l.OrderId == o.Id && !l.IsVoided && l.Quantity > 0))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<Order>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Orders.ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<Order>> GetByCustomerIdAsync(CustomerId customerId, CancellationToken cancellationToken = default) =>
        await dbContext.Orders
            .Where(o => o.CustomerId == customerId)
            .OrderBy(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    /// <inheritdoc/>
    public async Task AddAsync(Order order, CancellationToken cancellationToken = default) =>
        await dbContext.Orders.AddAsync(order, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<Order>> GetByWarehouseAndDateWindowReadOnlyAsync(
        WarehouseId warehouseId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.IsSqlServer())
        {
            return await dbContext.Orders
                .AsNoTracking()
                .Where(o => o.WarehouseId == warehouseId
                    && (o.Status == OrderStatus.Completed || o.Status == OrderStatus.Voided)
                    && o.UpdatedAtUtc >= fromUtc)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        var rows = await dbContext.Orders
            .AsNoTracking()
            .Where(o => o.WarehouseId == warehouseId
                && (o.Status == OrderStatus.Completed || o.Status == OrderStatus.Voided))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return rows.Where(o => o.UpdatedAtUtc >= fromUtc).ToList();
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<Order>> GetCompletedByUpdatedRangeReadOnlyAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.IsSqlServer())
        {
            return await dbContext.Orders
                .AsNoTracking()
                .Where(o => o.Status == OrderStatus.Completed
                    && o.UpdatedAtUtc >= fromUtc
                    && o.UpdatedAtUtc <= toUtc)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        var rows = await dbContext.Orders
            .AsNoTracking()
            .Where(o => o.Status == OrderStatus.Completed)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return rows.Where(o => o.UpdatedAtUtc >= fromUtc && o.UpdatedAtUtc <= toUtc).ToList();
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<Order>> SearchByOrderNumberReadOnlyAsync(
        string term,
        int take,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.IsSqlServer())
        {
            var pattern = BatchQueryHelper.EscapeLikePattern(term);
            return await dbContext.Orders
                .FromSqlInterpolated($"SELECT TOP ({take}) * FROM [Restaurant].[Orders] WHERE [OrderNumber] LIKE {pattern} ORDER BY [CreatedAtUtc] DESC")
                .AsNoTracking()
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        var all = await dbContext.Orders.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        return all.Where(o => o.OrderNumber.Value.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(take)
            .ToList();
    }

    /// <inheritdoc/>
    public Task<IReadOnlyCollection<Order>> GetByIdsReadOnlyAsync(
        IEnumerable<OrderId> ids,
        CancellationToken cancellationToken = default) =>
        BatchQueryHelper.QueryInChunksAsync(
            ids,
            (chunk, ct) => dbContext.Orders.AsNoTracking().Where(o => chunk.Contains(o.Id)).ToListAsync(ct),
            cancellationToken);
}
