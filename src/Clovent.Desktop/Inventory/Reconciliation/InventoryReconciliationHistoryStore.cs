using Clovent.Inventory.Application.Adjustments.Reconciliation;

namespace Clovent.Desktop.Inventory.Reconciliation;

/// <summary>
/// Session-scoped in-memory store of before/after reconciliation audit records.
/// There is no persistence table for reconciliation audit records yet, so history
/// is retained for the lifetime of the desktop session without database migrations.
/// </summary>
public interface IInventoryReconciliationHistoryStore
{
    /// <summary>Returns every recorded audit in the order it was added (oldest first).</summary>
    IReadOnlyList<ReconciliationAuditRecordDto> GetAll();

    /// <summary>Adds one applied/deduplicated audit record to the session history.</summary>
    void Add(ReconciliationAuditRecordDto record);

    /// <summary>Clears every record from the session history.</summary>
    void Clear();
}

/// <summary>Thread-safe default <see cref="IInventoryReconciliationHistoryStore"/> implementation.</summary>
public sealed class InventoryReconciliationHistoryStore : IInventoryReconciliationHistoryStore
{
    private readonly object _sync = new();
    private readonly List<ReconciliationAuditRecordDto> _records = [];

    /// <inheritdoc/>
    public IReadOnlyList<ReconciliationAuditRecordDto> GetAll()
    {
        lock (_sync)
        {
            return [.. _records];
        }
    }

    /// <inheritdoc/>
    public void Add(ReconciliationAuditRecordDto record)
    {
        ArgumentNullException.ThrowIfNull(record);

        lock (_sync)
        {
            _records.Add(record);
        }
    }

    /// <inheritdoc/>
    public void Clear()
    {
        lock (_sync)
        {
            _records.Clear();
        }
    }
}
