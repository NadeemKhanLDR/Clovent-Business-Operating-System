using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Shifts;

namespace Clovent.Restaurant.Payments;

/// <summary>Persistence contract for <see cref="Payment"/> aggregates.</summary>
public interface IPaymentRepository
{
    /// <summary>Retrieves a payment by identity, or <see langword="null"/> if none exists.</summary>
    Task<Payment?> GetByIdAsync(PaymentId id, CancellationToken cancellationToken = default);

    /// <summary>Retrieves every payment recorded against an order.</summary>
    Task<IReadOnlyCollection<Payment>> GetByOrderIdAsync(OrderId orderId, CancellationToken cancellationToken = default);

    /// <summary>Retrieves every payment recorded against a shift session.</summary>
    Task<IReadOnlyCollection<Payment>> GetByShiftIdAsync(ShiftId shiftId, CancellationToken cancellationToken = default);

    /// <summary>Retrieves every payment recorded across all orders.</summary>
    Task<IReadOnlyCollection<Payment>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Retrieves a payment by its idempotency key, or <see langword="null"/> if none exists.</summary>
    Task<Payment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>Adds a newly-recorded payment.</summary>
    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);

    /// <summary>Retrieves all payments recorded against any of <paramref name="orderIds"/>, untracked for read-only reporting.</summary>
    async Task<IReadOnlyCollection<Payment>> GetByOrderIdsReadOnlyAsync(
        IEnumerable<OrderId> orderIds,
        CancellationToken cancellationToken = default)
    {
        var results = new List<Payment>();
        foreach (var orderId in orderIds.Distinct())
        {
            var payments = await GetByOrderIdAsync(orderId, cancellationToken).ConfigureAwait(false);
            results.AddRange(payments);
        }
        return results;
    }
}
