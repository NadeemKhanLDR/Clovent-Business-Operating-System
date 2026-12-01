using System.Diagnostics;
using System.Reflection;
using Clovent.Desktop.Tests.TestSupport;
using Xunit;

namespace Clovent.Desktop.Tests.Commissioning;

public sealed class ReleaseGuardAndProvisionerTests
{
    [Fact]
    public void ProvisionerCli_UpgradeFlag_ParsesAndRejectsVerifyOnlyCombination()
    {
        var targetDll = RepositoryPaths.ResolveProvisionerAssembly();
        Assert.True(File.Exists(targetDll), $"Expected compiled provisioner assembly at '{targetDll}'.");

        var asm = System.Runtime.Loader.AssemblyLoadContext.Default.Assemblies
            .Concat(AppDomain.CurrentDomain.GetAssemblies())
            .FirstOrDefault(a =>
                string.Equals(a.GetName().Name, "Clovent.Installer.Provisioner", StringComparison.OrdinalIgnoreCase))
            ?? Assembly.LoadFrom(targetDll);
        var programType = asm.GetType("Clovent.Installer.Provisioner.Program", throwOnError: true)!;
        var tryParse = programType.GetMethod("TryParseArguments", BindingFlags.Public | BindingFlags.Static)!;

        // 1. Valid --upgrade
        object?[] validArgs = [new[] { "--server", ".", "--upgrade" }, null, null];
        var ok = (bool)tryParse.Invoke(null, validArgs)!;
        Assert.True(ok);
        Assert.NotNull(validArgs[1]);
        var upgradeProp = validArgs[1]!.GetType().GetProperty("Upgrade")!;
        Assert.True((bool)upgradeProp.GetValue(validArgs[1])!);

        // 2. Invalid --upgrade --verify-only
        object?[] conflictArgs = [new[] { "--upgrade", "--verify-only" }, null, null];
        var conflictOk = (bool)tryParse.Invoke(null, conflictArgs)!;
        Assert.False(conflictOk);
    }

    [Fact]
    public async Task ReleaseGuard_ScanReleasePackage_PassesCleanPackage_AndDetectsViolations()
    {
        var repoRoot = RepositoryPaths.FindRepositoryRoot();
        var scriptPath = Path.Combine(repoRoot, "Tools", "ReleaseGuard", "ScanReleasePackage.ps1");
        Assert.True(File.Exists(scriptPath), $"ReleaseGuard script not found at '{scriptPath}'.");

        var tempRoot = Path.Combine(Path.GetTempPath(), $"cbos-releaseguard-{Guid.NewGuid():N}");
        var cleanDir = Path.Combine(tempRoot, "clean");
        var dirtyPdbDir = Path.Combine(tempRoot, "dirty-pdb");
        var dirtyDevJsonDir = Path.Combine(tempRoot, "dirty-devjson");
        var dirtySecretDir = Path.Combine(tempRoot, "dirty-secret");
        var dirtyBakDir = Path.Combine(tempRoot, "dirty-bak");

        try
        {
            Directory.CreateDirectory(cleanDir);
            File.WriteAllText(Path.Combine(cleanDir, "appsettings.json"), "{\"Logging\":{\"LogLevel\":{\"Default\":\"Information\"}}}");

            Directory.CreateDirectory(dirtyPdbDir);
            File.WriteAllText(Path.Combine(dirtyPdbDir, "Clovent.Desktop.pdb"), "pdb");

            Directory.CreateDirectory(dirtyDevJsonDir);
            File.WriteAllText(Path.Combine(dirtyDevJsonDir, "appsettings.Development.json"), "{}");

            Directory.CreateDirectory(dirtySecretDir);
            File.WriteAllText(Path.Combine(dirtySecretDir, "config.json"), "{\"Password\": \"SuperSecret123\"}");

            Directory.CreateDirectory(dirtyBakDir);
            File.WriteAllText(Path.Combine(dirtyBakDir, "customer.bak"), "bak");

            await AssertScanExitCodeAsync(scriptPath, cleanDir, 0);
            await AssertScanExitCodeAsync(scriptPath, dirtyPdbDir, 1);
            await AssertScanExitCodeAsync(scriptPath, dirtyDevJsonDir, 1);
            await AssertScanExitCodeAsync(scriptPath, dirtySecretDir, 1);
            await AssertScanExitCodeAsync(scriptPath, dirtyBakDir, 1);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task SignReleaseArtifacts_RequireSigningWithoutCert_FailsWithExitCode1()
    {
        var repoRoot = RepositoryPaths.FindRepositoryRoot();
        var signScript = Path.Combine(repoRoot, "Tools", "ReleaseGuard", "SignReleaseArtifacts.ps1");
        Assert.True(File.Exists(signScript), $"Signing script not found at '{signScript}'.");

        var dummyExe = Path.Combine(Path.GetTempPath(), $"cbos-sign-test-{Guid.NewGuid():N}.exe");
        File.WriteAllText(dummyExe, "dummy");

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell",
                ArgumentList = { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", signScript,
                    "-TargetPaths", dummyExe, "-RequireSigning" }
            };
            psi.Environment["CBOS_SIGN_PFX_PATH"] = string.Empty;
            psi.Environment["CBOS_SIGN_THUMBPRINT"] = string.Empty;

            var result = await CliProcess.RunAsync(psi, TimeSpan.FromSeconds(60));
            Assert.True(result.ExitCode == 1, result.ToString());
        }
        finally
        {
            if (File.Exists(dummyExe)) File.Delete(dummyExe);
        }
    }

    private static async Task AssertScanExitCodeAsync(string scriptPath, string targetDir, int expectedExitCode)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powershell",
            ArgumentList = { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", scriptPath, "-ReleaseDir", targetDir }
        };

        var result = await CliProcess.RunAsync(psi, TimeSpan.FromSeconds(60));
        Assert.True(result.ExitCode == expectedExitCode, result.ToString());
    }
}
