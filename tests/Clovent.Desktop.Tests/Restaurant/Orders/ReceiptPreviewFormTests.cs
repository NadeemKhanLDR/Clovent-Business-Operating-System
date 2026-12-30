using System.Reflection;
using Clovent.Desktop.Restaurant.Orders;
using DevExpress.XtraEditors;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Orders;

public sealed class ReceiptPreviewFormTests
{
    private const string LongLine = "Chicken Haleem - Full Plate x1.00 @ Rs. 420.00 = Rs. 420.00 [N]";

    [Fact]
    public void ReceiptLayout_FitsLongItemAndWrapsWhenNarrow() => WithLoadedPreview(preview =>
    {
        var memo = GetField<MemoEdit>(preview, "_textEdit");
        var required = TextRenderer.MeasureText(LongLine, memo.Font).Width + SystemInformation.VerticalScrollBarWidth;
        if (Screen.FromControl(preview).WorkingArea.Width >= required + preview.Width - preview.ClientSize.Width)
            Assert.True(memo.ClientSize.Width >= required,
                $"Receipt needs {required}px but only {memo.ClientSize.Width}px are available.");
        preview.Size = preview.MinimumSize;
        Assert.True(memo.Properties.WordWrap);
        Assert.Equal(LongLine, memo.Text);
    });

    [Fact]
    public void ReceiptLayout_SimulatedPrintStatusIsVisibleBetweenMemoAndButtons() => WithLoadedPreview(preview =>
    {
        preview.SetSimulatedPrintHandler(_ => Task.FromResult(true));
        GetField<SimpleButton>(preview, "_printButton").PerformClick();
        preview.PerformLayout();
        preview.Refresh();
        var status = GetField<LabelControl>(preview, "_statusLabel");
        Assert.True(preview.DidPrintSucceed);
        Assert.True(status.Visible);
        Assert.Equal("Print submitted to simulated printer.", status.Text);
        Assert.True(status.Height >= status.Font.Height + status.Padding.Vertical,
            $"Status height {status.Height}px cannot fit {status.Font.Height}px text with {status.Padding.Vertical}px padding.");
        Assert.True(GetField<MemoEdit>(preview, "_textEdit").Bottom <= status.Top);
        Assert.True(status.Bottom <= GetField<FlowLayoutPanel>(preview, "_buttonPanel").Top);
    });

