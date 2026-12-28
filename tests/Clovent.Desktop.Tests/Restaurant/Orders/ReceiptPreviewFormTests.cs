using System.Reflection;
using Clovent.Desktop.Restaurant.Orders;
using DevExpress.XtraEditors;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Orders;

public sealed class ReceiptPreviewFormTests
{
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
