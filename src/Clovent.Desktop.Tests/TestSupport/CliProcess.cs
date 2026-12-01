using System.Diagnostics;

namespace Clovent.Desktop.Tests.TestSupport;

internal static class CliProcess
{
    internal sealed record Result(int ExitCode, string StandardOutput, string StandardError)
    {
        public override string ToString() =>
            $"Exit code {ExitCode}{Environment.NewLine}stdout: {StandardOutput}{Environment.NewLine}stderr: {StandardError}";
    }

    internal static async Task<Result> RunAsync(ProcessStartInfo startInfo, TimeSpan timeout)
    {
        startInfo.UseShellExecute = false;
        startInfo.CreateNoWindow = true;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Could not start '{startInfo.FileName}'.");
        using var stopReading = new CancellationTokenSource();
        var stdout = process.StandardOutput.ReadToEndAsync(stopReading.Token);
        var stderr = process.StandardError.ReadToEndAsync(stopReading.Token);
        var completion = Task.WhenAll(process.WaitForExitAsync(stopReading.Token), stdout, stderr);

        try
        {
            await completion.WaitAsync(timeout);
        }
        catch (TimeoutException timeoutError)
        {
            try
            {
                if (!process.HasExited)
                {
                    try
                    {
                        process.Kill(entireProcessTree: true);
                    }
                    catch (InvalidOperationException) when (process.HasExited)
                    {
                        // The process exited between checking its state and attempting termination.
                    }
                }

                await completion.WaitAsync(TimeSpan.FromSeconds(5));
            }
            catch (Exception cleanupError)
            {
                stopReading.Cancel();
                throw new TimeoutException(
                    $"'{startInfo.FileName}' (PID {process.Id}) exceeded {timeout}. Process or stream cleanup failed.",
                    new AggregateException(timeoutError, cleanupError));
            }

            throw new TimeoutException(
                $"'{startInfo.FileName}' (PID {process.Id}) exceeded {timeout}.{Environment.NewLine}" +
                new Result(process.ExitCode, await stdout, await stderr), timeoutError);
        }

        return new Result(process.ExitCode, await stdout, await stderr);
    }
}
