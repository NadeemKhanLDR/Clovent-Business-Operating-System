using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.Tables;

namespace Clovent.Restaurant.Orders;

/// <summary>Persistence contract for <see cref="Order"/> aggregates.</summary>
public interface IOrderRepository
{
    /// <summary>Retrieves an order by identity, or <see langword="null"/> if none exists.</summary>
    Task<Order?> GetByIdAsync(OrderId id, CancellationToken cancellationToken = default);

    /// <summary>Retrieves every order currently open or held at the given table (in practice zero or one).</summary>
    Task<IReadOnlyCollection<Order>> GetOpenOrHeldByTableIdAsync(TableId tableId, CancellationToken cancellationToken = default);

    /// <summary>Retrieves identities of all tables that currently have an open or held dine-in order.</summary>
    Task<IReadOnlySet<TableId>> GetActiveTableIdsAsync(CancellationToken cancellationToken = default);

    /// <summary>Retrieves every order whose status is <see cref="OrderStatus.Open"/> - the Running Orders screen's data source.</summary>
    Task<IReadOnlyCollection<Order>> GetOpenAsync(CancellationToken cancellationToken = default);

    /// <summary>Retrieves every order whose status is <see cref="OrderStatus.Held"/> - the Hold Orders screen's data source.</summary>
    Task<IReadOnlyCollection<Order>> GetHeldAsync(CancellationToken cancellationToken = default);

    /// <summary>Retrieves every order, regardless of status.</summary>
    Task<IReadOnlyCollection<Order>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Retrieves every order associated with a customer.</summary>
    Task<IReadOnlyCollection<Order>> GetByCustomerIdAsync(CustomerId customerId, CancellationToken cancellationToken = default);

    /// <summary>Adds a newly-created order.</summary>
    Task AddAsync(Order order, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves completed or voided orders for a warehouse whose <see cref="Order.UpdatedAtUtc"/>
    /// is at or after <paramref name="fromUtc"/>, untracked for read-only reporting.
    /// </summary>
    /// <remarks>
    /// Does not filter by <c>CreatedAtUtc &lt;= toUtc</c> because Continuity-replayed offline orders
    /// can carry a replay-time <c>CreatedAtUtc</c> later than their frozen <c>CompletedAtUtc</c>.
    /// </remarks>
    async Task<IReadOnlyCollection<Order>> GetByWarehouseAndDateWindowReadOnlyAsync(
        WarehouseId warehouseId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        var all = await GetAllAsync(cancellationToken).ConfigureAwait(false);
        return all.Where(o => o.WarehouseId == warehouseId
                && (o.Status == OrderStatus.Completed || o.Status == OrderStatus.Voided)
                && o.UpdatedAtUtc >= fromUtc)
            .ToList();
    }

    /// <summary>Retrieves completed orders whose <see cref="Order.UpdatedAtUtc"/> falls in [<paramref name="fromUtc"/>, <paramref name="toUtc"/>], untracked.</summary>
    async Task<IReadOnlyCollection<Order>> GetCompletedByUpdatedRangeReadOnlyAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        var all = await GetAllAsync(cancellationToken).ConfigureAwait(false);
        return all.Where(o => o.Status == OrderStatus.Completed
                && o.UpdatedAtUtc >= fromUtc
                && o.UpdatedAtUtc <= toUtc)
            .ToList();
    }

    /// <summary>Searches orders by order number substring (most recent first), untracked and capped at <paramref name="take"/>.</summary>
    async Task<IReadOnlyCollection<Order>> SearchByOrderNumberReadOnlyAsync(
        string term,
        int take,
        CancellationToken cancellationToken = default)
    {
        var all = await GetAllAsync(cancellationToken).ConfigureAwait(false);
        return all.Where(o => o.OrderNumber.Value.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(take)
            .ToList();
    }

    /// <summary>Retrieves orders matching the specified identities, untracked.</summary>
    async Task<IReadOnlyCollection<Order>> GetByIdsReadOnlyAsync(
        IEnumerable<OrderId> ids,
        CancellationToken cancellationToken = default)
    {
        var results = new List<Order>();
        foreach (var id in ids.Distinct())
        {
            var order = await GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
            if (order is not null) results.Add(order);
        }
        return results;
    }
}
