using Clovent.Restaurant.Application;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Clovent.Restaurant.Application.Shifts.Commands;
using Clovent.Restaurant.Application.Attendance.Commands;
using Clovent.Restaurant.Application.PaymentMethods.Commands;
using System.Data;
using Clovent.Restaurant.Application.Payments.Commands;
using Clovent.Restaurant.Application.Customers.Commands;

namespace Clovent.Restaurant.Infrastructure.Persistence;

/// <summary>Commits <see cref="IUnitOfWork.SaveChangesAsync"/> after every MediatR request completes successfully. Mirrors <c>Clovent.Catalog.Infrastructure.Persistence.UnitOfWorkBehavior</c>.</summary>
public sealed class UnitOfWorkBehavior<TRequest, TResponse>(IUnitOfWork unitOfWork, RestaurantDbContext? db = null) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    /// <inheritdoc/>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (db != null && db.Database.IsRelational() && db.Database.CurrentTransaction == null &&
            request is SavePaymentMethodCommand)
        {
            // The existing schema has no unique name index. Hold the read range
            // through SaveChanges so concurrent saves cannot both claim a name.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            try
            {
                var result = await next().ConfigureAwait(false);
                await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                db.ChangeTracker.Clear();
                throw;
            }
        }

        if (db != null && db.Database.IsSqlServer() && db.Database.CurrentTransaction == null &&
            request is RecordPaymentCommand or RecordCustomerPaymentCommand or RecordBulkCustomerPaymentsCommand or CloseShiftCommand or CorrectOpeningCommand or RecordCashMovementCommand or OpenShiftCommand or PunchInCommand or PunchOutCommand)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var id = request switch
                {
                    RecordPaymentCommand sale => sale.ShiftId ?? Guid.Empty,
                    RecordCustomerPaymentCommand receipt => receipt.ShiftId ?? Guid.Empty,
                    RecordBulkCustomerPaymentsCommand batch => batch.ShiftId ?? Guid.Empty,
                    CloseShiftCommand close => close.ShiftId,
                    CorrectOpeningCommand correction => correction.ShiftId,
                    RecordCashMovementCommand movement => movement.ShiftId,
                    _ => Guid.Empty
                };
                if (id != Guid.Empty)
                {
                    // Serialize with close, but allow a verified idempotent replay to read its original
                    // result after close. Handlers and SaveChanges check Open for every new posting.
                    if (request is RecordPaymentCommand or RecordCustomerPaymentCommand or RecordBulkCustomerPaymentsCommand)
                        await db.Database.ExecuteSqlInterpolatedAsync(
                            $"IF NOT EXISTS (SELECT 1 FROM [Restaurant].[Shifts] WITH (UPDLOCK,HOLDLOCK) WHERE [Id]={id}) THROW 51000, 'Cashier shift not found.', 1;", cancellationToken);
                    else
                        await db.LockOpenDrawerAsync(id, cancellationToken);
                    // A long-lived POS scope may have loaded this aggregate before the lock.
                    foreach (var tracked in db.ChangeTracker.Entries<Clovent.Restaurant.Shifts.Shift>()
                        .Where(x => x.Entity.Id.Value == id && x.State == EntityState.Unchanged).ToArray())
                        await tracked.ReloadAsync(cancellationToken);
                }
                var result = await next().ConfigureAwait(false);
                await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                db.ChangeTracker.Clear();
                throw;
            }
        }
        var response = await next().ConfigureAwait(false);
        if (!typeof(TRequest).Name.EndsWith("Query", StringComparison.Ordinal))
        {
            await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        return response;
    }
}
