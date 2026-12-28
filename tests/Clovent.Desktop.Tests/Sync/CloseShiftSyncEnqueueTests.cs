using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Identity.Branches;
using Clovent.Identity.Users;
using Clovent.MasterData.Terminals;
using Clovent.MasterData.Warehouses;
using Clovent.Platform.Sync;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.Shifts.Commands;
using Clovent.Restaurant.Outbox;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Shifts;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clovent.Desktop.Tests.Sync;

public sealed class CloseShiftSyncEnqueueTests
{
    [Theory]
    [InlineData(SyncDeploymentMode.Standalone, false)]
    [InlineData(SyncDeploymentMode.Standalone, true)]
    [InlineData(SyncDeploymentMode.Connected, false)]
    public async Task CloseShift_WhenReplicationNotConnectedAndEnabled_DoesNotEnqueueSyncJob(
        SyncDeploymentMode mode,
        bool enabled)
    {
        var harness = await CloseShiftHarness.OpenAsync(new SyncTransportOptions
        {
            DeploymentMode = mode,
            Enabled = enabled,
            EndpointUri = mode == SyncDeploymentMode.Standalone ? "" : "https://sync.branch.example/api/sync/deltas/",
            SharedReplicationSecret = mode == SyncDeploymentMode.Standalone ? "" : "test-branch-secret"
        });

        await harness.CloseAsync();

        Assert.Empty(harness.Outbox.Messages);
    }

    [Fact]
    public async Task CloseShift_WhenConnectedAndEnabled_EnqueuesSingleShiftSummarySyncJob()
    {
        var harness = await CloseShiftHarness.OpenAsync(new SyncTransportOptions
        {
            DeploymentMode = SyncDeploymentMode.Connected,
            Enabled = true,
            EndpointUri = "https://sync.branch.example/api/sync/deltas/",
            SharedReplicationSecret = "test-branch-secret"
        });

        await harness.CloseAsync();

        var message = Assert.Single(harness.Outbox.Messages);
        Assert.Equal(OutboxMessageType.ShiftSummaryDeltaSync, message.MessageType);
        Assert.Equal("Shift", message.AggregateType);
        Assert.Equal(OutboxMessageStatus.Pending, message.Status);
        Assert.Contains("shift-summary:", message.IdempotencyKey, StringComparison.Ordinal);
        Assert.Contains(":1028", message.IdempotencyKey, StringComparison.Ordinal);

        using var payload = JsonDocument.Parse(message.Payload);
        Assert.Equal(1028, payload.RootElement.GetProperty("ShiftNumber").GetInt32());
    }

    private sealed class CloseShiftHarness
    {
        private readonly FakeShiftRepository _shifts;
        private readonly FakePaymentRepository _payments;
        private readonly FakePaymentMethodRepository _paymentMethods;
        private readonly FakeActivityLogRepository _activityLogs;
        private readonly Shift _shift;

        private CloseShiftHarness(
            FakeShiftRepository shifts,
            FakePaymentRepository payments,
            FakePaymentMethodRepository paymentMethods,
            FakeActivityLogRepository activityLogs,
            FakeOutboxRepository outbox,
            Shift shift,
            SyncTransportOptions options)
        {
            _shifts = shifts;
            _payments = payments;
            _paymentMethods = paymentMethods;
            _activityLogs = activityLogs;
            Outbox = outbox;
            _shift = shift;
            Options = options;
        }

        public FakeOutboxRepository Outbox { get; }
        public SyncTransportOptions Options { get; }

        public static async Task<CloseShiftHarness> OpenAsync(SyncTransportOptions options)
        {
            var shifts = new FakeShiftRepository();
            var payments = new FakePaymentRepository();
            var paymentMethods = new FakePaymentMethodRepository();
            var activityLogs = new FakeActivityLogRepository();
            var outbox = new FakeOutboxRepository();

            var shift = Shift.Open(
                shiftNumber: 1028,
                branchId: new BranchId(Guid.NewGuid()),
                warehouseId: new WarehouseId(Guid.NewGuid()),
                terminalId: new TerminalId(Guid.NewGuid()),
                cashierId: new UserId(Guid.NewGuid()),
                cashierName: "Acceptance Admin",
                startingCash: 500m);
            await shifts.AddAsync(shift);

            return new CloseShiftHarness(shifts, payments, paymentMethods, activityLogs, outbox, shift, options);
        }

