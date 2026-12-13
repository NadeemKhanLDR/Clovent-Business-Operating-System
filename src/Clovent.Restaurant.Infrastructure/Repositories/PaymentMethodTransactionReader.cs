using Clovent.Restaurant.Application.PaymentMethods;
using Clovent.Restaurant.Infrastructure.Persistence;
using Clovent.Restaurant.PaymentMethods;
using Microsoft.EntityFrameworkCore;

namespace Clovent.Restaurant.Infrastructure.Repositories;

/// <summary>Queries the immutable payment ledger without aggregating or recalculating payment legs.</summary>
public sealed class PaymentMethodTransactionReader(RestaurantDbContext db) : IPaymentMethodTransactionReader
{
    /// <inheritdoc/>
    public async Task<IReadOnlyDictionary<Guid, int>> CountAsync(CancellationToken cancellationToken)
    {
        var groups = await db.Payments.AsNoTracking().GroupBy(payment => payment.PaymentMethodId)
            .Select(group => new { MethodId = group.Key, Count = group.Count() }).ToListAsync(cancellationToken);
        return groups.ToDictionary(group => group.MethodId.Value, group => group.Count);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<PaymentMethodTransaction>> ReadAsync(
        PaymentMethodId methodId, int skip, int take, CancellationToken cancellationToken)
    {
        var payments = await db.Payments.AsNoTracking()
            .Where(payment => payment.PaymentMethodId == methodId)
            .OrderByDescending(payment => payment.CreatedAtUtc).ThenBy(payment => payment.Id)
            .Skip(skip).Take(take)
            .Join(db.Orders.AsNoTracking(), payment => payment.OrderId, order => order.Id,
                (payment, order) => new { Payment = payment, order.OrderNumber })
            .OrderByDescending(row => row.Payment.CreatedAtUtc).ThenBy(row => row.Payment.Id)
            .ToListAsync(cancellationToken);

        return payments.Select(row => new PaymentMethodTransaction(
            row.Payment.Id.Value, row.OrderNumber.Value, row.Payment.Amount, row.Payment.IsVoided,
            row.Payment.CreatedAtUtc)).ToArray();
    }
}
