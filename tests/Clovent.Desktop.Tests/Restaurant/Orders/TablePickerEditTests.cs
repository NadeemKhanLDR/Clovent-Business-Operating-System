using System.Runtime.ExceptionServices;
using Clovent.Desktop.Restaurant.Orders;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Orders;

public sealed class TablePickerEditTests
{
    private static void RunOnSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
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

    [Fact]
    public void TablePicker_InitializesWithNoTable_AndResetsCleanly()
    {
        RunOnSta(() =>
        {
            using var picker = new TablePickerEdit();
            Assert.Null(picker.SelectedId);
            Assert.Equal("(No Table)", picker.EditValue);
            Assert.Contains("(No Table)", picker.Properties.Items.Cast<object>());

            var t1 = Guid.NewGuid();
            var t2 = Guid.NewGuid();
            picker.LoadItems([(t1, "T-01 (Available)"), (t2, "T-02 (Occupied)")]);

            picker.SelectId(t1);
            Assert.Equal(t1, picker.SelectedId);
            Assert.Equal("T-01 (Available)", picker.EditValue);

            picker.SelectId(null);
            Assert.Null(picker.SelectedId);
            Assert.Equal("(No Table)", picker.EditValue);
        });
    }

    [Fact]
    public void TablePicker_SelectIdBeforeLoadItems_ResolvesOnceLoaded()
    {
        RunOnSta(() =>
        {
            using var picker = new TablePickerEdit();
            var t1 = Guid.NewGuid();

            picker.SelectId(t1);
            Assert.Equal(t1, picker.SelectedId);

            picker.LoadItems([(t1, "T-01 (Occupied)")]);
            Assert.Equal(t1, picker.SelectedId);
            Assert.Equal("T-01 (Occupied)", picker.EditValue);
        });
    }
}
