using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Clovent.Desktop.Restaurant.Orders;
using Clovent.Desktop.Restaurant.Shifts;
using DevExpress.XtraEditors;
using Xunit;

namespace Clovent.Desktop.Tests.UI;

public sealed class UxAuditRegressionTests
{
    [Fact]
    public void OrderCompletedDialog_WiresBothAcceptAndCancelToDoneButton()
    {
        using var dialog = new OrderCompletedDialog();
        var done = Assert.IsType<SimpleButton>(dialog.Controls.Find("btnDone", true)[0]);
        Assert.Same(done, dialog.AcceptButton);
        Assert.Same(done, dialog.CancelButton);
    }

    [Fact]
    public void OrderCompletedDialog_UsesResponsiveTableLayoutWithNonOverlappingControls()
    {
        using var dialog = new OrderCompletedDialog();
        dialog.StartPosition = FormStartPosition.Manual;
        dialog.Location = new Point(-32000, -32000);
        dialog.Show();
        Application.DoEvents();

        try
        {
            Assert.NotEmpty(dialog.Controls.Find("_rootLayout", true));
            Assert.NotEmpty(dialog.Controls.Find("_summaryLayout", true));
            Assert.NotEmpty(dialog.Controls.Find("_printLayout", true));
            Assert.NotEmpty(dialog.Controls.Find("_buttonLayout", true));

            var summaryLabels = new[]
            {
                dialog.Controls.Find("lblGrandTotal", true)[0],
                dialog.Controls.Find("lblTendered", true)[0],
                dialog.Controls.Find("lblChangeDue", true)[0]
            };

            for (int i = 0; i < summaryLabels.Length - 1; i++)
            {
                Assert.True(
                    summaryLabels[i].Bottom <= summaryLabels[i + 1].Top,
                    $"Summary label '{summaryLabels[i].Name}' bottom ({summaryLabels[i].Bottom}) overlaps '{summaryLabels[i + 1].Name}' top ({summaryLabels[i + 1].Top}).");
            }

            foreach (var btn in FindAll<SimpleButton>(dialog))
            {
                Assert.NotNull(btn.Parent);
                Assert.True(
                    btn.Bottom <= btn.Parent!.ClientSize.Height,
                    $"Button '{btn.Text}' bottom ({btn.Bottom}) exceeds parent height ({btn.Parent.ClientSize.Height}).");
            }
        }
        finally
        {
            dialog.Close();
        }
    }

    [Fact]
    public void ReceiptPreviewForm_WiresBothAcceptAndCancelToCloseButton()
    {
        using var form = new ReceiptPreviewForm("Sample receipt");
        var close = Assert.IsType<SimpleButton>(form.Controls.Find("_closeButton", true)[0]);
        Assert.Same(close, form.AcceptButton);
        Assert.Same(close, form.CancelButton);
    }

    [Fact]
    public void OpenShiftDialog_ActionButtons_AreNotClippedByButtonPanel()
    {
        using var dialog = (OpenShiftDialog)Activator.CreateInstance(typeof(OpenShiftDialog), nonPublic: false)!;
        dialog.StartPosition = FormStartPosition.Manual;
        dialog.Location = new Point(-32000, -32000);
        dialog.Show();
        Application.DoEvents();

        try
        {
            var buttons = FindAll<SimpleButton>(dialog);
            Assert.Contains(buttons, b => b.Text == "Open Shift");
            Assert.Contains(buttons, b => b.Text == "Cancel");

            foreach (var btn in buttons)
            {
                Assert.NotNull(btn.Parent);
                Assert.True(
                    btn.Bottom <= btn.Parent!.ClientSize.Height,
                    $"Button '{btn.Text}' bottom ({btn.Bottom}) exceeds parent height ({btn.Parent.ClientSize.Height}).");
            }
        }
        finally
        {
            dialog.Close();
        }
    }

    [Fact]
    public void DiscountDialog_QuickReasonPresets_WorkAndRequireDetailsForOther()
    {
        using var dialog = new DiscountDialog();
        var valueEdit = Assert.IsType<SpinEdit>(dialog.Controls.Find("_valueEdit", true)[0]);
        var presetCombo = Assert.IsType<ComboBoxEdit>(dialog.Controls.Find("_reasonPresetCombo", true)[0]);
        var reasonEdit = Assert.IsType<MemoEdit>(dialog.Controls.Find("_reasonEdit", true)[0]);
        var validate = typeof(DiscountDialog).GetMethod("ValidateFields", BindingFlags.Instance | BindingFlags.NonPublic)!;

        valueEdit.Value = 10m;

        // Default is Other: empty details must fail validation
        Assert.Equal(DiscountDialog.OtherPreset, dialog.SelectedReasonPreset);
        var args = new object?[] { null };
        Assert.False((bool)validate.Invoke(dialog, args)!);
        Assert.Contains("Other", (string)args[0]!);

        // Selecting a quick preset passes validation without typing details
        presetCombo.SelectedItem = "Staff Meal";
        Assert.True((bool)validate.Invoke(dialog, args)!);
        Assert.Equal("Staff Meal", dialog.Reason);

        // Adding optional details appends to preset
        reasonEdit.Text = "Night shift";
        Assert.Equal("Staff Meal: Night shift", dialog.Reason);

        // Switching back to Other with details passes validation and uses details directly
        presetCombo.SelectedItem = DiscountDialog.OtherPreset;
        Assert.True((bool)validate.Invoke(dialog, args)!);
        Assert.Equal("Night shift", dialog.Reason);
    }

    [Fact]
    public void CompactPosDialogs_DoNotInflateReasonMemoOrHeight()
    {
        using var discount = new DiscountDialog();
        using var priceOverride = new PriceOverrideDialog("Burger", 500m);
        using var serviceCharge = new ServiceChargeDialog();
        using var tableTransfer = new TableTransferDialog([(Guid.NewGuid(), "T-01")]);

        foreach (Form form in new Form[] { discount, priceOverride, serviceCharge, tableTransfer })
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-32000, -32000);
            form.Show();
            Application.DoEvents();
            try
            {
                Assert.True(form.ClientSize.Height < 420, $"{form.GetType().Name} ClientSize.Height ({form.ClientSize.Height}) should be compact (<420).");
                var memos = FindAll<MemoEdit>(form);
                foreach (var memo in memos)
                {
                    Assert.True(memo.Height <= 125, $"{form.GetType().Name} MemoEdit height ({memo.Height}) should stay compact (<=125).");
                }
            }
            finally
            {
                form.Close();
            }
        }
    }

    private static List<T> FindAll<T>(Control root) where T : Control
    {
        var result = new List<T>();
        foreach (Control child in root.Controls)
        {
            if (child is T match)
            {
                result.Add(match);
            }
            result.AddRange(FindAll<T>(child));
        }
        return result;
    }
}
