using Clovent.Restaurant.Orders;

namespace Clovent.Restaurant.OrderLines;

/// <summary>Persistence contract for <see cref="OrderLine"/> aggregates.</summary>
public interface IOrderLineRepository
{
    /// <summary>Retrieves an order line by identity, or <see langword="null"/> if none exists.</summary>
    Task<OrderLine?> GetByIdAsync(OrderLineId id, CancellationToken cancellationToken = default);

    /// <summary>Retrieves every line currently belonging to an order.</summary>
    Task<IReadOnlyCollection<OrderLine>> GetByOrderIdAsync(OrderId orderId, CancellationToken cancellationToken = default);

    /// <summary>Adds a newly-created order line.</summary>
    Task AddAsync(OrderLine orderLine, CancellationToken cancellationToken = default);

    /// <summary>Retrieves all order lines belonging to any of <paramref name="orderIds"/>, untracked for read-only reporting.</summary>
    async Task<IReadOnlyCollection<OrderLine>> GetByOrderIdsReadOnlyAsync(
        IEnumerable<OrderId> orderIds,
        CancellationToken cancellationToken = default)
    {
        var results = new List<OrderLine>();
        foreach (var orderId in orderIds.Distinct())
        {
            var lines = await GetByOrderIdAsync(orderId, cancellationToken).ConfigureAwait(false);
            results.AddRange(lines);
        }
        return results;
    }
}
