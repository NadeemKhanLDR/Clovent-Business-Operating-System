using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Clovent.Desktop.Sync;
using Clovent.Platform.CircuitBreakers;
using Clovent.Platform.Sync;
using DevExpress.XtraEditors;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Clovent.Desktop.Tests.Sync;

public sealed class BranchSyncStatusControlTests
{
    [Fact]
    public void ParameterlessConstructor_VisualStudioDesignerSafe_DoesNotThrow()
    {
        // Must succeed without throwing to guarantee Visual Studio WinForms Designer compatibility
        using var control = new BranchSyncStatusControl();
        Assert.NotNull(control);
    }

    [Fact]
    public void RuntimeConstructor_WithDependencies_InitializesLayoutProperly()
    {
        var transport = new InMemoryDeltaSyncTransport();
        var probe = new NetworkConnectivityProbe(initialConnected: true);
        var cbRegistry = new CircuitBreakerRegistry();
        var dispatcher = new DeltaSyncDispatcher(transport, probe, cbRegistry, NullLogger<DeltaSyncDispatcher>.Instance);
        var idempStore = new InMemorySyncIdempotencyStore();
        var stagingStore = new InMemorySyncConflictStagingStore();

        using var control = new BranchSyncStatusControl(
            dispatcher,
            outboxRepository: null,
            outboxProcessor: null,
            circuitBreakerRegistry: cbRegistry,
            conflictStagingStore: stagingStore,
            connectivityProbe: probe);

        Assert.NotNull(control);
        Assert.True(control.Controls.Count > 0);
    }

    [Fact]
    public void BranchSyncStatusView_InitializesContainer_WithDockedControl()
    {
        using var view = new BranchSyncStatusView();
        Assert.NotNull(view);
        Assert.NotNull(view.SyncControl);
    }

    [Fact]
    public void ActionButtonsStayInsideTheHeaderAtNarrowWidths()
    {
        using var control = new BranchSyncStatusControl { Size = new Size(720, 500) };
        control.CreateControl();
        control.PerformLayout();

        var layout = Assert.IsType<TableLayoutPanel>(Assert.Single(control.Controls.Cast<Control>()));
        var header = Assert.IsType<PanelControl>(layout.GetControlFromPosition(0, 0));
        var actions = Assert.Single(header.Controls.OfType<TableLayoutPanel>());
        var title = Assert.Single(header.Controls.OfType<LabelControl>());

        Assert.True(title.Bottom <= actions.Top);
        Assert.True(header.ClientRectangle.Contains(actions.Bounds));
        var buttons = actions.Controls.OfType<SimpleButton>().ToArray();
        Assert.Equal(4, buttons.Length);
        Assert.All(buttons, button => Assert.True(actions.ClientRectangle.Contains(button.Bounds), button.Text));
    }
}
