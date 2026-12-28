namespace Clovent.Platform.Sync;

/// <summary>Explicit semantic outcome of a sync transport or dispatch operation.</summary>
public enum SyncDeliveryStatus
{
    /// <summary>Packets were delivered to and acknowledged by the target endpoint or transport.</summary>
    Delivered = 0,

    /// <summary>No remote delivery occurred because the terminal is in standalone mode or replication is disabled.</summary>
    SkippedStandalone = 1,

    /// <summary>No remote delivery occurred because the input batch was empty.</summary>
    SkippedEmpty = 2,

    /// <summary>Delivery was deferred because network connectivity is offline.</summary>
    DeferredOffline = 3,

    /// <summary>Delivery was suppressed because the circuit breaker is open.</summary>
    DeferredCircuitOpen = 4,

    /// <summary>Delivery failed due to a transport, validation, or receiver error.</summary>
    Failed = 5
}

/// <summary>Result of transporting delta sync packets to the replication receiver.</summary>
public sealed record SyncTransportResult(
    bool Success,
    int DeliveredCount,
    string? ErrorMessage = null,
    SyncDeliveryStatus Status = SyncDeliveryStatus.Delivered,
    string? SkipReason = null)
{
    /// <summary>True only when packets were actually delivered (not skipped or failed).</summary>
    public bool IsDelivered => Success && Status == SyncDeliveryStatus.Delivered && DeliveredCount > 0;

    /// <summary>True when delivery was intentionally skipped because standalone mode is active or replication is disabled.</summary>
    public bool IsSkippedStandalone => Status == SyncDeliveryStatus.SkippedStandalone;

    /// <summary>Creates a successful transport result.</summary>
    public static SyncTransportResult Succeeded(int count) =>
        new(true, count, null, count > 0 ? SyncDeliveryStatus.Delivered : SyncDeliveryStatus.SkippedEmpty);

    /// <summary>Creates a non-error result indicating delivery was skipped due to standalone mode or disabled replication.</summary>
    public static SyncTransportResult SkippedStandalone(string reason = "ReplicationDisabled") =>
        new(true, 0, null, SyncDeliveryStatus.SkippedStandalone, reason);

    /// <summary>Creates a failed transport result.</summary>
    public static SyncTransportResult Failed(string error) =>
        new(false, 0, error, SyncDeliveryStatus.Failed);
}

/// <summary>
/// Transport layer contract delivering sync packets to the target terminal or branch replication hub.
/// </summary>
public interface IDeltaSyncTransport
{
    /// <summary>Sends a single delta synchronization packet to the target endpoint.</summary>
    Task<SyncTransportResult> SendPacketAsync(SyncPacket packet, CancellationToken cancellationToken = default);

    /// <summary>Sends a batch of delta synchronization packets atomically or in a pipelined call.</summary>
    Task<SyncTransportResult> SendBatchAsync(IReadOnlyList<SyncPacket> packets, CancellationToken cancellationToken = default);
}
