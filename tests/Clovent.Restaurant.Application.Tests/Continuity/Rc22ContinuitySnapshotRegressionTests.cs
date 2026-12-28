using Clovent.Restaurant.Application.Continuity;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.Continuity;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.Continuity;

/// <summary>
/// RC22 subagent 4 regressions for offline replay receipt snapshots: balanced replay payment,
/// net-of-discount taxable base and exclusive/inclusive tax totals must agree with the line items.
/// </summary>
public sealed class Rc22ContinuitySnapshotRegressionTests
{
    [Fact]
    public async Task ReplayPendingAsync_WritesBalancedSnapshotAndNetOfDiscountTaxableBase()
    {
        var journalStore = new FakeContinuityJournalStore();
        var orderRepo = new FakeOrderRepository();
        var lineRepo = new FakeOrderLineRepository();
        var paymentRepo = new FakePaymentRepository();
        var methodRepo = new FakePaymentMethodRepository();
        var outboxRepo = new FakeOutboxRepository();
        var unitOfWork = new FakeUnitOfWork();
        await methodRepo.AddAsync(PaymentMethod.Create(PaymentMethodName.Create("Cash")));

        var txId = Guid.NewGuid();
        var seq = 1L;
        var now = DateTimeOffset.UtcNow;
        const string terminalId = "POS-01";
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        const string cashierName = "Cashier Bob";
        const decimal grandTotal = 308m;
        const string paymentType = "Cash";

        var checksum = EmergencyTransaction.ComputeChecksum(
            txId, seq, now, terminalId, branchId, warehouseId, cashierName, grandTotal, paymentType);
        var hmac = EmergencyTransaction.ComputeHmacSignature(
            txId, seq, EmergencyTransaction.GenesisHash, now, terminalId, branchId, warehouseId, cashierName, grandTotal, paymentType);

        var exclusiveLine = new EmergencyTransactionLine(
            Guid.NewGuid(), "SKU-A", "Exclusive Item", 2, 100m, 200m, null,
            TaxRatePercentage: 10m, TaxAmount: 18m, TaxIsInclusive: false, DiscountAmount: 20m);
        var inclusiveLine = new EmergencyTransactionLine(
            Guid.NewGuid(), "SKU-B", "Inclusive Item", 1, 110m, 110m, null,
            TaxRatePercentage: 10m, TaxAmount: 10m, TaxIsInclusive: true, DiscountAmount: 0m);

        // RoundingAmount is deliberately non-zero to prove the replayed snapshot does not expose
        // it as an unpaid Balance (the order is settled in full by the replay Cash payment).
        var snapshot = new EmergencyOrderSnapshot(
            "TakeAway", null, null,
            [exclusiveLine, inclusiveLine],
            310m, 28m, 20m, 0m, grandTotal, "Customer note", null, RoundingAmount: 0.50m);

        var tx = new EmergencyTransaction
        {
            TransactionId = txId,
            SequenceNumber = seq,
            PreviousTransactionHash = EmergencyTransaction.GenesisHash,
            TimestampUtc = now,
            TerminalId = terminalId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            CashierId = Guid.NewGuid(),
            CashierName = cashierName,
            OrderSnapshot = snapshot,
            PaymentType = paymentType,
            AmountTendered = 310m,
            ChangeGiven = 2m,
            Checksum = checksum,
            HmacSignature = hmac,
            ReconciliationStatus = ReconciliationStatus.PendingReplay
        };
        await journalStore.AppendAsync(tx);

        var replayer = new EmergencyJournalReplayer(
            journalStore, orderRepo, lineRepo, paymentRepo, methodRepo, unitOfWork, outboxRepo);
        var result = await replayer.ReplayPendingAsync();

        Assert.Equal(1, result.SuccessCount);
        Assert.Equal(0, result.FailedCount);

        var order = Assert.Single(await orderRepo.GetAllAsync());
        Assert.NotNull(order.ReceiptSnapshotJson);
        var receipt = System.Text.Json.JsonSerializer.Deserialize<ReceiptSnapshot>(order.ReceiptSnapshotJson!);
        Assert.NotNull(receipt);

        Assert.Equal(0m, receipt!.Balance);
        Assert.Equal(grandTotal, receipt.GrandTotal);
        Assert.Equal(280m, receipt.TotalTaxableBase);
        Assert.Equal(18m, receipt.TotalExclusiveTax);
        Assert.Equal(10m, receipt.TotalInclusiveTax);
        Assert.Equal(2, receipt.Items.Count);
        Assert.Equal(180m, receipt.Items[0].TaxableBase);
        Assert.Equal(100m, receipt.Items[1].TaxableBase);

        var payment = Assert.Single(receipt.Payments);
        Assert.Equal(grandTotal, payment.Amount);
        Assert.Equal("Cash", payment.PaymentMethodName);
        Assert.True(receipt.IsValid(out var validationError), validationError);

        var savedLines = await lineRepo.GetByOrderIdAsync(order.Id);
        Assert.Equal(2, savedLines.Count);
        Assert.Contains(savedLines, l => l.TaxableBase == 180m && l.TaxAmount == 18m);
        Assert.Contains(savedLines, l => l.TaxableBase == 100m && l.TaxAmount == 10m);

        // RC23: TaxBreakdown must be populated deterministically from line tax snapshots.
        Assert.NotNull(receipt.TaxBreakdown);
        Assert.Equal(2, receipt.TaxBreakdown!.Count);

        var exclusiveGroup = receipt.TaxBreakdown[0];
        Assert.Equal("PRA", exclusiveGroup.Authority);
        Assert.Equal("PK-TAX-10", exclusiveGroup.TaxCode);
        Assert.Equal(10m, exclusiveGroup.RatePercentage);
        Assert.Equal("Taxable", exclusiveGroup.TaxClassification);
        Assert.False(exclusiveGroup.TaxIsInclusive);
        Assert.Equal(180m, exclusiveGroup.TaxableBase);
        Assert.Equal(18m, exclusiveGroup.TaxAmount);

        var inclusiveGroup = receipt.TaxBreakdown[1];
        Assert.Equal("PRA", inclusiveGroup.Authority);
        Assert.Equal("PK-TAX-10", inclusiveGroup.TaxCode);
        Assert.Equal(10m, inclusiveGroup.RatePercentage);
        Assert.Equal("Taxable", inclusiveGroup.TaxClassification);
        Assert.True(inclusiveGroup.TaxIsInclusive);
        Assert.Equal(100m, inclusiveGroup.TaxableBase);
        Assert.Equal(10m, inclusiveGroup.TaxAmount);

        Assert.Equal(receipt.TotalTaxableBase, receipt.TaxBreakdown.Sum(t => t.TaxableBase));
        Assert.Equal(receipt.TotalExclusiveTax, receipt.TaxBreakdown.Where(t => !t.TaxIsInclusive).Sum(t => t.TaxAmount));
        Assert.Equal(receipt.TotalInclusiveTax, receipt.TaxBreakdown.Where(t => t.TaxIsInclusive).Sum(t => t.TaxAmount));
    }

