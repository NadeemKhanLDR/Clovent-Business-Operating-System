using Clovent.Desktop.Commissioning.Database;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Clovent.Desktop.Tests.Commissioning;

public sealed class InitializationLockTests
{
    private sealed class StartupSqlFactAttribute : FactAttribute
    {
        public StartupSqlFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CBOS_STARTUP_QA_SQL")))
                Skip = "Requires CBOS_STARTUP_QA_SQL for a local QA database.";
        }
    }

    [StartupSqlFact]
    public async Task ConcurrentInitializationWaitsAndReleasesAfterDisposal()
    {
        var options = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("CBOS_STARTUP_QA_SQL"));
        Assert.Equal("localhost", options.DataSource);
        Assert.Contains("_MenuQA_", options.InitialCatalog);
        Assert.True(options.IntegratedSecurity);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var cs = options.ConnectionString;
        Task<SqlConnection> waiting;
        await using (var first = await InitializationLock.AcquireAsync(cs, timeout.Token))
        {
            await using var observer = new SqlConnection(cs);
            await observer.OpenAsync(timeout.Token);
            await using var query = observer.CreateCommand();
            query.CommandText = "SELECT APPLOCK_TEST('public','Clovent.DatabaseInitialization','Exclusive','Session')";
            Assert.Equal(0, await query.ExecuteScalarAsync(timeout.Token));
            waiting = InitializationLock.AcquireAsync(cs, timeout.Token);
            Assert.False(waiting.IsCompleted);
        }
        await using var next = await waiting;
        Assert.Equal(System.Data.ConnectionState.Open, next.State);
    }
}
