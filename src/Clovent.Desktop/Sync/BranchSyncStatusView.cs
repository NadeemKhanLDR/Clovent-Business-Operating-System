using System.ComponentModel;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Sessions;
using Clovent.Platform.CircuitBreakers;
using Clovent.Platform.Sync;
using Clovent.Restaurant.Application.Outbox;
using Clovent.Restaurant.Outbox;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Clovent.Desktop.Sync;

/// <summary>
/// Back-Office Document View hosting <see cref="BranchSyncStatusControl"/>.
/// Compatible with TabbedView document manager and High-DPI scaling.
/// </summary>
[DesignerCategory("Code")]
public sealed class BranchSyncStatusView : BaseForm
{
    private readonly BranchSyncStatusControl _control;
    private readonly IServiceScope? _ownedScope;

    /// <summary>Underlying sync monitor control instance.</summary>
    public BranchSyncStatusControl SyncControl => _control;

    /// <summary>Designer parameterless constructor.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public BranchSyncStatusView() : this(null, null, null, null, null, null, null)
    {
    }

    /// <summary>DI runtime constructor.</summary>
    public BranchSyncStatusView(
        ISyncPacketDispatcher? syncDispatcher = null,
        IOutboxProcessor? outboxProcessor = null,
        ICircuitBreakerRegistry? circuitBreakerRegistry = null,
        INetworkConnectivityProbe? connectivityProbe = null,
        ICurrentSession? currentSession = null,
        IOptions<SyncTransportOptions>? transportOptions = null,
        IServiceScopeFactory? scopeFactory = null)
    {
        _ownedScope = scopeFactory?.CreateScope();
        var scopedProvider = _ownedScope?.ServiceProvider;

        _control = new BranchSyncStatusControl(
            syncDispatcher,
            scopedProvider?.GetService<IOutboxRepository>(),
            outboxProcessor,
            circuitBreakerRegistry,
            scopedProvider?.GetService<ISyncConflictStagingStore>(),
            connectivityProbe,
            scopedProvider?.GetService<ISyncIngestionEngine>(),
            currentSession,
            transportOptions,
            scopeFactory)
        {
            Dock = DockStyle.Fill
        };

        ContentPanel.Controls.Add(_control);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ownedScope?.Dispose();
        }

        base.Dispose(disposing);
    }
}
