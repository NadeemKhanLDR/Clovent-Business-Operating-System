namespace Clovent.Inventory.Application;

/// <summary>The capability Application-layer command handlers need to commit whatever repository calls and aggregate mutations happened while handling a request - mirrors <c>Clovent.Catalog.Application.IUnitOfWork</c>.</summary>
public interface IUnitOfWork
{
    /// <summary>Persists every change made to tracked aggregates and newly-added entities since the last commit.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a referenced stock movement and its corresponding ledger transaction atomically inside a database
    /// transaction with an exclusive per-(WarehouseId, ProductVariantId) lock and unique-constraint deduplication recovery.
    /// </summary>
    Task<TResult> ExecuteStockMovementAtomicallyAsync<TResult>(
        Guid warehouseId,
        Guid productVariantId,
        Func<CancellationToken, Task<TResult>> operation,
        Func<CancellationToken, Task<TResult>> onDuplicateReferenceRecovery,
        CancellationToken cancellationToken = default) =>
        operation(cancellationToken);

    /// <summary>
    /// Executes a multi-key stock movement (such as a warehouse transfer) atomically inside a database
    /// transaction, acquiring exclusive per-(WarehouseId, ProductVariantId) locks in deterministic sorted
    /// order to prevent deadlocks, with unique-constraint deduplication recovery.
    /// </summary>
    Task<TResult> ExecuteMultiStockMovementAtomicallyAsync<TResult>(
        IReadOnlyCollection<(Guid WarehouseId, Guid ProductVariantId)> stockKeys,
        Func<CancellationToken, Task<TResult>> operation,
        Func<CancellationToken, Task<TResult>> onDuplicateReferenceRecovery,
        CancellationToken cancellationToken = default) =>
        operation(cancellationToken);
}