    private static void WithLoadedPreview(Action<ReceiptPreviewForm> verify)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var preview = new ReceiptPreviewForm(LongLine) { Opacity = 0, ShowInTaskbar = false };
                preview.Show();
                preview.Refresh();
                verify(preview);
            }
            catch (Exception ex) { error = ex; }
        });
        thread.IsBackground = true;
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)));
        if (error != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
    }

    [Fact]
    public void InitialState_HasDidPrintSucceedFalseAndReceiptPreviewAuditAction()
    {
        using var preview = new ReceiptPreviewForm("Order #1001\nTotal: 500.00");

        Assert.False(preview.DidPrintSucceed);
        Assert.Equal("Receipt Preview", preview.AuditAction);
        Assert.Null(preview.LastPrintError);
    }

    [Fact]
    public async Task PrintAsync_SimulatedHandlerReturnsFalse_LeavesDidPrintSucceedFalseAndDoesNotLogSubmitted()
    {
        using var preview = new ReceiptPreviewForm("Order #1002\nTotal: 250.00");
        var invoked = false;
        preview.SetSimulatedPrintHandler(_ =>
        {
            invoked = true;
            return Task.FromResult(false);
        });

        await preview.PrintAsync();

        Assert.True(invoked);
        Assert.False(preview.DidPrintSucceed);
        Assert.NotEqual("Print Submitted", preview.AuditAction);
        Assert.Equal("Print Cancelled", preview.AuditAction);
        Assert.Null(preview.LastPrintError);
        var status = GetField<LabelControl>(preview, "_statusLabel");
        Assert.Equal("Print cancelled.", status.Text);
    }

    [Fact]
    public async Task PrintAsync_SimulatedHandlerReturnsTrue_SetsDidPrintSucceedAndPrintSubmittedAuditAction()
    {
        using var preview = new ReceiptPreviewForm("Order #1003\nTotal: 750.00");
        var invoked = false;
        preview.SetSimulatedPrintHandler(_ =>
        {
            invoked = true;
            return Task.FromResult(true);
        });

        await preview.PrintAsync();

        Assert.True(invoked);
        Assert.True(preview.DidPrintSucceed);
        Assert.Equal("Print Submitted", preview.AuditAction);
        Assert.Null(preview.LastPrintError);
        var status = GetField<LabelControl>(preview, "_statusLabel");
        Assert.Equal("Print submitted to simulated printer.", status.Text);
        Assert.True(GetField<SimpleButton>(preview, "_printButton").Enabled);
    }

    [Fact]
    public async Task PrintAsync_SimulatedHandlerThrows_LeavesDidPrintSucceedFalseAndSurfacesErrorCleanly()
    {
        using var preview = new ReceiptPreviewForm("Order #1004\nTotal: 900.00");
        preview.SetSimulatedPrintHandler(_ =>
            throw new IOException("QA receipt folder is read-only."));

        await preview.PrintAsync();

        Assert.False(preview.DidPrintSucceed);
        Assert.NotEqual("Print Submitted", preview.AuditAction);
        Assert.Equal("Print Failed", preview.AuditAction);
        Assert.Equal("QA receipt folder is read-only.", preview.LastPrintError);
        var status = GetField<LabelControl>(preview, "_statusLabel");
        Assert.Contains("QA receipt folder is read-only.", status.Text);
        Assert.True(GetField<SimpleButton>(preview, "_printButton").Enabled);
    }

    [Fact]
    public async Task PrintAsync_SimulatedHandlerCancels_LeavesDidPrintSucceedFalseAndSetsCancelled()
    {
        using var preview = new ReceiptPreviewForm("Order #1005\nTotal: 100.00");
        preview.SetSimulatedPrintHandler(token => Task.FromCanceled<bool>(token));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await preview.PrintAsync(cts.Token);

        Assert.False(preview.DidPrintSucceed);
        Assert.NotEqual("Print Submitted", preview.AuditAction);
        Assert.Equal("Print Cancelled", preview.AuditAction);
        Assert.Null(preview.LastPrintError);
    }

    [Fact]
    public async Task PrintAsync_ForInvoice_DoesNotInvokeHandlerOrEnablePrint()
    {
        using var preview = ReceiptPreviewForm.ForInvoice("INV-1001", "Original invoice");
        var invoked = false;
        preview.SetSimulatedPrintHandler(_ =>
        {
            invoked = true;
            return Task.FromResult(true);
        });

        await preview.PrintAsync();

        Assert.False(invoked);
        Assert.False(preview.DidPrintSucceed);
        Assert.Equal("Receipt Preview", preview.AuditAction);
        Assert.False(GetField<SimpleButton>(preview, "_printButton").Enabled);
    }

    [Fact]
    public async Task PrintAsync_SubsequentCancelledAttemptAfterSuccess_PreservesSucceededAuditState()
    {
        using var preview = new ReceiptPreviewForm("Order #1006\nTotal: 300.00");
        var calls = 0;
        preview.SetSimulatedPrintHandler(_ => Task.FromResult(++calls == 1));

        await preview.PrintAsync();
        await preview.PrintAsync();

        Assert.Equal(2, calls);
        Assert.True(preview.DidPrintSucceed);
        Assert.Equal("Print Submitted", preview.AuditAction);
    }

    private static T GetField<T>(object target, string fieldName) where T : class
    {
        var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        return Assert.IsAssignableFrom<T>(field!.GetValue(target));
    }
}
