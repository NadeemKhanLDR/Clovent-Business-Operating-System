using System.Runtime.ExceptionServices;
using Clovent.Desktop.Forms.Catalog.Products;
using Xunit;

namespace Clovent.Desktop.Tests.Catalog;

public sealed class ProductEditFormLayoutTests
{
    [Theory]
    [InlineData(true, 9f)]
    [InlineData(false, 9f)]
    [InlineData(true, 18f)]
    [InlineData(false, 18f)]
    public void FieldsKeepTheirOwnRowsAndFooterAtNormalAndLargeFonts(bool isNew, float fontSize)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                VerifyLayout(isNew, fontSize);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private static void VerifyLayout(bool isNew, float fontSize)
    {
        using var font = new System.Drawing.Font("Segoe UI", fontSize);
        var unitId = Guid.NewGuid();
        using var dialog = new ProductEditForm(
            isNew ? "New Product" : "Edit Product", [], [], [], [(unitId, "EA - Each")],
            name: "Synthetic Soda", sku: "TEST-SODA", baseUnitOfMeasureId: unitId,
            taxRatePercentage: 15m, taxIsInclusive: true, isNew: isNew);
        // Lay out the real controls without showing a form or loading persisted placement.
        dialog.ClientSize = new System.Drawing.Size(850, 690);
        var fields = Assert.Single(dialog.Controls.OfType<TableLayoutPanel>());
        foreach (Control control in fields.Controls)
        {
            control.Font = font;
            if (control is DevExpress.XtraEditors.BaseEdit editor)
            {
                editor.LookAndFeel.SetSkinStyle("WXI");
            }
        }

        dialog.PerformLayout();
        fields.PerformLayout();
        var footer = Assert.Single(dialog.Controls.OfType<FlowLayoutPanel>());
        Assert.All(fields.Controls.Cast<Control>(), control =>
            Assert.True(control.Width > 0 && control.Height > 0, $"Control {control.Name} has no layout area."));
        var previousBottom = 0;
        for (var row = 0; row < 7; row++)
        {
            var label = Assert.IsType<Label>(fields.GetControlFromPosition(0, row));
            var editor = Assert.IsAssignableFrom<DevExpress.XtraEditors.BaseEdit>(fields.GetControlFromPosition(1, row));
            Assert.True(previousBottom < Math.Min(label.Top, editor.Top), $"Row {row} overlaps or touches the previous row.");
            Assert.True(label.Right <= editor.Left, $"Label and editor intersect in row {row}.");
            Assert.True(fields.ClientRectangle.Contains(editor.Bounds), $"Editor in row {row} is clipped.");
            Assert.True(label.Width >= label.PreferredSize.Width, $"Label in row {row} is clipped.");
            Assert.True(editor.Height >= editor.PreferredSize.Height, $"Editor in row {row} is too short.");
            previousBottom = Math.Max(label.Bottom, editor.Bottom);
        }

        var taxInclusive = Assert.IsType<DevExpress.XtraEditors.CheckEdit>(fields.GetControlFromPosition(0, 7));
        Assert.Equal(2, fields.GetColumnSpan(taxInclusive));
        Assert.True(taxInclusive.Top > previousBottom, "The checkbox does not clear the tax editor.");
        Assert.True(fields.Top + taxInclusive.Bottom < footer.Top);
        for (var row = 0; row < 7; row++)
        {
            var label = fields.GetControlFromPosition(0, row)!;
            var editor = fields.GetControlFromPosition(1, row)!;
            Assert.InRange(Math.Abs(label.Top + label.Height / 2 - editor.Top - editor.Height / 2), 0, 1);
        }
        var ok = Assert.IsAssignableFrom<Control>(dialog.AcceptButton);
        var cancel = Assert.IsAssignableFrom<Control>(dialog.CancelButton);
        Assert.Same(footer, ok.Parent);
        Assert.Same(footer, cancel.Parent);
        Assert.True(footer.ClientRectangle.Contains(ok.Bounds));
        Assert.True(footer.ClientRectangle.Contains(cancel.Bounds));
        Assert.False(ok.Bounds.IntersectsWith(cancel.Bounds), "The dialog buttons overlap.");
        Assert.Equal(isNew, fields.GetControlFromPosition(1, 1)!.Enabled);
        Assert.Equal("Synthetic Soda", dialog.NameValue);
        Assert.Equal("TEST-SODA", dialog.SkuValue);
        Assert.Equal(unitId, dialog.BaseUnitOfMeasureId);
        Assert.Equal(15m, dialog.TaxRatePercentage);
        Assert.True(dialog.TaxIsInclusive);
    }
}
