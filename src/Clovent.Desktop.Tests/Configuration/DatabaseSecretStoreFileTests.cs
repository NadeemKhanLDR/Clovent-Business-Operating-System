using Clovent.Desktop.Configuration;
using Xunit;

namespace Clovent.Desktop.Tests.Configuration;

[CollectionDefinition("Database configuration file overrides", DisableParallelization = true)]
public sealed class DatabaseConfigurationFileCollection;

[Collection("Database configuration file overrides")]
public sealed class DatabaseSecretStoreFileTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"CBOS_DBConfig_{Guid.NewGuid():N}");
    private readonly string _userPath;
    private readonly string _machinePath;

    public DatabaseSecretStoreFileTests()
    {
        _userPath = Path.Combine(_root, "User", "database.config.json");
        _machinePath = Path.Combine(_root, "Machine", "database.config.json");
        DatabaseSecretStore.SetTestingOverrides(_userPath, _machinePath);
    }

    [Fact]
    public void Load_UsesCommissionedFileOverUserFallback()
    {
        DatabaseSecretStore.Save(Settings("UserTest"));
        Assert.Equal("UserTest", DatabaseSecretStore.Load()!.Database);

        DatabaseSecretStore.Save(Settings("CommissionedTest"), machineLevel: true);

        Assert.Equal(_machinePath, DatabaseSecretStore.GetConfigFilePath());
        Assert.Equal("CommissionedTest", DatabaseSecretStore.Load()!.Database);

        DatabaseSecretStore.Save(Settings("UpdatedCommissionedTest"));

        Assert.Equal("UpdatedCommissionedTest", DatabaseSecretStore.Load()!.Database);
        Assert.Contains("UserTest", File.ReadAllText(_userPath));
    }

    [Fact]
    public void Load_DoesNotUseStaleFallbackWhenMachineConfigIsInvalid()
    {
        DatabaseSecretStore.Save(Settings("UserTest"));
        File.WriteAllText(DatabaseSecretStore.GetMachineConfigFilePath(), "{");

        Assert.Throws<InvalidDataException>(() => DatabaseSecretStore.ResolveConnectionString());
    }

    [Fact]
    public void Save_FailedReplacePreservesPreviousConfigAndRemovesTemporaryFile()
    {
        DatabaseSecretStore.Save(Settings("OriginalTest"), machineLevel: true);
        var original = File.ReadAllText(_machinePath);

        // Direct writes are allowed through this handle, but replacing the file is blocked.
        using (File.Open(_machinePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            Assert.ThrowsAny<IOException>(() => DatabaseSecretStore.Save(Settings("ChangedTest"), machineLevel: true));
        }

        Assert.Equal(original, File.ReadAllText(_machinePath));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(_machinePath)!, "*.tmp"));

        DatabaseSecretStore.Save(Settings("ChangedTest"), machineLevel: true);
        Assert.Equal("ChangedTest", DatabaseSecretStore.Load()!.Database);
    }

    private static DatabaseConnectionSettings Settings(string database) => new()
    {
        Server = "(localdb)\\MSSQLLocalDB",
        Database = database,
        UseWindowsAuthentication = true
    };

    public void Dispose()
    {
        DatabaseSecretStore.ResetTestingOverrides();
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
