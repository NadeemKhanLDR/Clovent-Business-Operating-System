using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Shifts;

namespace Clovent.Restaurant.Refunds;

/// <summary>Persistence contract for <see cref="Refund"/> aggregate roots.</summary>
public interface IRefundRepository
{
    /// <summary>Retrieves a refund by its unique ID, including lines.</summary>
    Task<Refund?> GetByIdAsync(RefundId id, CancellationToken cancellationToken = default);

    /// <summary>Retrieves a refund by its idempotency key for duplicate prevention.</summary>
    Task<Refund?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>Retrieves all refunds posted against an original order.</summary>
    Task<IReadOnlyList<Refund>> GetByOrderIdAsync(OrderId orderId, CancellationToken cancellationToken = default);

    /// <summary>Retrieves all refunds attributed to a specific disbursing shift session.</summary>
    Task<IReadOnlyList<Refund>> GetByShiftIdAsync(ShiftId shiftId, CancellationToken cancellationToken = default);

    /// <summary>Retrieves all refunds within a date range.</summary>
    Task<IReadOnlyList<Refund>> GetByDateRangeAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken = default);

    /// <summary>Retrieves all refunds.</summary>
    Task<IReadOnlyList<Refund>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds a new refund aggregate and its lines.</summary>
    Task AddAsync(Refund refund, CancellationToken cancellationToken = default);

    /// <summary>Retrieves all refunds for a warehouse within [<paramref name="fromUtc"/>, <paramref name="toUtc"/>], untracked.</summary>
    async Task<IReadOnlyList<Refund>> GetByWarehouseAndDateRangeReadOnlyAsync(
        WarehouseId warehouseId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        var inRange = await GetByDateRangeAsync(fromUtc, toUtc, cancellationToken).ConfigureAwait(false);
        return inRange.Where(r => r.WarehouseId == warehouseId).ToList();
    }

    /// <summary>Retrieves all refunds attributed to any of <paramref name="shiftIds"/>, untracked.</summary>
    async Task<IReadOnlyList<Refund>> GetByShiftIdsReadOnlyAsync(
        IEnumerable<ShiftId> shiftIds,
        CancellationToken cancellationToken = default)
    {
        var results = new List<Refund>();
        foreach (var shiftId in shiftIds.Distinct())
        {
            var refunds = await GetByShiftIdAsync(shiftId, cancellationToken).ConfigureAwait(false);
            results.AddRange(refunds);
        }
        return results;
    }
}
