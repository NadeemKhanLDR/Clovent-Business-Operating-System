#if DEBUG
using Clovent.Desktop.Printing;
using Xunit;

namespace Clovent.Desktop.Tests.Printing;

public class QaFilePrinterTests
{
    [Fact]
    public async Task RetriesPreserveOriginalAndCancelledWritesLeaveNoFiles()
    {
        var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var id = Guid.NewGuid();
        try
        {
            await QaFilePrinter.WriteAsync(folder, id, "original", default);
            await QaFilePrinter.WriteAsync(folder, id, "original", default);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                QaFilePrinter.WriteAsync(folder, id, "changed", default));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                QaFilePrinter.WriteAsync(folder, Guid.NewGuid(), "cancelled", new CancellationToken(true)));
            Assert.Equal("original", await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(folder))));
        }
        finally
        {
            File.Delete(Path.Combine(folder, $"{id:N}.txt"));
            if (Directory.Exists(folder)) Directory.Delete(folder);
        }
    }
}
#endif
