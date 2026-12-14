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
        var page = db.Payments.AsNoTracking()
            .Where(payment => payment.PaymentMethodId == methodId)
            .OrderByDescending(payment => payment.CreatedAtUtc).ThenBy(payment => payment.Id)
            .Skip(skip).Take(take);
        var payments = await (
            from payment in page
            join order in db.Orders.AsNoTracking() on payment.OrderId equals order.Id into orders
            from order in orders.DefaultIfEmpty()
            orderby payment.CreatedAtUtc descending, payment.Id
            select new { Payment = payment, OrderNumber = order == null ? null : order.OrderNumber }
        ).ToListAsync(cancellationToken);

        return payments.Select(row => new PaymentMethodTransaction(
            row.Payment.Id.Value, row.OrderNumber?.Value ?? row.Payment.OrderId.Value.ToString(), row.Payment.Amount, row.Payment.IsVoided,
            row.Payment.CreatedAtUtc)).ToArray();
    }
}
