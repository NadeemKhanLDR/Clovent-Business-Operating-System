using Clovent.Platform.Execution;
using MediatR;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Clovent.Platform.Tests.Execution;

public sealed class RequestDiagnosticsBehaviorTests
{
    private sealed record SampleCommand(string SecretPayload) : IRequest<string>;

    private class DomainException(string message) : Exception(message);
    private sealed class TestDomainException(string message) : DomainException(message);

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception), exception));
        }
    }

    [Fact]
    public async Task Handle_UnexpectedException_LogsErrorWithoutRequestPayload()
    {
        var logger = new CapturingLogger<RequestDiagnosticsBehavior<SampleCommand, string>>();
        var behavior = new RequestDiagnosticsBehavior<SampleCommand, string>(logger);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            behavior.Handle(
                new SampleCommand("TopSecretPassword123"),
                () => throw new InvalidOperationException("Database timeout"),
                CancellationToken.None));

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains("SampleCommand", entry.Message);
        Assert.DoesNotContain("TopSecretPassword123", entry.Message);
    }

    [Fact]
    public async Task Handle_DomainException_LogsWarning()
    {
        var logger = new CapturingLogger<RequestDiagnosticsBehavior<SampleCommand, string>>();
        var behavior = new RequestDiagnosticsBehavior<SampleCommand, string>(logger);

        await Assert.ThrowsAsync<TestDomainException>(() =>
            behavior.Handle(
                new SampleCommand("x"),
                () => throw new TestDomainException("Order is already closed."),
                CancellationToken.None));

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("TestDomainException", entry.Message);
    }
}