    [Fact]
    public async Task ReplayPendingAsync_MixedExclusiveInclusiveAndExemptLines_PopulatesDeterministicTaxBreakdown()
    {
        var journalStore = new FakeContinuityJournalStore();
        var orderRepo = new FakeOrderRepository();
        var lineRepo = new FakeOrderLineRepository();
        var paymentRepo = new FakePaymentRepository();
        var methodRepo = new FakePaymentMethodRepository();
        var outboxRepo = new FakeOutboxRepository();
        var unitOfWork = new FakeUnitOfWork();
        await methodRepo.AddAsync(PaymentMethod.Create(PaymentMethodName.Create("Cash")));

        // Intentionally supply lines out of TaxCode order to prove deterministic grouping/sorting.
        var exclusiveLineA = new EmergencyTransactionLine(
            Guid.NewGuid(), "SKU-E1", "Exclusive Item 1", 1, 100m, 100m, null,
            TaxRatePercentage: 16m, TaxAmount: 16m, TaxIsInclusive: false, DiscountAmount: 0m);
        var exemptLine = new EmergencyTransactionLine(
            Guid.NewGuid(), "SKU-X1", "Exempt Item", 1, 50m, 50m, null,
            TaxRatePercentage: 0m, TaxAmount: 0m, TaxIsInclusive: false, DiscountAmount: 0m);
        var inclusiveLine = new EmergencyTransactionLine(
            Guid.NewGuid(), "SKU-I1", "Inclusive Item", 1, 110m, 110m, null,
            TaxRatePercentage: 10m, TaxAmount: 10m, TaxIsInclusive: true, DiscountAmount: 0m);
        var exclusiveLineB = new EmergencyTransactionLine(
            Guid.NewGuid(), "SKU-E2", "Exclusive Item 2", 2, 100m, 200m, null,
            TaxRatePercentage: 16m, TaxAmount: 28.80m, TaxIsInclusive: false, DiscountAmount: 20m);

        var grandTotal = 484.80m;
        var tx = CreateSignedTransaction(
            sequenceNumber: 20L,
            lines: [exclusiveLineA, exemptLine, inclusiveLine, exclusiveLineB],
            subtotal: 460m,
            taxTotal: 54.80m,
            discountTotal: 20m,
            grandTotal: grandTotal);
        await journalStore.AppendAsync(tx);

        var replayer = new EmergencyJournalReplayer(
            journalStore, orderRepo, lineRepo, paymentRepo, methodRepo, unitOfWork, outboxRepo);
        var first = await replayer.ReplayPendingAsync();
        Assert.Equal(1, first.SuccessCount);
        Assert.Equal(0, first.DuplicateIgnoredCount);
        Assert.Equal(0, first.FailedCount);

        var order = Assert.Single(await orderRepo.GetAllAsync());
        var receipt = System.Text.Json.JsonSerializer.Deserialize<ReceiptSnapshot>(order.ReceiptSnapshotJson!);
        Assert.NotNull(receipt);
        Assert.NotNull(receipt!.TaxBreakdown);
        Assert.Equal(3, receipt.TaxBreakdown!.Count);

        // Sorted deterministically by TaxCode -> Authority -> TaxClassification -> TaxIsInclusive -> RatePercentage.
        Assert.Collection(
            receipt.TaxBreakdown,
            exempt =>
            {
                Assert.Equal("PRA", exempt.Authority);
                Assert.Equal("PK-EXEMPT", exempt.TaxCode);
                Assert.Equal(0m, exempt.RatePercentage);
                Assert.Equal("Exempt", exempt.TaxClassification);
                Assert.False(exempt.TaxIsInclusive);
                Assert.Equal(50m, exempt.TaxableBase);
                Assert.Equal(0m, exempt.TaxAmount);
            },
            inclusive =>
            {
                Assert.Equal("PRA", inclusive.Authority);
                Assert.Equal("PK-TAX-10", inclusive.TaxCode);
                Assert.Equal(10m, inclusive.RatePercentage);
                Assert.Equal("Taxable", inclusive.TaxClassification);
                Assert.True(inclusive.TaxIsInclusive);
                Assert.Equal(100m, inclusive.TaxableBase);
                Assert.Equal(10m, inclusive.TaxAmount);
            },
            exclusive =>
            {
                Assert.Equal("PRA", exclusive.Authority);
                Assert.Equal("PK-TAX-16", exclusive.TaxCode);
                Assert.Equal(16m, exclusive.RatePercentage);
                Assert.Equal("Taxable", exclusive.TaxClassification);
                Assert.False(exclusive.TaxIsInclusive);
                Assert.Equal(280m, exclusive.TaxableBase);
                Assert.Equal(44.80m, exclusive.TaxAmount);
            });

        Assert.Equal(430m, receipt.TotalTaxableBase);
        Assert.Equal(44.80m, receipt.TotalExclusiveTax);
        Assert.Equal(10m, receipt.TotalInclusiveTax);

        // Duplicate replay prevention: re-queuing the same journal entry must not create a second order.
        tx.ReconciliationStatus = ReconciliationStatus.PendingReplay;
        await journalStore.UpdateAsync(tx);
        var second = await replayer.ReplayPendingAsync();
        Assert.Equal(0, second.SuccessCount);
        Assert.Equal(1, second.DuplicateIgnoredCount);
        Assert.Equal(0, second.FailedCount);
        Assert.Single(await orderRepo.GetAllAsync());
        Assert.Equal(ReconciliationStatus.DuplicateIgnored, tx.ReconciliationStatus);
    }

