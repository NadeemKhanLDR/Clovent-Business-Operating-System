using Clovent.Restaurant.Orders;

namespace Clovent.Restaurant.Discounts;

/// <summary>Persistence contract for <see cref="Discount"/> aggregates.</summary>
public interface IDiscountRepository
{
    /// <summary>Retrieves a discount by identity, or <see langword="null"/> if none exists.</summary>
    Task<Discount?> GetByIdAsync(DiscountId id, CancellationToken cancellationToken = default);

    /// <summary>Retrieves every discount applied to an order.</summary>
    Task<IReadOnlyCollection<Discount>> GetByOrderIdAsync(OrderId orderId, CancellationToken cancellationToken = default);

    /// <summary>Adds a newly-created discount.</summary>
    Task AddAsync(Discount discount, CancellationToken cancellationToken = default);

    /// <summary>Retrieves all discounts applied to any of <paramref name="orderIds"/>, untracked for read-only reporting.</summary>
    async Task<IReadOnlyCollection<Discount>> GetByOrderIdsReadOnlyAsync(
        IEnumerable<OrderId> orderIds,
        CancellationToken cancellationToken = default)
    {
        var results = new List<Discount>();
        foreach (var orderId in orderIds.Distinct())
        {
            var discounts = await GetByOrderIdAsync(orderId, cancellationToken).ConfigureAwait(false);
            results.AddRange(discounts);
        }
        return results;
    }
}
