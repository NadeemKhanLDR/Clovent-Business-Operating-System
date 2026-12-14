using Clovent.Desktop.Tests.TestSupport;
using Xunit;

namespace Clovent.Desktop.Tests.Commissioning;

public sealed class SignInSafetyTests
{
    [Fact]
    public void StartupAlwaysRequiresAnInteractiveSignIn()
    {
        var root = Path.Combine(TestRepositoryPaths.Root, "src", "Clovent.Desktop");
        var program = File.ReadAllText(Path.Combine(root, "Program.cs"));
        Assert.Contains("loginForm.ShowDialog()", program);
        Assert.DoesNotContain("new LoginRequest(", program);
        var login = File.ReadAllText(Path.Combine(root, "Forms", "Identity", "LoginForm.cs"));
        Assert.DoesNotContain("MachineFingerprint.GetCurrentMachineId", login);
        Assert.DoesNotMatch(@"txtPassword\.Text\s*=\s*[^;]*""[^""]+""", login);
    }

    [Fact]
    public void DevelopmentSeedDoesNotEmbedOrResetAnExistingPassword()
    {
        var path = Path.Combine(TestRepositoryPaths.Root, "src", "Clovent.Desktop", "Seed", "DevelopmentUserSeedStartupTask.cs");
        var seed = File.ReadAllText(path);
        Assert.Contains("CBOS_DEMO_PASSWORD", seed);
        Assert.DoesNotContain("const string DemoPassword", seed);
        Assert.DoesNotContain("ResetFailedAttempts", seed);
        Assert.DoesNotContain("RepairCredentialsIfMismatchedAsync", seed);
    }
}
