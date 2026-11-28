using Clovent.Platform.Logging;
using Xunit;

namespace Clovent.Platform.Tests.Logging;

public sealed class SensitiveDataRedactorTests
{
    [Fact]
    public void Redact_MasksInlinePasswordsTokensAndBearerCredentials()
    {
        var raw = "Server=localhost;User Id=sa;Password=MySecret#123;ApiKey=key-999;Authorization: Bearer eyJhbGciOiJIUzI1NiJ9.payload.sig";
        var redacted = SensitiveDataRedactor.Redact(raw);

        Assert.DoesNotContain("MySecret#123", redacted);
        Assert.DoesNotContain("key-999", redacted);
        Assert.DoesNotContain("eyJhbGciOiJIUzI1NiJ9", redacted);
        Assert.Contains("Password=******", redacted);
        Assert.Contains("ApiKey=******", redacted);
        Assert.Contains("Bearer ******", redacted);
    }

    [Fact]
    public void Redact_ShortUserIdInConnectionString_DoesNotCorruptProse()
    {
        var connStr = "Server=.;Database=CBOS;User ID=sa;Password=SecretPass99!;TrustServerCertificate=True;";
        var message = "Transaction failed with message: Password=SecretPass99! is invalid for sa.";

        var redacted = SensitiveDataRedactor.Redact(message, connStr);

        Assert.Contains("Transaction failed with message:", redacted);
        Assert.DoesNotContain("SecretPass99!", redacted);
        Assert.Contains("Password=******", redacted);
    }

    [Fact]
    public void Redact_MasksQuotedSecretsUrlCredentialsPaymentKeysAndMultilineEntries()
    {
        var raw = """
            Line 1: Connecting to https://svc_user:UrlSecretPass99@pay.gateway.example/charge?gateway_key=gw_live_123
            Line 2: Server=.;Password="Quoted Pass;123";ClientSecret='cs_secret_456';
            Line 3: Normal operational context OrderNumber=ORD-1001 Total=42.50
            """;

        var redacted = SensitiveDataRedactor.Redact(raw);

        Assert.DoesNotContain("UrlSecretPass99", redacted);
        Assert.DoesNotContain("gw_live_123", redacted);
        Assert.DoesNotContain("Quoted Pass;123", redacted);
        Assert.DoesNotContain("cs_secret_456", redacted);
        Assert.Contains("https://svc_user:******@pay.gateway.example/charge", redacted);
        Assert.Contains("gateway_key=******", redacted);
        Assert.Contains("Password=******", redacted);
        Assert.Contains("ClientSecret=******", redacted);
        Assert.Contains("Normal operational context OrderNumber=ORD-1001 Total=42.50", redacted);
    }
}
