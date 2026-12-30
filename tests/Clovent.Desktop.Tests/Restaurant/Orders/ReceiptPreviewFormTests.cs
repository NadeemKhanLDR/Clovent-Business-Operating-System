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

    [Fact]
    public async Task PrintAsync_MultipleIntentionalPrints_UsesSequentialCopyNumbersAndPerAttemptAudits()
    {
        using var preview = new ReceiptPreviewForm("Order #ORD-2001\nTotal: 500.00");
        var seenCopies = new List<int>();
        var audits = new List<(int Copy, string Action, string? Error)>();

        preview.SetSimulatedPrintHandler((copy, _) =>
        {
            seenCopies.Add(copy);
            return Task.FromResult(true);
        });
        preview.SetPrintAttemptCompletedHandler((copy, action, error) =>
        {
            audits.Add((copy, action, error));
            return Task.CompletedTask;
        });

        await preview.PrintAsync();
        await preview.PrintAsync();
        await preview.PrintAsync();

        Assert.Equal([1, 2, 3], seenCopies);
        Assert.Equal(3, preview.SuccessfulPrintCount);
        Assert.Equal(3, preview.LastCopyNumber);
        Assert.Equal(4, preview.NextCopyNumber);
        Assert.Equal(
            [(1, "Print Submitted", null), (2, "Print Submitted", null), (3, "Print Submitted", null)],
            audits);
        Assert.Equal("Print submitted to simulated printer (Copy #3).", GetField<LabelControl>(preview, "_statusLabel").Text);
    }

    [Fact]
    public void PrintButton_RapidDoubleClick_ExecutesOnlyOnePrint() => WithLoadedPreview(preview =>
    {
        var calls = 0;
        var audits = new List<(int Copy, string Action)>();
        preview.SetSimulatedPrintHandler((copy, _) =>
        {
            calls++;
            return Task.FromResult(true);
        });
        preview.SetPrintAttemptCompletedHandler((copy, action, _) =>
        {
            audits.Add((copy, action));
            return Task.CompletedTask;
        });

        var btn = GetField<SimpleButton>(preview, "_printButton");
        btn.PerformClick();
        btn.PerformClick();

        Assert.Equal(1, calls);
        Assert.Equal(1, preview.SuccessfulPrintCount);
        Assert.Equal([(1, "Print Submitted")], audits);
    });

    [Fact]
    public async Task PrintAsync_CancelAndFailThenRetry_DoesNotConsumeCopyNumber()
    {
        using var preview = new ReceiptPreviewForm("Order #ORD-2002\nTotal: 420.00");
        var attempt = 0;
        var submittedCopies = new List<int>();
        var audits = new List<(int Copy, string Action, string? Error)>();

        preview.SetStartingCopyNumber(2);
        preview.SetSimulatedPrintHandler((copy, _) =>
        {
            attempt++;
            if (attempt == 1) return Task.FromResult(false);
            if (attempt == 2) throw new IOException("Simulated printer offline");
            submittedCopies.Add(copy);
            return Task.FromResult(true);
        });
        preview.SetPrintAttemptCompletedHandler((copy, action, error) =>
        {
            audits.Add((copy, action, error));
            return Task.CompletedTask;
        });

        await preview.PrintAsync(); // cancelled -> no copy consumed
        await preview.PrintAsync(); // failed -> no copy consumed
        await preview.PrintAsync(); // succeeded -> gets Copy #2!

        Assert.Equal([2], submittedCopies);
        Assert.Equal(1, preview.SuccessfulPrintCount);
        Assert.Equal(2, preview.LastCopyNumber);
        Assert.Equal(3, preview.NextCopyNumber);
        Assert.Equal(3, audits.Count);
        Assert.Equal((0, "Print Cancelled", (string?)null), audits[0]);
        Assert.Equal((0, "Print Failed", "Simulated printer offline"), audits[1]);
        Assert.Equal((2, "Print Submitted", (string?)null), audits[2]);
    }

    [Fact]
    public async Task PrintAsync_ReopenAndRestartWithDurableTracker_ContinuesSequentialCopyNumbering()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"cbos-def011-{Guid.NewGuid():N}");
        try
        {
            const string orderNumber = "ORD-2003";
            var orderId = Guid.NewGuid();

            // Session 1: print Copy #1 and #2 inside one preview dialog
            var tracker1 = new Clovent.Platform.Printing.DurableFilePrinterJobTracker(tempDir);
            using (var preview1 = new ReceiptPreviewForm("Order #ORD-2003"))
            {
                preview1.SetStartingCopyNumber(tracker1.GetReprintCount(orderNumber) + 1);
                preview1.SetSimulatedPrintHandler((_, _) => Task.FromResult(true));
                preview1.SetPrintAttemptCompletedHandler((copy, action, _) =>
                {
                    if (action == "Print Submitted")
                    {
                        var job = Clovent.Platform.Printing.PrinterJob.Create(
                            "ReprintReceipt", Guid.Empty, "TestPrinter", "payload",
                            isReprint: true, reprintCount: copy,
                            documentReference: orderNumber, documentId: orderId);
                        tracker1.RecordJob(job);
                        tracker1.MarkConfirmed(job.JobId);
                    }
                    return Task.CompletedTask;
                });

                await preview1.PrintAsync();
                await preview1.PrintAsync();
                Assert.Equal(2, preview1.LastCopyNumber);
            }

            // Simulate application restart with a fresh DurableFilePrinterJobTracker
            var tracker2 = new Clovent.Platform.Printing.DurableFilePrinterJobTracker(tempDir);
            var persistedCopies = new List<int>();
            using (var preview2 = new ReceiptPreviewForm("Order #ORD-2003"))
            {
                preview2.SetStartingCopyNumber(tracker2.GetReprintCount(orderNumber) + 1);
                preview2.SetSimulatedPrintHandler((copy, _) =>
                {
                    persistedCopies.Add(copy);
                    return Task.FromResult(true);
                });

                await preview2.PrintAsync();
                Assert.Equal([3], persistedCopies);
                Assert.Equal(3, preview2.LastCopyNumber);
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void PrintAsync_ClosingPreviewWithoutReprint_DoesNotInvokeAuditHandler() => WithLoadedPreview(preview =>
    {
        var auditCalls = 0;
        preview.SetPrintAttemptCompletedHandler((_, _, _) =>
        {
            auditCalls++;
            return Task.CompletedTask;
        });

        preview.Close();
        Assert.Equal(0, auditCalls);
        Assert.False(preview.DidPrintSucceed);
    });

    [Fact]
    public void OperationsHealthForm_DisablesTitleMnemonicsAndWrapsKpiLabels()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var form = new Clovent.Desktop.Restaurant.OperationsHealthForm();
                form.Opacity = 0;
                form.ShowInTaskbar = false;
                form.Show();
                form.Refresh();

                var labels = FindControls<LabelControl>(form);
                var title = labels.FirstOrDefault(l => l.Text == "OPERATIONS HEALTH & CONTINUITY CENTER");
                Assert.NotNull(title);
                Assert.Equal(DevExpress.Utils.HKeyPrefix.None, title!.Appearance.TextOptions.HotkeyPrefix);

                var modeLabel = GetField<LabelControl>(form, "_modeStatusLabel");
                Assert.Equal(LabelAutoSizeMode.Vertical, modeLabel.AutoSizeMode);
                Assert.Equal(DevExpress.Utils.WordWrap.Wrap, modeLabel.Appearance.TextOptions.WordWrap);
            }
            catch (Exception ex) { error = ex; }
        });
        thread.IsBackground = true;
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)));
        if (error != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
    }

    private static List<T> FindControls<T>(Control root) where T : Control
    {
        var list = new List<T>();
        foreach (Control child in root.Controls)
        {
            if (child is T match) list.Add(match);
            list.AddRange(FindControls<T>(child));
        }
        return list;
    }

    private static T GetField<T>(object target, string fieldName) where T : class
    {
        var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        return Assert.IsAssignableFrom<T>(field!.GetValue(target));
    }
}