        public Task CloseAsync()
        {
            var handler = new CloseShiftCommandHandler(
                _shifts,
                _payments,
                _paymentMethods,
                _activityLogs,
                ledgerRepository: null,
                outboxRepository: Outbox,
                refundRepository: null,
                access: null,
                orders: null,
                syncOptions: Microsoft.Extensions.Options.Options.Create(Options));

            return handler.Handle(new CloseShiftCommand(_shift.Id.Value, 500m), CancellationToken.None);
        }
    }

    private sealed class FakeShiftRepository : IShiftRepository
    {
        private readonly Dictionary<ShiftId, Shift> _shifts = new();

        public Task<Shift?> GetByIdAsync(ShiftId id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_shifts.TryGetValue(id, out var shift) ? shift : null);

        public Task<Shift?> GetActiveShiftForTerminalAsync(TerminalId terminalId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Shift?>(null);

        public Task<Shift?> GetActiveShiftForCashierAsync(UserId cashierId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Shift?>(null);

        public Task<IReadOnlyList<Shift>> SearchShiftsAsync(
            TerminalId? terminalId = null,
            UserId? cashierId = null,
            ShiftStatus? status = null,
            DateTimeOffset? fromDateUtc = null,
            DateTimeOffset? toDateUtc = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Shift>>(_shifts.Values.ToList());

        public Task<int> GetNextShiftNumberAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(_shifts.Count + 1);

        public Task AddAsync(Shift shift, CancellationToken cancellationToken = default)
        {
            _shifts[shift.Id] = shift;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Shift shift, CancellationToken cancellationToken = default)
        {
            _shifts[shift.Id] = shift;
            return Task.CompletedTask;
        }
    }

    private sealed class FakePaymentRepository : IPaymentRepository
    {
        public Task<Payment?> GetByIdAsync(PaymentId id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Payment?>(null);

        public Task<IReadOnlyCollection<Payment>> GetByOrderIdAsync(OrderId orderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<Payment>>([]);

        public Task<IReadOnlyCollection<Payment>> GetByShiftIdAsync(ShiftId shiftId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<Payment>>([]);

        public Task<IReadOnlyCollection<Payment>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<Payment>>([]);

        public Task<Payment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult<Payment?>(null);

        public Task AddAsync(Payment payment, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakePaymentMethodRepository : IPaymentMethodRepository
    {
        public Task<PaymentMethod?> GetByIdAsync(PaymentMethodId id, CancellationToken cancellationToken = default) =>
            Task.FromResult<PaymentMethod?>(null);

        public Task<IReadOnlyCollection<PaymentMethod>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<PaymentMethod>>([]);

        public Task AddAsync(PaymentMethod paymentMethod, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeActivityLogRepository : IActivityLogEntryRepository
    {
        private readonly List<ActivityLogEntry> _entries = new();

        public Task AddAsync(ActivityLogEntry entry, CancellationToken cancellationToken = default)
        {
            _entries.Add(entry);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyCollection<ActivityLogEntry>> ListRecentAsync(int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<ActivityLogEntry>>(_entries.Take(limit).ToList());
    }

    private sealed class FakeOutboxRepository : IOutboxRepository
    {
        public List<OutboxMessage> Messages { get; } = new();

        public Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }

        public Task AddRangeAsync(IEnumerable<OutboxMessage> messages, CancellationToken cancellationToken = default)
        {
            Messages.AddRange(messages);
            return Task.CompletedTask;
        }

        public Task<OutboxMessage?> GetByIdAsync(OutboxMessageId id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Messages.FirstOrDefault(m => m.Id.Value == id.Value));

        public Task<OutboxMessage?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(Messages.FirstOrDefault(m => m.IdempotencyKey == idempotencyKey));

        public Task<IReadOnlyList<OutboxMessage>> ClaimMessagesAsync(int batchSize, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OutboxMessage>>([]);

        public Task UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<OutboxMessage>> GetStaleProcessingMessagesAsync(TimeSpan staleThreshold, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OutboxMessage>>([]);

        public Task<OutboxStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new OutboxStatistics(0, 0, 0, 0, 0, 0, null, new Dictionary<string, int>()));

        public Task<IReadOnlyList<OutboxMessage>> GetDeadLetterAndFailedMessagesAsync(int maxCount = 50, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OutboxMessage>>([]);

        public Task<IReadOnlyList<OutboxMessage>> GetUncompletedMessagesByTypeAsync(string messageType, int maxCount = 100, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OutboxMessage>>([]);
    }
}
