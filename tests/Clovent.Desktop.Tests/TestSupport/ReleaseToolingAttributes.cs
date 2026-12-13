using Xunit;

namespace Clovent.Desktop.Tests.TestSupport;

internal static class ReleaseTooling
{
    public const string Category = "ReleaseTooling";
    private const string OptInVariable = "CBOS_RUN_RELEASE_TOOLING_TESTS";

    public static string? SkipReason =>
        string.Equals(Environment.GetEnvironmentVariable(OptInVariable), "1", StringComparison.Ordinal)
            ? null
            : $"Requires Antigravity release tooling. Set {OptInVariable}=1 to run these checks.";
}

[AttributeUsage(AttributeTargets.Method)]
internal sealed class ReleaseFactAttribute : FactAttribute
{
    public ReleaseFactAttribute() => Skip = ReleaseTooling.SkipReason;
}

[AttributeUsage(AttributeTargets.Method)]
internal sealed class ReleaseTheoryAttribute : TheoryAttribute
{
    public ReleaseTheoryAttribute() => Skip = ReleaseTooling.SkipReason;
}
