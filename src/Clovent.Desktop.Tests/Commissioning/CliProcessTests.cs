using System.Diagnostics;
using Clovent.Desktop.Tests.TestSupport;
using Xunit;

namespace Clovent.Desktop.Tests.Commissioning;

public sealed class CliProcessTests
{
    [Fact]
    public async Task CliProcess_DrainsBothStreamsPastPipeCapacity()
    {
        const int characters = 128 * 1024;
        var result = await CliProcess.RunAsync(PowerShell("""
            [Console]::Out.Write('o' * 131072)
            [Console]::Error.Write('e' * 131072)
            exit 64
            """), TimeSpan.FromSeconds(30));

        Assert.Equal(64, result.ExitCode);
        Assert.Equal(new string('o', characters), result.StandardOutput);
        Assert.Equal(new string('e', characters), result.StandardError);
    }

    [Fact]
    public async Task CliProcess_TimesOutAndTerminatesChildProcessTree()
    {
        using var state = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var directory = Directory.CreateTempSubdirectory("cbos-cli-tree-");
        var pidFile = Path.Combine(directory.FullName, "pids.txt");
        var startInfo = PowerShell("""
            $ErrorActionPreference = 'Stop'
            $child = Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -ArgumentList '-NoProfile -Command Start-Sleep -Seconds 60' -WindowStyle Hidden -PassThru
            [IO.File]::WriteAllLines($env:CBOS_CLI_TEST_PIDS, [string[]]@($PID, $child.Id))
            [Console]::Error.WriteLine('child started')
            $child.WaitForExit()
            """);
        startInfo.Environment["CBOS_CLI_TEST_PIDS"] = pidFile;

        try
        {
            var failure = await Assert.ThrowsAsync<TimeoutException>(() =>
                CliProcess.RunAsync(startInfo, TimeSpan.FromSeconds(10)));
            Assert.Contains("exceeded", failure.Message);
            Assert.Contains("child started", failure.Message);
            var pids = await File.ReadAllLinesAsync(pidFile, state.Token);
            Assert.Equal(2, pids.Length);
            foreach (var pid in pids)
            {
                using var process = FindProcess(int.Parse(pid));
                if (process is not null)
                {
                    await process.WaitForExitAsync(state.Token).WaitAsync(TimeSpan.FromSeconds(5));
                }
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static ProcessStartInfo PowerShell(string script) =>
        new("powershell.exe") { ArgumentList = { "-NoProfile", "-NonInteractive", "-Command", script } };

    private static Process? FindProcess(int pid)
    {
        try
        {
            return Process.GetProcessById(pid);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