    [Fact]
    public async Task ReplayPendingAsync_TransientFailureThenRetry_SucceedsOnceWithTaxBreakdown()
    {
        var journalStore = new FakeContinuityJournalStore();
        var orderRepo = new FakeOrderRepository();
        var lineRepo = new FakeOrderLineRepository();
        var paymentRepo = new FakePaymentRepository();
        var methodRepo = new FakePaymentMethodRepository();
        var outboxRepo = new FakeOutboxRepository();
        var unitOfWork = new FakeUnitOfWork();
        await methodRepo.AddAsync(PaymentMethod.Create(PaymentMethodName.Create("Cash")));

        var line = new EmergencyTransactionLine(
            Guid.NewGuid(), "SKU-R1", "Retry Item", 1, 200m, 200m, null,
            TaxRatePercentage: 16m, TaxAmount: 32m, TaxIsInclusive: false, DiscountAmount: 0m);
        var tx = CreateSignedTransaction(
            sequenceNumber: 21L,
            lines: [line],
            subtotal: 200m,
            taxTotal: 32m,
            discountTotal: 0m,
            grandTotal: 232m);
        await journalStore.AppendAsync(tx);

        // Attempt 1: transient SQL timeout rolls back the DB transaction and leaves record PendingReplay.
        var failedTxOrderRepo = new FakeOrderRepository();
        var failedTxLineRepo = new FakeOrderLineRepository();
        var failedTxOutboxRepo = new FakeOutboxRepository();
        var transientReplayer = new EmergencyJournalReplayer(
            journalStore,
            failedTxOrderRepo,
            failedTxLineRepo,
            new NonCommittingPaymentRepository(paymentRepo),
            methodRepo,
            new ThrowingUnitOfWork(new TimeoutException("Simulated SQL transient timeout")),
            failedTxOutboxRepo);
        var failed = await transientReplayer.ReplayPendingAsync();
        Assert.Equal(0, failed.SuccessCount);
        Assert.Equal(1, failed.FailedCount);
        Assert.Equal(ReconciliationStatus.PendingReplay, tx.ReconciliationStatus);
        Assert.Empty(await orderRepo.GetAllAsync());

        // Attempt 2: DB recovers, retry succeeds with TaxBreakdown populated.
        var recoveryReplayer = new EmergencyJournalReplayer(
            journalStore, orderRepo, lineRepo, paymentRepo, methodRepo, unitOfWork, outboxRepo);
        var recovered = await recoveryReplayer.ReplayPendingAsync();
        Assert.Equal(1, recovered.SuccessCount);
        Assert.Equal(0, recovered.FailedCount);
        Assert.Equal(ReconciliationStatus.Replayed, tx.ReconciliationStatus);

        var order = Assert.Single(await orderRepo.GetAllAsync());
        var receipt = System.Text.Json.JsonSerializer.Deserialize<ReceiptSnapshot>(order.ReceiptSnapshotJson!);
        Assert.NotNull(receipt?.TaxBreakdown);
        var group = Assert.Single(receipt!.TaxBreakdown!);
        Assert.Equal("PK-TAX-16", group.TaxCode);
        Assert.Equal(200m, group.TaxableBase);
        Assert.Equal(32m, group.TaxAmount);
    }

