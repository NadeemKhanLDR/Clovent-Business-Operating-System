namespace Clovent.Desktop.Forms.Base;

/// <summary>
/// One screen's single choke point for every async call that touches its own
/// DI scope's services. <see cref="SerializedMediator"/> and
/// <see cref="SerializedFeatureAuthorizationPolicy"/> both serialize through
/// the *same* instance of this gate (constructed once per screen, alongside
/// the screen's own <c>IServiceScope</c>) - see their doc comments for why a
/// screen needs exactly one shared gate rather than each wrapper guarding
/// itself independently.
/// </summary>
public sealed class ScreenOperationGate : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile bool _closed;

    private void ThrowIfClosed()
    {
        if (_closed)
        {
            throw new OperationCanceledException(new CancellationToken(canceled: true));
        }
    }

    /// <summary>Runs <paramref name="operation"/> once every earlier caller through this gate has finished.</summary>
    public async Task<TResult> RunAsync<TResult>(Func<Task<TResult>> operation, CancellationToken cancellationToken = default)
    {
        ThrowIfClosed();
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfClosed();
            return await operation().ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Runs <paramref name="operation"/> once every earlier caller through this gate has finished.</summary>
    public async Task RunAsync(Func<Task> operation, CancellationToken cancellationToken = default)
    {
        ThrowIfClosed();
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfClosed();
            await operation().ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Rejects queued work and waits for the current scoped operation to finish.</summary>
    public async Task DrainAsync()
    {
        Dispose();
        await _gate.WaitAsync().ConfigureAwait(false);
        _gate.Release();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The semaphore's wait handle is never created. Let admitted callers
        // release it safely while the managed gate becomes eligible for collection.
        _closed = true;
    }
}
