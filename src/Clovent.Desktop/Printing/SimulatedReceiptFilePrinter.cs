namespace Clovent.Desktop.Printing;

/// <summary>
/// Non-interactive simulated receipt file printer used only for explicit, authorized
/// recovery of failed receipt print jobs in supported Debug QA builds.
/// Never opens a Windows Save As dialog. In any non-QA build every call fails closed.
/// </summary>
internal static class SimulatedReceiptFilePrinter
{
    internal const string TargetId = "qa-simulated-file";
    internal const string DisplayName = "QA Simulated File Printer (non-interactive, no Save As)";

#if DEBUG && CBOS_QA_DEBUG
    internal static bool IsSupported => true;

    internal static async Task<string> WriteVerifiedAsync(
        string folder,
        string fileName,
        string expectedText,
        CancellationToken cancellationToken)
    {
        var path = await QaFilePrinter.WriteNewAsync(folder, fileName, expectedText, cancellationToken).ConfigureAwait(false);

        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"QA simulated receipt output was not created at '{path}'.");
        }

        var readable = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(readable))
        {
            throw new InvalidOperationException($"QA simulated receipt output at '{path}' is empty.");
        }

        if (!string.Equals(readable, expectedText, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"QA simulated receipt output at '{path}' does not match the expected reprint payload.");
        }

        return path;
    }
#else
    internal static bool IsSupported => false;

    internal static Task<string> WriteVerifiedAsync(
        string folder,
        string fileName,
        string expectedText,
        CancellationToken cancellationToken) =>
        Task.FromException<string>(new InvalidOperationException(
            "QA simulated file printer is only available in supported Debug QA builds; recovery failed closed."));
#endif
}
