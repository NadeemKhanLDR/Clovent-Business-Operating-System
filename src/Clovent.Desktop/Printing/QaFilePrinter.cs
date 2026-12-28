#if DEBUG && CBOS_QA_DEBUG
namespace Clovent.Desktop.Printing;

internal static class QaFilePrinter
{
    internal static async Task WriteAsync(string folder, Guid id, string text, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, $"{id:N}.txt");
        var staging = Path.Combine(folder, $"{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllTextAsync(staging, text, token).ConfigureAwait(false);
            try
            {
                File.Move(staging, target);
            }
            catch (IOException) when (File.Exists(target))
            {
                if (await File.ReadAllTextAsync(target, token).ConfigureAwait(false) != text)
                    throw new InvalidOperationException("QA receipt ID already has different contents.");
            }
        }
        finally
        {
            File.Delete(staging);
        }
    }

    /// <summary>
    /// Writes a brand-new QA output file exclusively (fails if the destination already exists),
    /// used by explicit failed-receipt recovery so duplicate output is impossible.
    /// </summary>
    internal static async Task<string> WriteNewAsync(string folder, string fileName, string text, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, fileName);
        if (File.Exists(target))
        {
            throw new IOException($"QA output file already exists: {target}");
        }

        var staging = Path.Combine(folder, $"{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllTextAsync(staging, text, token).ConfigureAwait(false);
            if (File.Exists(target))
            {
                throw new IOException($"QA output file already exists: {target}");
            }
            File.Move(staging, target);
            return target;
        }
        finally
        {
            File.Delete(staging);
        }
    }
}
#endif
