using System.Text.Json;
using Clovent.Desktop.Commissioning.Services;
using Clovent.Desktop.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clovent.Desktop.Tests.Commissioning;

[Collection("Workstation state overrides")]
public sealed class CommissioningStateServiceTests : IDisposable
{
    private readonly string _testDir;
    private readonly CommissioningStateService _sut = new();

    public CommissioningStateServiceTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), $"cbos_comm_state_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testDir);

        var machineMarker = Path.Combine(_testDir, "machine_commissioning.json");
        var userMarker = Path.Combine(_testDir, "user_commissioning.json");
        CommissioningStateService.SetTestingOverrides(machineMarker, userMarker);
        DatabaseSecretStore.SetTestingOverrides(Path.Combine(_testDir, "user-database.json"),
            Path.Combine(_testDir, "machine-database.json"));
    }

    public void Dispose()
    {
        CommissioningStateService.ResetTestingOverrides();
        DatabaseSecretStore.ResetTestingOverrides();

        try
        {
            if (Directory.Exists(_testDir))
            {
                Directory.Delete(_testDir, recursive: true);
            }
        }
        catch
        {
        }
    }

    [Fact]
    public void CommissioningStatusResult_IsCommissioned_RequiresAllFiveSignals()
    {
        var result = new CommissioningStatusResult
        {
            Signal1DatabaseConnected = true,
            Signal2SchemaMigrated = true,
            Signal3ActiveAdminExists = true,
            Signal4MasterDataExists = true,
            Signal5MarkerExists = false
        };

        // Any missing signal -> false
        Assert.False(result.IsCommissioned);

        result.Signal5MarkerExists = true;
        // All 5 signals -> true
        Assert.True(result.IsCommissioned);
    }

    [Fact]
    public async Task CheckCommissioningStateAsync_ReturnsNotCommissioned_WhenNoDbConfigured()
    {
        // Arrange
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = "Server=127.0.0.1,1;Database=CBOS_CommissioningUnavailable;Integrated Security=True;Connect Timeout=1"
        }).Build();
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration).BuildServiceProvider();

        // Act
        var result = await _sut.CheckCommissioningStateAsync(services);

        // Assert
        Assert.False(result.IsCommissioned);
        Assert.False(result.Signal1DatabaseConnected);
        Assert.NotNull(result.MissingDetailsMessage);
    }

    [Fact]
    public async Task RecordCommissioningCompleteAsync_WritesValidMarker_ThatPassesVerification()
    {
        // Arrange
        var summary = new CommissioningSummary
        {
            TimestampUtc = DateTimeOffset.UtcNow,
            MachineId = "TEST-MACH-1111-2222",
            AppVersion = "2.0.0.0",
            DatabaseName = "Clovent_UnitTestingDb",
            ServerName = "localhost",
            OrganizationName = "Test Corp",
            CompanyName = "Test Operations LLC",
            BranchName = "Test Branch",
            AdminUserName = "testadmin",
            TerminalName = "Register 1"
        };

        // Act
        await _sut.RecordCommissioningCompleteAsync(summary);

        // Assert
        var record = CommissioningStateService.LoadMarker();
        Assert.NotNull(record);
        Assert.Equal("Test Corp", record.OrganizationName);
        Assert.Equal("Clovent_UnitTestingDb", record.DatabaseName);
        Assert.NotEmpty(record.IntegritySignature);
    }

    [Fact]
    public async Task LoadMarker_RejectsMissingIntegritySignature()
    {
        Assert.False(CommissioningStateService.MarkerExists());
        Assert.Null(CommissioningStateService.LoadMarker());

        var marker = new CommissioningMarker
        {
            CommissionedAtUtc = DateTimeOffset.UtcNow,
            MachineId = "MARKER-TEST",
            ProductVersion = "2.0",
            DatabaseName = "CBOS_MarkerTest",
            OrganizationName = "Marker Test"
        };
        CommissioningStateService.SaveMarker(marker);
        Assert.NotNull(CommissioningStateService.LoadMarker());

        marker.IntegritySignature = string.Empty;
        await File.WriteAllTextAsync(CommissioningStateService.MarkerFilePath, JsonSerializer.Serialize(marker));
        Assert.Null(CommissioningStateService.LoadMarker());
    }

    [Fact]
    public async Task VerifyCommissioningMarker_DetectsTampering_WhenFileIsModified()
    {
        // Arrange: Write a valid marker
        var summary = new CommissioningSummary
        {
            TimestampUtc = DateTimeOffset.UtcNow,
            MachineId = "TEST-MACH-3333-4444",
            AppVersion = "2.0.0.0",
            DatabaseName = "Clovent_TamperTestDb",
            OrganizationName = "Original Org"
        };
        await _sut.RecordCommissioningCompleteAsync(summary);

        // Tamper with the written file by modifying OrganizationName without updating the HMAC
        string userPath = CommissioningStateService.FallbackMarkerFilePath;
        string machinePath = CommissioningStateService.MarkerFilePath;
        string targetPath = File.Exists(machinePath) ? machinePath : userPath;

        var json = await File.ReadAllTextAsync(targetPath);
        var marker = JsonSerializer.Deserialize<CommissioningMarker>(json)!;
        marker.OrganizationName = "Tampered Hacker Org";

        var tamperedJson = JsonSerializer.Serialize(marker, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(targetPath, tamperedJson);

        // Act: Verify tampered marker
        var loaded = CommissioningStateService.LoadMarker();

        // Assert: Cryptographic verification must reject tampered content
        Assert.Null(loaded);
    }
}
