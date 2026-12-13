using System.Drawing;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using Clovent.Desktop.MasterData.FiscalYears;
using DevExpress.XtraEditors;
using Xunit;

namespace Clovent.Desktop.Tests.MasterData;

public sealed class FiscalYearEditFormLayoutTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DatesHaveSeparateAlignedRowsAndRespectEditMode(bool isNew)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var start = new DateOnly(2026, 1, 1);
                var end = new DateOnly(2026, 12, 31);
                using var font = new Font("Segoe UI", 16);
                using var dialog = new FiscalYearEditForm("Fiscal Year Layout Test", "FY2026", start, end, isNew);
                dialog.Font = font;
                dialog.Show();
                var fields = Assert.IsType<TableLayoutPanel>(dialog.Controls["_contentPanel"]);
                var startEditor = Assert.IsType<DateEdit>(fields.GetControlFromPosition(1, 1));
                var endEditor = Assert.IsType<DateEdit>(fields.GetControlFromPosition(1, 2));
                var endLabel = Assert.IsType<Label>(fields.GetControlFromPosition(0, 2));
                var footer = Assert.IsType<FlowLayoutPanel>(dialog.Controls["_buttonPanel"]);

                Assert.True(startEditor.Bottom < endEditor.Top);
                Assert.InRange(endLabel.Top + endLabel.Height / 2, endEditor.Top, endEditor.Bottom);
                Assert.True(fields.ClientRectangle.Contains(endEditor.Bounds));
                Assert.True(fields.Bottom <= footer.Top, "The footer must reserve space below the fields.");
                foreach (var editor in new[] { startEditor, endEditor })
                {
                    Assert.True(editor.Enabled);
                    Assert.Equal(!isNew, editor.Properties.ReadOnly);
                    Assert.Equal(isNew, editor.Properties.Buttons[0].Visible);
                }
                Assert.Equal(start, dialog.StartDate);
                Assert.Equal(end, dialog.EndDate);
                Assert.Equal("Save", ((Control)dialog.AcceptButton!).Text);
                dialog.Hide();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)));
        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
