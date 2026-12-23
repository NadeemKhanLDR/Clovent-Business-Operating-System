using Clovent.Authentication.Credentials;
using Clovent.Authentication.Infrastructure.Security;
using Clovent.Desktop.Login;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Clovent.Desktop.Tests.Login;

public partial class LoginServiceTests
{
#if DEBUG
    private const string LocalSql = "Server=.;Database=Clovent_BusinessOperatingSystem;Integrated Security=true";
    private static string Password() => Guid.NewGuid().ToString("N") + "Aa1!";
    private static string NewPin() => System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
    private static IConfigurationRoot Settings() => new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?>
        {
            ["Platform:EnvironmentName"] = "Development",
            ["QaAutoLogin:Enabled"] = "TRUE",
            ["QaAutoLogin:CredentialKey"] = "CBOS-QA-AutoLogin",
            ["QaAutoLogin:AuthenticationMode"] = "paSSword",
            ["QaAutoLogin:Username"] = "alice",
            ["QaAutoLogin:StartupForm"] = "pOs"
        }).Build();

    private static QaAutoLogin Startup(IConfiguration config, Func<string?> secret,
        string environment = "Development", string sql = LocalSql, bool licensed = true, bool verified = true)
        => new(config, environment, sql, licensed, _ => Task.FromResult<Guid?>(verified ? Guid.NewGuid() : null),
            (_, _) => secret());

    private static Task<(string? Module, string? Error)> Attempt(QaAutoLogin qa, Fixture f, bool allowed = true)
        => qa.TryAsync(f.LoginService, f.CurrentSession, _ => Task.FromResult(allowed), () => true);

    [Theory]
    [InlineData("main", "backoffice")]
    [InlineData("BO", "backoffice")]
    [InlineData("pOs", "pos")]
    public async Task ExplicitShortcutUsesEnrolledLoginWithAutomaticStartupOff(string shortcut, string expected)
    {
        Assert.False(QaAutoLogin.OnTestMachine("OTHER-PC"));
        Assert.True(QaAutoLogin.IsShortcut(shortcut));
        Assert.False(QaAutoLogin.IsShortcut("boss"));
        var f = BuildFixture();
        var password = Password();
        CreateActiveUserWithPassword(f, password);
        var config = Settings();
        config["QaAutoLogin:Enabled"] = "false";
        var qa = Startup(config, () => password);
        Assert.Null((await Attempt(qa, f)).Module);
        var result = await qa.TryAsync(f.LoginService, f.CurrentSession, key => Task.FromResult(key == expected),
            () => true, shortcut);
        Assert.Equal(expected, result.Module);
        Assert.True(f.CurrentSession.IsAuthenticated);
    }

    [Theory]
    [InlineData("bO", "Password", "backoffice")]
    [InlineData("pOs", "Password", "pos")]
    [InlineData("mAiN", "pIn", "backoffice")]
    public async Task Qa_AuthenticatesOnce_LogoutStaysManual_UntilRestart(string form, string mode, string module)
    {
        var f = BuildFixture();
        var password = Password();
        var pin = NewPin();
        var (user, credentials) = CreateActiveUserWithPassword(f, password);
        credentials.SetPin(PinHash.Create(new Pbkdf2PinHasher().Hash(pin)), DateTimeOffset.UtcNow);
        var config = Settings();
        config["QaAutoLogin:StartupForm"] = form;
        config["QaAutoLogin:AuthenticationMode"] = mode;
        int reads = 0;
        string Read() { reads++; return mode == "pIn" ? pin : password; }
        var qa = Startup(config, Read);
        string? checkedModule = null;
        var attempt = qa.TryAsync(f.LoginService, f.CurrentSession, m => Task.FromResult((checkedModule = m) == module), () => true);
        Assert.Null((await Attempt(qa, f)).Module);
        Assert.Equal(module, (await attempt).Module);
        Assert.Equal(module, checkedModule);
        Assert.Equal(user.Id.Value, f.CurrentSession.UserId);
        var id = f.CurrentSession.SessionId;
        Assert.NotNull(id);
        await f.LoginService.SignOutAsync();
        Assert.Null((await Attempt(qa, f)).Module);
        Assert.False(f.CurrentSession.IsAuthenticated);
        Assert.Equal(1, reads);
        Assert.Equal(module, (await Attempt(Startup(config, Read), f)).Module);
        Assert.NotEqual(id, f.CurrentSession.SessionId);
    }

    [Theory]
    [InlineData("wrong password")]
    [InlineData("wrong PIN")]
    [InlineData("missing")]
    [InlineData("unknown")]
    [InlineData("inactive")]
    [InlineData("locked")]
    [InlineData("retrieval failure")]
    [InlineData("denied POS")]
    [InlineData("denied Main")]
    public async Task Qa_Failure_LeavesNoSession_OrSecret(string reason)
    {
        var f = BuildFixture();
        var password = Password();
        var (user, credentials) = CreateActiveUserWithPassword(f, password);
        var config = Settings();
        if (reason == "unknown") config["QaAutoLogin:Username"] = "unknown";
        if (reason == "inactive") user.Deactivate();
        if (reason == "locked") user.Lock();
        if (reason == "denied Main") config["QaAutoLogin:StartupForm"] = "Main";
        var pin = NewPin();
        if (reason == "wrong PIN")
        {
            config["QaAutoLogin:AuthenticationMode"] = "PIN";
            credentials.SetPin(PinHash.Create(new Pbkdf2PinHasher().Hash(pin)), DateTimeOffset.UtcNow);
        }
        var wrong = reason == "wrong PIN" ? new string(pin.Select(c => c == '9' ? '8' : '9').ToArray()) : Password();
        int reads = 0;
        var qa = Startup(config, () =>
        {
            reads++;
            return reason switch
            {
                "missing" => null,
                "retrieval failure" => throw new InvalidOperationException(password),
                "wrong PIN" or "wrong password" => wrong,
                _ => password
            };
        });
        var result = await Attempt(qa, f, !reason.StartsWith("denied"));
        Assert.Null(result.Module);
        Assert.NotNull(result.Error);
        Assert.False(result.Error.Contains(password) || result.Error.Contains(wrong));
        Assert.False(f.CurrentSession.IsAuthenticated);
        Assert.Null((await Attempt(qa, f)).Module);
        Assert.Equal(1, reads);
    }

    [Theory]
    [InlineData("Enabled", "false")]
    [InlineData("Enabled", "invalid")]
    [InlineData("StartupForm", "invalid")]
    [InlineData("Username", " ")]
    [InlineData("AuthenticationMode", "invalid")]
    [InlineData("CredentialKey", "unrelated")]
    [InlineData("platform", "Production")]
    [InlineData("host", "Production")]
    [InlineData("sql", "Server=remote;Database=Clovent_BusinessOperatingSystem")]
    [InlineData("sql", "Server=.;Database=other")]
    [InlineData("database", "unverified")]
    [InlineData("license", "denied")]
    [InlineData("missing", "")]
    public async Task Qa_Guards_PrecedeCredentialRead(string key, string value)
    {
        var config = key == "missing" ? new ConfigurationBuilder().Build() : Settings();
        if (key != "missing") config[key == "platform" ? "Platform:EnvironmentName" : "QaAutoLogin:" + key] = value;
        var read = false;
        var qa = Startup(config, () => { read = true; return null; }, key == "host" ? value : "Development",
            key == "sql" ? value : LocalSql, key != "license", key != "database");
        var f = BuildFixture();
        var result = await Attempt(qa, f);
        Assert.False(read);
        Assert.Null(result.Module);
        Assert.Equal(key == "missing" || value == "false", result.Error == null);
        var password = Password();
        CreateActiveUserWithPassword(f, password);
        Assert.True((await f.LoginService.LoginAsync(new LoginRequest("alice", password, null, false))).Succeeded);
    }

    [Fact]
    public void Qa_RequestFormatting_RedactsBothSecrets()
    {
        var password = Password();
        var pin = NewPin();
        var text = new LoginRequest("alice", password, pin, false).ToString();
        Assert.False(text.Contains(password) || text.Contains(pin));
    }
#else
    [Fact]
    public void Release_HasNoQaAutoLoginOrCredentialReader()
    {
        var assembly = typeof(LoginService).Assembly;
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        Assert.Null(typeof(Clovent.Desktop.Restaurant.Orders.RestaurantPosForm).GetMethod("EnableQaDrafts", flags));
        Assert.Null(typeof(Clovent.Desktop.Navigation.ApplicationModeNavigator).GetMethod("OpenQaDraftsAsync", flags));
        foreach (var name in new[] { "QaAutoLogin", "QaWindowsCredential", "QaLoginOptions" })
            Assert.Null(assembly.GetType("Clovent.Desktop.Login." + name));
    }
#endif
}
