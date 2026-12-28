using Clovent.Restaurant.Outbox;
using Microsoft.Extensions.DependencyInjection;

namespace Clovent.Desktop.Printing;

/// <summary>
/// Narrow persistence gateway used by failed-receipt recovery to enumerate dead-letter/failed
/// receipt print outbox messages and durably transition a job only after verified output.
/// </summary>
public interface IReceiptRecoveryOutboxStore
{
    /// <summary>Returns failed or dead-letter ReceiptPrint outbox messages, newest attempt first.</summary>
    Task<IReadOnlyList<OutboxMessage>> GetFailedReceiptPrintMessagesAsync(int maxCount = 200, CancellationToken cancellationToken = default);

    /// <summary>Loads a single outbox message by id.</summary>
    Task<OutboxMessage?> GetMessageAsync(Guid messageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Durably marks a DeadLetter/Failed ReceiptPrint message as Completed after verified reprint output.
    /// Never rewrites Payload/SnapshotJson.
    /// </summary>
    Task MarkCompletedAsync(Guid messageId, DateTimeOffset completedAtUtc, CancellationToken cancellationToken = default);
}

/// <summary>
/// Scoped implementation resolving the EF Core <see cref="IOutboxRepository"/> from the
/// application's DI scope factory for each operation.
/// </summary>
public sealed class ScopedOutboxReceiptRecoveryStore : IReceiptRecoveryOutboxStore
{
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>Initializes the scoped outbox gateway.</summary>
    public ScopedOutboxReceiptRecoveryStore(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<OutboxMessage>> GetFailedReceiptPrintMessagesAsync(
        int maxCount = 200,
        CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
        var messages = await repository.GetDeadLetterAndFailedMessagesAsync(Math.Max(1, maxCount), cancellationToken).ConfigureAwait(false);

        return messages
            .Where(m => string.Equals(m.MessageType, OutboxMessageType.ReceiptPrint, StringComparison.OrdinalIgnoreCase))
            .Where(m => m.Status is OutboxMessageStatus.DeadLetter or OutboxMessageStatus.Failed)
            .OrderByDescending(m => m.LastAttemptAtUtc ?? m.CreatedAtUtc)
            .ToList();
    }

    /// <inheritdoc/>
    public async Task<OutboxMessage?> GetMessageAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        if (messageId == Guid.Empty)
        {
            return null;
        }

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
        return await repository.GetByIdAsync(new OutboxMessageId(messageId), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task MarkCompletedAsync(Guid messageId, DateTimeOffset completedAtUtc, CancellationToken cancellationToken = default)
    {
        if (messageId == Guid.Empty)
        {
            throw new ArgumentException("Outbox message id cannot be empty.", nameof(messageId));
        }

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
        var message = await repository.GetByIdAsync(new OutboxMessageId(messageId), cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Outbox message {messageId} was not found.");

        if (!string.Equals(message.MessageType, OutboxMessageType.ReceiptPrint, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Outbox message {messageId} is not a ReceiptPrint job.");
        }

        if (message.Status is not (OutboxMessageStatus.DeadLetter or OutboxMessageStatus.Failed))
        {
            throw new InvalidOperationException(
                $"Outbox message {messageId} must be DeadLetter or Failed to complete recovery; current status is {message.Status}.");
        }

        // Only the lifecycle status moves. Payload / SnapshotJson remain immutable.
        message.MarkCompleted(completedAtUtc);
        await repository.UpdateAsync(message, cancellationToken).ConfigureAwait(false);
    }
}
