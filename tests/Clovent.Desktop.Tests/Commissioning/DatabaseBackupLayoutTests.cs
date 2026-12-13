using Clovent.Desktop.Commissioning.Database;
using Clovent.Desktop.Commissioning.UI;
using DevExpress.XtraEditors;
using Xunit;

namespace Clovent.Desktop.Tests.Commissioning;

public class DatabaseBackupLayoutTests
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ActionsAndHistoryFitAtMinimumAndInitialSize(bool largeText)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            if (!largeText) SetThreadDpiAwarenessContext(new IntPtr(-4));
            var dir = Directory.CreateTempSubdirectory();
            try
            {
                using var form = new DatabaseBackupRestoreForm(
                    historyStore: new BackupHistoryStore(Path.Combine(dir.FullName, "history.json")),
                    configStore: new BackupConfigurationStore(Path.Combine(dir.FullName, "config.json")),
                    connectionString: "Server=localhost;Initial Catalog=Clovent_BusinessOperatingSystem");
                using var large = new Font("Segoe UI", 17f);
                if (largeText)
                {
                    void Enlarge(Control parent)
                    {
                        foreach (Control c in parent.Controls)
                        {
                            if (c is BaseEdit or SimpleButton or LabelControl) c.Font = large;
                            else Enlarge(c);
                        }
                    }
                    Enlarge(form);
                }
                form.Show();
                form.Refresh();
                if (Environment.GetEnvironmentVariable("CLOVENT_LAYOUT_CAPTURE") is { } path)
                {
                    using var image = new Bitmap(form.Width, form.Height);
                    form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
                    image.Save(largeText ? path.Replace(".png", "-large.png") : path);
                }
                var root = form.Controls.OfType<TableLayoutPanel>().Single();
                foreach (var size in new[] { form.Size, form.MinimumSize })
                {
                    form.Size = size;
                    form.PerformLayout();
                    var memo = root.Controls.OfType<MemoEdit>().Single();
                    Assert.True(memo.Height >= 120 && memo.Bottom <= root.Height);
                    Assert.Equal(2, root.Controls.OfType<GroupControl>().Count());
                    foreach (var group in root.Controls.OfType<GroupControl>())
                    {
                        var panel = group.Controls.OfType<TableLayoutPanel>().Single();
                        foreach (Control child in panel.Controls)
                        {
                            Assert.True(panel.ClientRectangle.Contains(child.Bounds), $"{child.Text} {child.Bounds} in {panel.ClientSize}");
                            if (child is CheckEdit check)
                                Assert.True(check.Width >= TextRenderer.MeasureText(check.Text, check.Font).Width + 16, check.Text);
                            if (child is SimpleButton)
                                Assert.True(child.Width >= child.PreferredSize.Width, child.Text);
                        }
                    }
                }
            }
            catch (Exception ex) { error = ex; }
            finally { dir.Delete(true); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(error);
    }
}
