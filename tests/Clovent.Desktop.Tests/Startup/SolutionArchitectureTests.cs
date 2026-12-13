using System.Text.RegularExpressions;
using System.Xml.Linq;
using Clovent.Desktop.Tests.TestSupport;
using Xunit;

namespace Clovent.Desktop.Tests.Startup;

public sealed class SolutionArchitectureTests
{
    [Theory]
    [InlineData("Clovent.Inventory", "Clovent.Domain,Clovent.Catalog,Clovent.MasterData")]
    [InlineData("Clovent.Inventory.Application", "Clovent.Inventory,Clovent.Catalog,Clovent.MasterData")]
    [InlineData("Clovent.Inventory.Infrastructure", "Clovent.Inventory,Clovent.Inventory.Application,Clovent.Catalog,Clovent.MasterData,Clovent.Platform")]
    [InlineData("Clovent.Restaurant.Application", "Clovent.Restaurant,Clovent.Platform,Clovent.Catalog,Clovent.Catalog.Application,Clovent.Identity,Clovent.Identity.Application,Clovent.Inventory,Clovent.Inventory.Application,Clovent.MasterData")]
    public void ProjectReferencesMatchReviewedBoundaries(string project, string approvedReferences)
    {
        var path = Path.Combine(TestRepositoryPaths.Root, "src", project, project + ".csproj");
        var actual = XDocument.Load(path).Descendants("ProjectReference")
            .Select(reference => Path.GetFileNameWithoutExtension((string?)reference.Attribute("Include")) ?? "")
            .Order(StringComparer.Ordinal);

        Assert.Equal(approvedReferences.Split(',').Order(StringComparer.Ordinal), actual);
    }

    [Fact]
    public void RestaurantApplicationUsesOnlyReviewedPlatformNamespaces()
    {
        var project = Path.Combine(TestRepositoryPaths.Root, "src", "Clovent.Restaurant.Application");
        var allowed = new HashSet<string>(StringComparer.Ordinal) { "CircuitBreakers", "Execution", "Printing", "Sync" };
        foreach (var file in Directory.EnumerateFiles(project, "*.cs", SearchOption.AllDirectories))
        {
            var relativePath = Path.GetRelativePath(project, file);
            if (relativePath.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
                continue;

            foreach (Match match in Regex.Matches(File.ReadAllText(file), @"\bClovent\.Platform\.(\w+)"))
                Assert.True(allowed.Contains(match.Groups[1].Value), $"{relativePath} uses {match.Value} outside the reviewed Platform contracts.");
        }
    }

    [Fact]
    public void CanonicalSolutionContains42ExistingProjectsAndOnlyX64()
    {
        var root = TestRepositoryPaths.Root;
        var solution = XDocument.Load(Path.Combine(root, "Clovent.BusinessOperatingSystem.slnx"));

        Assert.Equal("x64", (string?)Assert.Single(solution.Root!.Element("Configurations")!.Elements("Platform")).Attribute("Name"));
        var projects = solution.Descendants("Project").ToArray();
        Assert.Equal(42, projects.Length);
        Assert.All(projects, project =>
        {
            var path = (string)project.Attribute("Path")!;
            Assert.True(File.Exists(Path.Combine(root, path)), $"Missing project {path}.");
        });
    }
}
