using System.Reflection;
using Xunit;

namespace Clovent.Restaurant.Infrastructure.Tests.Concurrency;

public sealed class TransactionWorkerBuildTests
{
    [Fact]
    public void CopiedTransactionWorker_MatchesTestAssemblyBuildConfiguration()
    {
        const string workerName = "Clovent.Transaction.TestWorker";
        var workerDirectory = Path.Combine(AppContext.BaseDirectory, "TransactionWorker");
        var workerPath = Path.Combine(workerDirectory, $"{workerName}.dll");
        Assert.True(File.Exists(workerPath), $"The transaction worker was not copied to '{workerPath}'.");
        Assert.True(File.Exists(Path.Combine(workerDirectory, $"{workerName}.runtimeconfig.json")));
        Assert.True(File.Exists(Path.Combine(workerDirectory, $"{workerName}.deps.json")));

        var expected = typeof(TransactionWorkerBuildTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>();
        var actual = Assembly.LoadFile(workerPath).GetCustomAttribute<AssemblyConfigurationAttribute>();
        Assert.NotNull(expected);
        Assert.NotNull(actual);
        Assert.Equal(expected.Configuration, actual.Configuration);
    }
}
