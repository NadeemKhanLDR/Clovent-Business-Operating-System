using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Desktop.DependencyInjection;
using Clovent.Desktop.Forms.Shell;
using Clovent.Desktop.Navigation;
using Clovent.Desktop.Operations;
using Clovent.Desktop.Sessions;
using Clovent.Desktop.Sync;
using Clovent.Identity.Application.Authorization;
using Clovent.Platform.CircuitBreakers;
using Clovent.Platform.Sync;
using Clovent.Restaurant.Outbox;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Clovent.Desktop.Tests.Sync;

public sealed class SyncAdministrationServiceTests
{
    private static readonly Guid OperatorId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void BackgroundJobs_HostedTabHandlesCompactAndExpandedLayouts()
    {
        using var host = new TabControl { Size = new Size(1200, 800) };
        var page = new TabPage("Background Jobs");
        host.TabPages.Add(page);
        host.CreateControl();
        using var view = new BackgroundJobsView { Dock = DockStyle.Fill };
        page.Controls.Add(view);
        var split = Assert.IsType<SplitContainer>(view.JobsGrid.Parent!.Parent);
        foreach (var height in new[] { 800, 370, 200, 800 })
        {
            host.Height = height;
            host.PerformLayout();
            if (height == 800)
            {
                Assert.True(split.Panel1.Height > split.Panel2.Height);
                Assert.True(split.Panel2.Height > 0);
            }
            else
            {
                Assert.True(split.Panel1.Height >= 100 && split.Panel2.Height >= 50,
                    $"Compact tab clipped the grid or details to {split.Panel1.Height}px and {split.Panel2.Height}px.");
                Assert.InRange(split.SplitterDistance, split.Panel1MinSize,
                    split.Height - split.SplitterWidth - split.Panel2MinSize);
            }
        }
    }

    [Fact]
    public async Task BackgroundJobs_RealNavigationAuthorizesThenScopesRepositoriesPerRefresh()
    {
        var workspace = new JobsWorkspace();
        var session = new CurrentSession();
        var repositories = new List<FakeOutboxRepository>();
        var job = CreateDeadLetter("Synthetic delivery failure");
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IWorkspaceHost>(workspace);
        services.AddSingleton<ICurrentSession>(session);
        services.AddScoped<IMenuAuthorizationPolicy>(_ => new JobsMenuPolicy());
        services.AddScoped<IFeatureAuthorizationPolicy>(_ => new FakeFeaturePolicy(allowAll: true));
        services.AddSingleton<ISyncAdminAuditStore>(new InMemoryAuditStore());
        services.AddScoped<IOutboxRepository>(_ =>
        {
            var repository = new FakeOutboxRepository();
            repository.Seed(job);
            repositories.Add(repository);
            return repository;
        });
        services.AddDesktopHost(new ConfigurationBuilder().Build());
        using var root = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        var navigation = root.GetRequiredService<INavigationService>();
        NavigationRegistry.RegisterAllViews(navigation, root);

        session.SignIn(Guid.NewGuid(), Guid.NewGuid(), "Restricted");
        Assert.Throws<UnauthorizedAccessException>(() => navigation.NavigateTo("backgroundjobs"));
        Assert.Null(workspace.View);
        session.SignIn(OperatorId, Guid.NewGuid(), "Operator");
        navigation.NavigateTo("backgroundjobs");
        using var view = Assert.IsType<BackgroundJobsView>(workspace.View);
        Assert.Empty(repositories);
        for (var i = 0; i < 2; i++)
        {
            var previousCount = repositories.Count;
            await view.RefreshAsync();
            var rows = Assert.IsAssignableFrom<IEnumerable<BackgroundJobRow>>(view.JobsGrid.DataSource);
            Assert.Equal(job.Id.Value, Assert.Single(rows).JobId);
            Assert.True(repositories.Count > previousCount);
            Assert.All(repositories, repository => Assert.True(repository.Disposed));
        }
    }

