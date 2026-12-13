using System.Runtime.CompilerServices;

namespace Clovent.Desktop.Tests.TestSupport;

internal static class TestRepositoryPaths
{
    public static string Root { get; } = FindRoot();

    public static string ReleaseGuardScript(string fileName)
    {
        var configuredDirectory = Environment.GetEnvironmentVariable("CBOS_TEST_RELEASE_GUARD_DIR");
        var directory = string.IsNullOrWhiteSpace(configuredDirectory)
            ? Path.Combine(Root, "Tools", "ReleaseGuard")
            : configuredDirectory;
        return Path.Combine(directory, fileName);
    }

    public static string ProvisionerAssembly()
    {
        var configuredAssembly = Environment.GetEnvironmentVariable("CBOS_TEST_PROVISIONER_ASSEMBLY");
        if (!string.IsNullOrWhiteSpace(configuredAssembly))
        {
            return configuredAssembly;
        }

        var relative = Path.Combine("net10.0-windows", "win-x64", "Clovent.Installer.Provisioner.dll");
        var bin = Path.Combine(Root, "installer", "Clovent.Installer.Provisioner", "bin");
        var debug = Path.Combine(bin, "Debug", relative);
        return File.Exists(debug) ? debug : Path.Combine(bin, "Release", relative);
    }

    private static string FindRoot([CallerFilePath] string sourceFile = "")
    {
        var directory = new FileInfo(sourceFile).Directory;
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Clovent.BusinessOperatingSystem.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("The canonical CBOS solution could not be located from the test project.");
    }
}
