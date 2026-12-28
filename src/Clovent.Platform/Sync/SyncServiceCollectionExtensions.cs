using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Clovent.Platform.Sync;

/// <summary>Dependency injection extensions for CBOS Platform replication and delta-sync services.</summary>
public static class SyncServiceCollectionExtensions
{
    /// <summary>
    /// Registers production platform synchronization with authenticated HTTP transport,
    /// deployment-mode options validation, scope verification, network probing, and circuit breakers.
    /// In-memory transport and stores are never silently resolved in production.
    /// </summary>
    public static IServiceCollection AddPlatformSync(this IServiceCollection services, IConfiguration? configuration = null)
    {
        services.AddSingleton<INetworkConnectivityProbe, NetworkConnectivityProbe>();
        services.AddSingleton<SyncScopeContext>();

        services.AddOptions<SyncTransportOptions>();
        if (configuration != null)
        {
            services.Configure<SyncTransportOptions>(configuration.GetSection("Replication:Transport"));
        }

        services.AddSingleton<IValidateOptions<SyncTransportOptions>, SyncTransportOptionsValidator>();
        services.AddSingleton<HttpDeltaSyncSender>();
        services.AddSingleton<IDeltaSyncTransport>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<SyncTransportOptions>>().Value;
            if (options.DeploymentMode == SyncDeploymentMode.Standalone || !options.Enabled)
            {
                var logger = sp.GetRequiredService<ILogger<StandaloneDeltaSyncTransport>>();
                return new StandaloneDeltaSyncTransport(options.DeploymentMode, options.Enabled, logger);
            }

            return sp.GetRequiredService<HttpDeltaSyncSender>();
        });
        services.AddSingleton<ISyncPacketDispatcher, DeltaSyncDispatcher>();
        services.AddScoped<ISyncIngestionEngine, SyncIngestionEngine>();

        return services;
    }

    /// <summary>Registers test-only in-memory loopback transport and staging stores for unit and offline simulation testing.</summary>
    public static IServiceCollection AddTestPlatformSync(this IServiceCollection services)
    {
        services.AddSingleton<INetworkConnectivityProbe, NetworkConnectivityProbe>();
        services.AddSingleton<SyncScopeContext>();
        services.AddSingleton<IDeltaSyncTransport, InMemoryDeltaSyncTransport>();
        services.AddSingleton<ISyncPacketDispatcher, DeltaSyncDispatcher>();
        services.AddSingleton<ISyncIdempotencyStore, InMemorySyncIdempotencyStore>();
        services.AddSingleton<ISyncConflictStagingStore, InMemorySyncConflictStagingStore>();
        services.AddScoped<ISyncIngestionEngine, SyncIngestionEngine>();

        return services;
    }

    private sealed class SyncTransportOptionsValidator : IValidateOptions<SyncTransportOptions>
    {
        public ValidateOptionsResult Validate(string? name, SyncTransportOptions options)
        {
            return options.Validate(out var errors)
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(errors);
        }
    }

    private sealed class StandaloneDeltaSyncTransport(
        SyncDeploymentMode deploymentMode,
        bool enabled,
        ILogger<StandaloneDeltaSyncTransport> logger) : IDeltaSyncTransport
    {
        private readonly string _skipReason = deploymentMode == SyncDeploymentMode.Standalone
            ? "StandaloneMode"
            : "ReplicationDisabled";

        public Task<SyncTransportResult> SendPacketAsync(SyncPacket packet, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(packet);
            logger.LogDebug(
                "Remote delta-sync skipped for packet {PacketId}: Reason={SkipReason}, DeploymentMode={DeploymentMode}, Enabled={Enabled}.",
                packet.PacketId,
                _skipReason,
                deploymentMode,
                enabled);
            return Task.FromResult(SyncTransportResult.SkippedStandalone(_skipReason));
        }

        public Task<SyncTransportResult> SendBatchAsync(IReadOnlyList<SyncPacket> packets, CancellationToken cancellationToken = default)
        {
            var count = packets?.Count ?? 0;
            logger.LogDebug(
                "Remote delta-sync skipped for batch of {PacketCount} packet(s): Reason={SkipReason}, DeploymentMode={DeploymentMode}, Enabled={Enabled}.",
                count,
                _skipReason,
                deploymentMode,
                enabled);
            return Task.FromResult(SyncTransportResult.SkippedStandalone(_skipReason));
        }
    }
}