    private sealed class JobsMenuPolicy : IMenuAuthorizationPolicy
    {
        public Task<bool> CanViewMenuItemAsync(Guid userId, string menuItemCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(userId == OperatorId && menuItemCode == "backgroundjobs");
    }

    private sealed class JobsWorkspace : IWorkspaceHost
    {
        public Control? View { get; private set; }
        public void ShowDocument(string key, string caption, Func<Control> contentFactory, bool allowMultipleInstances = false) =>
            View = contentFactory();
        public void SetStatus(string text) { }
    }

    [Fact]
    public async Task GetSnapshot_StandaloneMode_DisplaysStandaloneLocalOnlyAndHonestCounts()
    {
        var repo = new FakeOutboxRepository();
        var deadLetter = CreateDeadLetter("localhost:14443 connection refused");
        repo.Seed(deadLetter);
        var pending = OutboxMessage.Create(
            OutboxMessageType.ReceiptPrint,
            "Receipt",
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            "{}",
            idempotencyKey: Guid.NewGuid().ToString());
        repo.Seed(pending);

        var service = CreateService(
            repo,
            new FakeFeaturePolicy(allowAll: true),
            new FakeSession(OperatorId, "Acceptance Admin"),
            new InMemoryAuditStore(),
            StandaloneOptions());

        var snapshot = await service.GetSnapshotAsync();

        Assert.False(snapshot.AccessDenied);
        Assert.True(snapshot.IsStandalone);
        Assert.Equal("Standalone", snapshot.DeploymentMode);
        Assert.Equal("Standalone (Local Only)", snapshot.EffectiveMode);
        Assert.Contains("Local Only", snapshot.ConnectionStatus, StringComparison.Ordinal);
        Assert.Contains("Not applicable", snapshot.LastSuccessfulSync, StringComparison.Ordinal);
        Assert.Equal(1, snapshot.PendingJobCount);
        Assert.Equal(1, snapshot.FailedJobCount);
        Assert.Contains("localhost:14443", snapshot.FailureReason, StringComparison.Ordinal);
        Assert.Contains("Standalone", snapshot.ConfigurationNotice, StringComparison.Ordinal);

        var job = Assert.Single(snapshot.Jobs);
        Assert.Equal(deadLetter.Id.Value, job.JobId);
        Assert.Equal("DeadLetter", job.RawStatus);
        Assert.Equal("Dead Letter - not delivered", job.DeliveryStatus);
        Assert.DoesNotContain("Sent", job.DeliveryStatus, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Completed", job.DeliveryStatus, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(5, job.AttemptCount);
        Assert.Contains("localhost:14443", job.FailureReason, StringComparison.Ordinal);
        Assert.False(job.IsArchived);
    }

    [Fact]
    public async Task GetSnapshot_ConnectedMode_WithHandshake_DisplaysOnlineAndLastSync()
    {
        var handshakeTime = new DateTimeOffset(2026, 12, 27, 9, 30, 0, TimeSpan.Zero);
        var dispatcher = new DeltaSyncDispatcher(
            new InMemoryDeltaSyncTransport(),
            new NetworkConnectivityProbe(initialConnected: true),
            new CircuitBreakerRegistry(),
            NullLogger<DeltaSyncDispatcher>.Instance);
        dispatcher.RecordHandshake(handshakeTime);

        var service = CreateService(
            new FakeOutboxRepository(),
            new FakeFeaturePolicy(allowAll: true),
            new FakeSession(OperatorId, "Acceptance Admin"),
            new InMemoryAuditStore(),
            ConnectedOptions(),
            dispatcher,
            new NetworkConnectivityProbe(initialConnected: true));

        var snapshot = await service.GetSnapshotAsync();

        Assert.False(snapshot.AccessDenied);
        Assert.False(snapshot.IsStandalone);
        Assert.Equal("Connected", snapshot.DeploymentMode);
        Assert.Equal("Connected", snapshot.EffectiveMode);
        Assert.Equal("Online (circuit Closed)", snapshot.ConnectionStatus);
        Assert.Equal(handshakeTime, snapshot.LastSuccessfulSyncUtc);
        Assert.Contains("2026-12-27 09:30:00 UTC", snapshot.LastSuccessfulSync, StringComparison.Ordinal);
        Assert.DoesNotContain("Local Only", snapshot.EffectiveMode, StringComparison.Ordinal);
        Assert.Equal(0, snapshot.PendingJobCount);
        Assert.Equal(0, snapshot.FailedJobCount);
        Assert.Equal("None", snapshot.FailureReason);
        Assert.Equal("Connected mode: replication endpoint is configured.", snapshot.ConfigurationNotice);
    }

    [Fact]
    public async Task GetSnapshot_WithoutViewPermission_FailsClosedAndReturnsNoJobData()
    {
        var repo = new FakeOutboxRepository();
        repo.Seed(CreateDeadLetter("secret failure detail"));
        var policy = new FakeFeaturePolicy(allowAll: false);

        var service = CreateService(
            repo,
            policy,
            new FakeSession(OperatorId, "Cashier"),
            new InMemoryAuditStore(),
            ConnectedOptions());

        var snapshot = await service.GetSnapshotAsync();

        Assert.True(snapshot.AccessDenied);
        Assert.Contains("feature.branchsync.view", snapshot.AccessMessage, StringComparison.Ordinal);
        Assert.False(snapshot.CanRetry);
        Assert.False(snapshot.CanArchive);
        Assert.Empty(snapshot.Jobs);
        Assert.Empty(snapshot.History);
        Assert.DoesNotContain("secret failure detail", snapshot.FailureReason, StringComparison.Ordinal);
        Assert.Contains(policy.Calls, call => call.FeatureCode == "branchsync.view");
    }

    [Fact]
    public async Task GetSnapshot_WhenPolicyThrows_FailsClosed()
    {
        var service = CreateService(
            new FakeOutboxRepository(),
            new FakeFeaturePolicy(throwOnCall: true),
            new FakeSession(OperatorId, "Acceptance Admin"),
            new InMemoryAuditStore(),
            ConnectedOptions());

        var snapshot = await service.GetSnapshotAsync();

        Assert.True(snapshot.AccessDenied);
        Assert.Empty(snapshot.Jobs);
    }

    [Fact]
    public async Task RetryJob_WhenSyncPermissionDenied_ReturnsAccessDeniedAndLeavesRowUnchanged()
    {
        var repo = new FakeOutboxRepository();
        var message = CreateDeadLetter("Refused");
        repo.Seed(message);
        var audit = new InMemoryAuditStore();
        var policy = new FakeFeaturePolicy((_, code) => code == SyncAdminFeatureCodes.View);

        var service = CreateService(
            repo,
            policy,
            new FakeSession(OperatorId, "Back Office"),
            audit,
            ConnectedOptions());

        var result = await service.RetryJobAsync(message.Id.Value);

        Assert.False(result.Succeeded);
        Assert.True(result.AccessDenied);
        Assert.Contains("feature.branchsync.sync", result.Message, StringComparison.Ordinal);
        Assert.Equal(OutboxMessageStatus.DeadLetter, repo.GetStored(message.Id.Value)!.Status);
        Assert.Equal(5, repo.GetStored(message.Id.Value)!.AttemptCount);
        Assert.Empty(audit.Entries);
    }

    [Fact]
    public async Task RetryJob_WithoutAuthenticatedUser_FailsClosed()
    {
        var repo = new FakeOutboxRepository();
        var message = CreateDeadLetter("Refused");
        repo.Seed(message);
        var session = new FakeSession(null, null);

        var service = CreateService(
            repo,
            new FakeFeaturePolicy(allowAll: true),
            session,
            new InMemoryAuditStore(),
            ConnectedOptions());

        var result = await service.RetryJobAsync(message.Id.Value);

        Assert.False(result.Succeeded);
        Assert.True(result.AccessDenied);
        Assert.Equal(OutboxMessageStatus.DeadLetter, repo.GetStored(message.Id.Value)!.Status);
    }

    [Fact]
    public async Task RetryJob_InStandaloneMode_DeniedAndRowPreservedAsDeadLetter()
    {
        var repo = new FakeOutboxRepository();
        var message = CreateDeadLetter("localhost:14443 connection refused");
        repo.Seed(message);
        var audit = new InMemoryAuditStore();

        var service = CreateService(
            repo,
            new FakeFeaturePolicy(allowAll: true),
            new FakeSession(OperatorId, "Acceptance Admin"),
            audit,
            StandaloneOptions());

        var result = await service.RetryJobAsync(message.Id.Value);

        Assert.False(result.Succeeded);
        Assert.Contains("Standalone", result.Message, StringComparison.Ordinal);
        var stored = repo.GetStored(message.Id.Value)!;
        Assert.Equal(OutboxMessageStatus.DeadLetter, stored.Status);
        Assert.Null(stored.CompletedAtUtc);
        Assert.Empty(audit.Entries);
    }

    [Fact]
    public async Task RetryJob_InConnectedMode_MovesDeadLetterToPendingWithoutMarkingDelivered()
    {
        var repo = new FakeOutboxRepository();
        var message = CreateDeadLetter("localhost:14443 connection refused");
        repo.Seed(message);
        var audit = new InMemoryAuditStore();

        var service = CreateService(
            repo,
            new FakeFeaturePolicy(allowAll: true),
            new FakeSession(OperatorId, "Acceptance Admin"),
            audit,
            ConnectedOptions());

        var result = await service.RetryJobAsync(message.Id.Value);

        Assert.True(result.Succeeded);
        Assert.Contains("not yet delivered", result.Message, StringComparison.OrdinalIgnoreCase);
        var stored = repo.GetStored(message.Id.Value)!;
        Assert.Equal(OutboxMessageStatus.Pending, stored.Status);
        Assert.Null(stored.CompletedAtUtc);
        Assert.Equal(5, stored.AttemptCount);

        var entry = Assert.Single(audit.Entries);
        Assert.Equal("RetryRequested", entry.Action);
        Assert.Equal("DeadLetter", entry.PreviousStatus);
        Assert.Equal("Pending", entry.ResultingStatus);
        Assert.Equal(OperatorId, entry.ActorUserId);
        Assert.Equal("Acceptance Admin", entry.ActorDisplayName);

        var snapshot = await service.GetSnapshotAsync();
        var history = Assert.Single(snapshot.History);
        Assert.Equal("RetryRequested", history.Action);
        Assert.Contains("Acceptance Admin", history.Actor, StringComparison.Ordinal);
        Assert.Equal("None", history.Reason);
        Assert.Contains("Pending (awaiting delivery)", history.Outcome, StringComparison.Ordinal);
        Assert.DoesNotContain("Sent", history.Outcome, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Completed", history.Outcome, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RetryJob_OnCompletedJob_IsRejected()
    {
        var repo = new FakeOutboxRepository();
        var completed = OutboxMessage.Create(
            OutboxMessageType.ShiftSummaryDeltaSync,
            "Shift",
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            "{}",
            idempotencyKey: Guid.NewGuid().ToString());
        completed.MarkCompleted();
        repo.Seed(completed);
        var audit = new InMemoryAuditStore();

        var service = CreateService(
            repo,
            new FakeFeaturePolicy(allowAll: true),
            new FakeSession(OperatorId, "Acceptance Admin"),
            audit,
            ConnectedOptions());

        var result = await service.RetryJobAsync(completed.Id.Value);

        Assert.False(result.Succeeded);
        Assert.Contains("Completed", result.Message, StringComparison.Ordinal);
        Assert.Equal(OutboxMessageStatus.Completed, repo.GetStored(completed.Id.Value)!.Status);
        Assert.Empty(audit.Entries);
    }

    [Fact]
    public async Task RetryJob_OnPendingJob_IsRejected()
    {
        var repo = new FakeOutboxRepository();
        var pending = OutboxMessage.Create(
            OutboxMessageType.ShiftSummaryDeltaSync,
            "Shift",
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            "{}",
            idempotencyKey: Guid.NewGuid().ToString());
        repo.Seed(pending);

        var service = CreateService(
            repo,
            new FakeFeaturePolicy(allowAll: true),
            new FakeSession(OperatorId, "Acceptance Admin"),
            new InMemoryAuditStore(),
            ConnectedOptions());

        var result = await service.RetryJobAsync(pending.Id.Value);

        Assert.False(result.Succeeded);
        Assert.Contains("Only Failed or DeadLetter", result.Message, StringComparison.Ordinal);
        Assert.Equal(OutboxMessageStatus.Pending, repo.GetStored(pending.Id.Value)!.Status);
    }

    [Fact]
    public async Task ArchiveJob_WhenArchivePermissionDenied_ReturnsAccessDeniedAndNoAudit()
    {
        var repo = new FakeOutboxRepository();
        var message = CreateDeadLetter("Refused");
        repo.Seed(message);
        var audit = new InMemoryAuditStore();
        var policy = new FakeFeaturePolicy((_, code) =>
            code is SyncAdminFeatureCodes.View or SyncAdminFeatureCodes.Sync);

        var service = CreateService(
            repo,
            policy,
            new FakeSession(OperatorId, "Back Office"),
            audit,
            ConnectedOptions());

        var result = await service.ArchiveJobAsync(message.Id.Value, "Owner approved waiver");

        Assert.False(result.Succeeded);
        Assert.True(result.AccessDenied);
        Assert.Contains("feature.branchsync.archive", result.Message, StringComparison.Ordinal);
        Assert.Equal(OutboxMessageStatus.DeadLetter, repo.GetStored(message.Id.Value)!.Status);
        Assert.Empty(audit.Entries);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ArchiveJob_WithoutReason_IsRejected(string? reason)
    {
        var repo = new FakeOutboxRepository();
        var message = CreateDeadLetter("Refused");
        repo.Seed(message);
        var audit = new InMemoryAuditStore();

        var service = CreateService(
            repo,
            new FakeFeaturePolicy(allowAll: true),
            new FakeSession(OperatorId, "Acceptance Admin"),
            audit,
            ConnectedOptions());

        var result = await service.ArchiveJobAsync(message.Id.Value, reason);

        Assert.False(result.Succeeded);
        Assert.Contains("reason is required", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(OutboxMessageStatus.DeadLetter, repo.GetStored(message.Id.Value)!.Status);
        Assert.Empty(audit.Entries);
    }

    [Fact]
    public async Task ArchiveJob_WithReason_RecordsDecisionAndPreservesRowAsNotCompleted()
    {
        var repo = new FakeOutboxRepository();
        var message = CreateDeadLetter("localhost:14443 connection refused");
        repo.Seed(message);
        var audit = new InMemoryAuditStore();

        var service = CreateService(
            repo,
            new FakeFeaturePolicy(allowAll: true),
            new FakeSession(OperatorId, "Acceptance Admin"),
            audit,
            StandaloneOptions());

        var result = await service.ArchiveJobAsync(
            message.Id.Value,
            "  Standalone owner waiver signed 2026-12-28  ");

        Assert.True(result.Succeeded);
        var stored = repo.GetStored(message.Id.Value)!;
        Assert.Equal(OutboxMessageStatus.DeadLetter, stored.Status);
        Assert.Null(stored.CompletedAtUtc);
        Assert.Equal(5, stored.AttemptCount);
        Assert.Contains("localhost:14443", stored.LastError!, StringComparison.Ordinal);
        Assert.Contains("not marked Completed", result.Message, StringComparison.OrdinalIgnoreCase);

        var entry = Assert.Single(audit.Entries);
        Assert.Equal("Archived", entry.Action);
        Assert.Equal("DeadLetter", entry.PreviousStatus);
        Assert.Equal("DeadLetter", entry.ResultingStatus);
        Assert.Equal("Standalone owner waiver signed 2026-12-28", entry.Reason);
        Assert.Contains("preserved in DeadLetter", entry.Outcome, StringComparison.Ordinal);
        Assert.Contains("not marked Completed", entry.Outcome, StringComparison.Ordinal);

        var snapshot = await service.GetSnapshotAsync();
        Assert.Equal(1, snapshot.FailedJobCount);
        Assert.Equal(1, snapshot.ArchivedFailedJobCount);
        var job = Assert.Single(snapshot.Jobs);
        Assert.True(job.IsArchived);
        Assert.Equal("Standalone owner waiver signed 2026-12-28", job.ArchivedReason);
        Assert.Equal("Acceptance Admin", job.ArchivedBy);
        Assert.Equal("DeadLetter", job.RawStatus);

        var history = Assert.Single(snapshot.History);
        Assert.Equal("Archived", history.Action);
        Assert.Equal("Standalone owner waiver signed 2026-12-28", history.Reason);
        Assert.Contains("preserved in DeadLetter", history.Outcome, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ArchiveJob_WhenAlreadyArchived_RejectsDuplicateDecision()
    {
        var repo = new FakeOutboxRepository();
        var message = CreateDeadLetter("Refused");
        repo.Seed(message);
        var audit = new InMemoryAuditStore();

        var service = CreateService(
            repo,
            new FakeFeaturePolicy(allowAll: true),
            new FakeSession(OperatorId, "Acceptance Admin"),
            audit,
            StandaloneOptions());

        var first = await service.ArchiveJobAsync(message.Id.Value, "First reason");
        var second = await service.ArchiveJobAsync(message.Id.Value, "Second reason");

        Assert.True(first.Succeeded);
        Assert.False(second.Succeeded);
        Assert.Contains("already archived", second.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Single(audit.Entries);
    }

    [Theory]
    [InlineData(OutboxMessageStatus.Pending)]
    [InlineData(OutboxMessageStatus.Processing)]
    [InlineData(OutboxMessageStatus.RetryScheduled)]
    [InlineData(OutboxMessageStatus.Failed)]
    [InlineData(OutboxMessageStatus.DeadLetter)]
    public void DeliveryStatusFormatter_NeverClassifiesUndeliveredJobsAsSentOrCompleted(OutboxMessageStatus status)
    {
        var label = SyncDeliveryStatusFormatter.Describe(status);

        Assert.DoesNotContain("Sent", label, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Completed", label, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DeliveryStatusFormatter_CompletedLabel_IsExplicitlyAcknowledged()
    {
        var label = SyncDeliveryStatusFormatter.Describe(OutboxMessageStatus.Completed);

        Assert.Contains("Completed", label, StringComparison.Ordinal);
        Assert.Contains("acknowledged", label, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetSnapshot_MapsRetryHistoryNewestFirst()
    {
        var audit = new InMemoryAuditStore();
        var jobId = Guid.NewGuid();
        var older = new SyncAdminAuditEntry(
            Guid.NewGuid(),
            new DateTimeOffset(2026, 12, 27, 8, 0, 0, TimeSpan.Zero),
            "RetryRequested",
            jobId,
            OutboxMessageType.ShiftSummaryDeltaSync,
            "DeadLetter",
            "Pending",
            OperatorId,
            "Acceptance Admin",
            null,
            "Pending (awaiting delivery)");
        var newer = new SyncAdminAuditEntry(
            Guid.NewGuid(),
            new DateTimeOffset(2026, 12, 27, 9, 0, 0, TimeSpan.Zero),
            "Archived",
            jobId,
            OutboxMessageType.ShiftSummaryDeltaSync,
            "DeadLetter",
            "DeadLetter",
            OperatorId,
            "Acceptance Admin",
            "Owner waiver",
            "Row preserved in DeadLetter (not delivered); administrative archive only - not marked Completed.");
        await audit.AppendAsync(newer);
        await audit.AppendAsync(older);

        var service = CreateService(
            new FakeOutboxRepository(),
            new FakeFeaturePolicy(allowAll: true),
            new FakeSession(OperatorId, "Acceptance Admin"),
            audit,
            StandaloneOptions());

        var snapshot = await service.GetSnapshotAsync();

        Assert.Equal(2, snapshot.History.Count);
        Assert.Equal("Archived", snapshot.History[0].Action);
        Assert.Equal("RetryRequested", snapshot.History[1].Action);
        Assert.Equal("Owner waiver", snapshot.History[0].Reason);
        Assert.Equal("None", snapshot.History[1].Reason);
    }

    private static SyncAdministrationService CreateService(
        FakeOutboxRepository repo,
        IFeatureAuthorizationPolicy policy,
        ICurrentSession session,
        ISyncAdminAuditStore audit,
        SyncTransportOptions options,
        ISyncPacketDispatcher? dispatcher = null,
        INetworkConnectivityProbe? probe = null) =>
        new(repo, policy, session, audit, options, dispatcher, probe);

    private static SyncTransportOptions StandaloneOptions() => new()
    {
        DeploymentMode = SyncDeploymentMode.Standalone,
        Enabled = false,
        EndpointUri = "",
        SharedReplicationSecret = ""
    };

    private static SyncTransportOptions ConnectedOptions() => new()
    {
        DeploymentMode = SyncDeploymentMode.Connected,
        Enabled = true,
        EndpointUri = "https://sync.branch.example/api/sync/deltas/",
        SharedReplicationSecret = "test-branch-secret"
    };

    private static OutboxMessage CreateDeadLetter(string error, int attempts = 5)
    {
        var message = OutboxMessage.Create(
            OutboxMessageType.ShiftSummaryDeltaSync,
            "Shift",
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            "{}",
            idempotencyKey: Guid.NewGuid().ToString());

        for (var i = 0; i < attempts; i++)
        {
            message.ClaimForProcessing(DateTimeOffset.UtcNow);
            if (i < attempts - 1)
            {
                message.ScheduleRetry(DateTimeOffset.UtcNow.AddSeconds(1), $"Attempt {i + 1} failed");
            }
        }

        message.MarkDeadLetter(error);
        return message;
    }

    private sealed class FakeFeaturePolicy : IFeatureAuthorizationPolicy
    {
        private readonly Func<Guid, string, bool>? _allow;
        private readonly bool _allowAll;
        private readonly bool _throwOnCall;

        public FakeFeaturePolicy(Func<Guid, string, bool>? allow = null, bool allowAll = false, bool throwOnCall = false)
        {
            _allow = allow;
            _allowAll = allowAll;
            _throwOnCall = throwOnCall;
        }

        public List<(Guid UserId, string FeatureCode)> Calls { get; } = new();

        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default)
        {
            Calls.Add((userId, featureCode));
            if (_throwOnCall)
            {
                throw new InvalidOperationException("Authorization backend unavailable.");
            }

            return Task.FromResult(_allowAll || (_allow?.Invoke(userId, featureCode) ?? false));
        }
    }

    private sealed class FakeSession(Guid? userId, string? displayName) : ICurrentSession
    {
        public bool IsAuthenticated => UserId.HasValue;
        public Guid? UserId { get; private set; } = userId;
        public Guid? SessionId => null;
        public string? DisplayName { get; private set; } = displayName;
        public string? UserName => null;
        public event EventHandler? Changed;

        public void SignIn(Guid userId, Guid sessionId, string displayName)
        {
            UserId = userId;
            DisplayName = displayName;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void SignOut()
        {
            UserId = null;
            DisplayName = null;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class InMemoryAuditStore : ISyncAdminAuditStore
    {
        public List<SyncAdminAuditEntry> Entries { get; } = new();

        public Task<IReadOnlyList<SyncAdminAuditEntry>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SyncAdminAuditEntry>>(Entries.ToList());

        public Task AppendAsync(SyncAdminAuditEntry entry, CancellationToken cancellationToken = default)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeOutboxRepository : IOutboxRepository, IDisposable
    {
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;

        private readonly Dictionary<Guid, OutboxMessage> _messages = new();

        public void Seed(OutboxMessage message) => _messages[message.Id.Value] = message;

        public OutboxMessage? GetStored(Guid id) => _messages.TryGetValue(id, out var message) ? message : null;

        public Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)
        {
            _messages[message.Id.Value] = message;
            return Task.CompletedTask;
        }

        public Task AddRangeAsync(IEnumerable<OutboxMessage> messages, CancellationToken cancellationToken = default)
        {
            foreach (var message in messages)
            {
                _messages[message.Id.Value] = message;
            }

            return Task.CompletedTask;
        }

        public Task<OutboxMessage?> GetByIdAsync(OutboxMessageId id, CancellationToken cancellationToken = default) =>
            Task.FromResult(GetStored(id.Value));

        public Task<OutboxMessage?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(_messages.Values.FirstOrDefault(m => m.IdempotencyKey == idempotencyKey));

        public Task<IReadOnlyList<OutboxMessage>> ClaimMessagesAsync(int batchSize, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OutboxMessage>>([]);

        public Task UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default)
        {
            _messages[message.Id.Value] = message;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<OutboxMessage>> GetStaleProcessingMessagesAsync(TimeSpan staleThreshold, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OutboxMessage>>([]);

        public Task<OutboxStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default)
        {
            var all = _messages.Values.ToList();
            var pendingByType = all
                .Where(m => m.Status is OutboxMessageStatus.Pending or OutboxMessageStatus.RetryScheduled)
                .GroupBy(m => m.MessageType)
                .ToDictionary(g => g.Key, g => g.Count());
            var oldestPending = all
                .Where(m => m.Status is OutboxMessageStatus.Pending or OutboxMessageStatus.RetryScheduled)
                .OrderBy(m => m.CreatedAtUtc)
                .Select(m => (DateTimeOffset?)m.CreatedAtUtc)
                .FirstOrDefault();

            return Task.FromResult(new OutboxStatistics(
                PendingCount: all.Count(m => m.Status == OutboxMessageStatus.Pending),
                ProcessingCount: all.Count(m => m.Status == OutboxMessageStatus.Processing),
                CompletedCount: all.Count(m => m.Status == OutboxMessageStatus.Completed),
                RetryScheduledCount: all.Count(m => m.Status == OutboxMessageStatus.RetryScheduled),
                FailedCount: all.Count(m => m.Status == OutboxMessageStatus.Failed),
                DeadLetterCount: all.Count(m => m.Status == OutboxMessageStatus.DeadLetter),
                OldestPendingAtUtc: oldestPending,
                PendingByType: pendingByType));
        }

        public Task<IReadOnlyList<OutboxMessage>> GetDeadLetterAndFailedMessagesAsync(int maxCount = 50, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<OutboxMessage> result = _messages.Values
                .Where(m => m.Status is OutboxMessageStatus.DeadLetter or OutboxMessageStatus.Failed)
                .OrderByDescending(m => m.LastAttemptAtUtc ?? m.CreatedAtUtc)
                .Take(maxCount)
                .ToList();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<OutboxMessage>> GetUncompletedMessagesByTypeAsync(string messageType, int maxCount = 100, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<OutboxMessage> result = _messages.Values
                .Where(m => m.MessageType == messageType && m.Status != OutboxMessageStatus.Completed)
                .Take(maxCount)
                .ToList();
            return Task.FromResult(result);
        }
    }
}
