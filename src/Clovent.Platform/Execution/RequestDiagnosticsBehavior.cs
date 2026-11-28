using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Clovent.Platform.Execution;

/// <summary>
/// MediatR pipeline behavior that records structured diagnostics for slow or failed
/// requests without logging request payloads (which may contain credentials or PII).
/// </summary>
public sealed class RequestDiagnosticsBehavior<TRequest, TResponse>(
    ILogger<RequestDiagnosticsBehavior<TRequest, TResponse>>? logger = null)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const long SlowRequestThresholdMs = 2000;

    /// <inheritdoc/>
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var startedAt = Stopwatch.GetTimestamp();

        try
        {
            var response = await next().ConfigureAwait(false);
            var elapsedMs = (long)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            if (elapsedMs >= SlowRequestThresholdMs)
            {
                logger?.LogWarning(
                    "Slow request {RequestName} completed in {ElapsedMs}ms.",
                    requestName,
                    elapsedMs);
            }

            return response;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            var elapsedMs = (long)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            logger?.LogDebug(
                "Request {RequestName} canceled after {ElapsedMs}ms.",
                requestName,
                elapsedMs);
            throw;
        }
        catch (Exception ex) when (IsBusinessRejection(ex))
        {
            var elapsedMs = (long)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            logger?.LogWarning(
                "Request {RequestName} rejected ({ExceptionType}) after {ElapsedMs}ms: {Message}",
                requestName,
                ex.GetType().Name,
                elapsedMs,
                ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            var elapsedMs = (long)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            logger?.LogError(
                ex,
                "Request {RequestName} failed after {ElapsedMs}ms.",
                requestName,
                elapsedMs);
            throw;
        }
    }

    private static bool IsBusinessRejection(Exception ex)
    {
        for (var type = ex.GetType(); type is not null; type = type.BaseType)
        {
            if (type.Name is "DomainException" or "NotFoundException")
            {
                return true;
            }
        }

        return false;
    }
}