    private static EmergencyTransaction CreateSignedTransaction(
        long sequenceNumber,
        IReadOnlyList<EmergencyTransactionLine> lines,
        decimal subtotal,
        decimal taxTotal,
        decimal discountTotal,
        decimal grandTotal)
    {
        var txId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        const string terminalId = "POS-01";
        var branchId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        const string cashierName = "Cashier Bob";
        const string paymentType = "Cash";

        var checksum = EmergencyTransaction.ComputeChecksum(
            txId, sequenceNumber, now, terminalId, branchId, warehouseId, cashierName, grandTotal, paymentType);
        var hmac = EmergencyTransaction.ComputeHmacSignature(
            txId, sequenceNumber, EmergencyTransaction.GenesisHash, now, terminalId, branchId, warehouseId, cashierName, grandTotal, paymentType);

        var snapshot = new EmergencyOrderSnapshot(
            "TakeAway", null, null, lines, subtotal, taxTotal, discountTotal, 0m, grandTotal, null, null);

        return new EmergencyTransaction
        {
            TransactionId = txId,
            SequenceNumber = sequenceNumber,
            PreviousTransactionHash = EmergencyTransaction.GenesisHash,
            TimestampUtc = now,
            TerminalId = terminalId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            CashierId = Guid.NewGuid(),
            CashierName = cashierName,
            OrderSnapshot = snapshot,
            PaymentType = paymentType,
            AmountTendered = grandTotal,
            ChangeGiven = 0m,
            Checksum = checksum,
            HmacSignature = hmac,
            ReconciliationStatus = ReconciliationStatus.PendingReplay
        };
    }

    private sealed class ThrowingUnitOfWork(Exception exceptionToThrow) : Clovent.Restaurant.Application.IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromException(exceptionToThrow);
    }

    private sealed class NonCommittingPaymentRepository(Clovent.Restaurant.Payments.IPaymentRepository inner) : Clovent.Restaurant.Payments.IPaymentRepository
    {
        public Task<Clovent.Restaurant.Payments.Payment?> GetByIdAsync(Clovent.Restaurant.Payments.PaymentId id, CancellationToken cancellationToken = default) => inner.GetByIdAsync(id, cancellationToken);
        public Task<IReadOnlyCollection<Clovent.Restaurant.Payments.Payment>> GetByOrderIdAsync(OrderId orderId, CancellationToken cancellationToken = default) => inner.GetByOrderIdAsync(orderId, cancellationToken);
        public Task<IReadOnlyCollection<Clovent.Restaurant.Payments.Payment>> GetByShiftIdAsync(Clovent.Restaurant.Shifts.ShiftId shiftId, CancellationToken cancellationToken = default) => inner.GetByShiftIdAsync(shiftId, cancellationToken);
        public Task<IReadOnlyCollection<Clovent.Restaurant.Payments.Payment>> GetAllAsync(CancellationToken cancellationToken = default) => inner.GetAllAsync(cancellationToken);
        public Task<Clovent.Restaurant.Payments.Payment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) => Task.FromResult<Clovent.Restaurant.Payments.Payment?>(null);
        public Task AddAsync(Clovent.Restaurant.Payments.Payment payment, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(Clovent.Restaurant.Payments.Payment payment, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
