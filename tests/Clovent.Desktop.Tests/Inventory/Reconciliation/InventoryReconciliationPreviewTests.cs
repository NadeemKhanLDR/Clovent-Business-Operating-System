using Clovent.Catalog.Variants;
using Clovent.Desktop.Inventory.Reconciliation;
using Clovent.Inventory.Application.Adjustments.Reconciliation;
using Clovent.MasterData.Warehouses;
using Xunit;

namespace Clovent.Desktop.Tests.Inventory.Reconciliation;

public sealed class InventoryReconciliationPreviewTests
{
    private static readonly WarehouseId WarehouseA = new(Guid.Parse("64547613-F722-438F-915C-D7C3FC2FA732"));
    private static readonly WarehouseId WarehouseB = new(Guid.Parse("45D4283A-D088-49FE-B255-075E9516E29A"));
    private static readonly ProductVariantId VariantA = new(Guid.Parse("01CEBD6D-C36B-4C0A-9BC6-0AA9B5F3A9ED"));
    private static readonly ProductVariantId VariantB = new(Guid.Parse("02CEBD6D-C36B-4C0A-9BC6-0AA9B5F3A9EE"));

    private static WarehouseInventoryReconciliationDto Snapshot(
        decimal onHand = 70m,
        decimal ledger = 60m,
        int legacy = 0,
        int transactions = 3,
        WarehouseId? warehouse = null,
        ProductVariantId? variant = null) =>
        new(
            warehouse ?? WarehouseA,
            variant ?? VariantA,
            onHand,
            ledger,
            onHand - ledger,
            legacy,
            transactions);

    [Fact]
    public void Preview_PositiveDelta_ComputesIncreaseAndProjectedBalance()
    {
        var preview = ReconciliationPreviewCalculator.Compute(Snapshot(), physicalQuantity: 70m, reason: "  Physical count  ");

        Assert.True(preview.IsValid);
        Assert.Equal(string.Empty, preview.ValidationError);
        Assert.Equal(10m, preview.ProposedDelta);
        Assert.Equal(70m, preview.ProjectedLedgerSum);
        Assert.Equal(0m, preview.ProjectedVariance);
        Assert.True(preview.IsIncrease);
        Assert.False(preview.IsDecrease);
        Assert.False(preview.IsNoOp);
        Assert.Equal("Increase", preview.Direction);
        Assert.True(preview.WillBeBalanced);
        Assert.False(preview.PhysicalDiffersFromStoredOnHand);
        Assert.Equal("Physical count", preview.Reason);
        Assert.Contains("+10", preview.Describe(), StringComparison.Ordinal);
        Assert.Contains("Increase", preview.Describe(), StringComparison.Ordinal);
    }

    [Fact]
    public void Preview_NegativeDelta_ComputesDecreaseAgainstSignedLedger_AndStoredVarianceWarning()
    {
        // Ledger-only warehouse: no stock row (0 on-hand) with ledger sum 15; physical count 12 => delta -3.
        var preview = ReconciliationPreviewCalculator.Compute(
            Snapshot(onHand: 0m, ledger: 15m),
            physicalQuantity: 12m,
            reason: "Ledger-only count");

        Assert.True(preview.IsValid);
        Assert.Equal(-3m, preview.ProposedDelta);
        Assert.Equal(12m, preview.ProjectedLedgerSum);
        Assert.Equal(-12m, preview.ProjectedVariance);
        Assert.False(preview.IsIncrease);
        Assert.True(preview.IsDecrease);
        Assert.Equal("Decrease", preview.Direction);
        Assert.False(preview.WillBeBalanced);
        Assert.True(preview.PhysicalDiffersFromStoredOnHand);
        Assert.Contains("Decrease", preview.Describe(), StringComparison.Ordinal);
    }

    [Fact]
    public void Preview_Validation_FailsClosedInOrder_ForMissingNegativeReasonAndNoOp()
    {
        var missingQuantity = ReconciliationPreviewCalculator.Compute(Snapshot(), physicalQuantity: null, reason: null);
        Assert.False(missingQuantity.IsValid);
        Assert.Equal(ReconciliationPreviewCalculator.PhysicalQuantityRequiredMessage, missingQuantity.ValidationError);

        var negativeQuantity = ReconciliationPreviewCalculator.Compute(Snapshot(), physicalQuantity: -1m, reason: "Count");
        Assert.False(negativeQuantity.IsValid);
        Assert.Equal(ReconciliationPreviewCalculator.PhysicalQuantityNegativeMessage, negativeQuantity.ValidationError);

        var missingReason = ReconciliationPreviewCalculator.Compute(Snapshot(), physicalQuantity: 70m, reason: "   ");
        Assert.False(missingReason.IsValid);
        Assert.Equal(ReconciliationPreviewCalculator.ReasonRequiredMessage, missingReason.ValidationError);

        var noOp = ReconciliationPreviewCalculator.Compute(Snapshot(ledger: 60m), physicalQuantity: 60m, reason: "Count");
        Assert.False(noOp.IsValid);
        Assert.True(noOp.IsNoOp);
        Assert.Equal(ReconciliationPreviewCalculator.NoAdjustmentRequiredMessage, noOp.ValidationError);
    }

    [Fact]
    public void Preview_ZeroPhysicalAgainstZeroLedger_IsNoOp_AndCannotBeApplied()
    {
        var preview = ReconciliationPreviewCalculator.Compute(
            Snapshot(onHand: 0m, ledger: 0m),
            physicalQuantity: 0m,
            reason: "Zero check");

        Assert.False(preview.IsValid);
        Assert.Equal(0m, preview.ProposedDelta);
        Assert.True(preview.IsNoOp);
        Assert.Equal(ReconciliationPreviewCalculator.NoAdjustmentRequiredMessage, preview.ValidationError);
    }

    [Fact]
    public void IdempotencyKey_IsDeterministic_ForSameConfirmationAndNormalizedInputs()
    {
        var confirmationId = Guid.NewGuid();

        var first = ReconciliationIdempotency.CreateKey(
            confirmationId, WarehouseA.Value, VariantA.Value, 12.00m, 15m, "Owner count");
        var second = ReconciliationIdempotency.CreateKey(
            confirmationId, WarehouseA.Value, VariantA.Value, 12m, 15.0m, "  owner count  ");

        Assert.NotEqual(Guid.Empty, first);
        Assert.Equal(first, second);
    }

    [Fact]
    public void IdempotencyKey_Changes_WhenConfirmationOrAnyInputChanges()
    {
        var confirmationId = Guid.NewGuid();
        var baseline = ReconciliationIdempotency.CreateKey(
            confirmationId, WarehouseA.Value, VariantA.Value, 12m, 15m, "Owner count");

        Assert.NotEqual(baseline, ReconciliationIdempotency.CreateKey(
            Guid.NewGuid(), WarehouseA.Value, VariantA.Value, 12m, 15m, "Owner count"));
        Assert.NotEqual(baseline, ReconciliationIdempotency.CreateKey(
            confirmationId, WarehouseB.Value, VariantA.Value, 12m, 15m, "Owner count"));
        Assert.NotEqual(baseline, ReconciliationIdempotency.CreateKey(
            confirmationId, WarehouseA.Value, VariantB.Value, 12m, 15m, "Owner count"));
        Assert.NotEqual(baseline, ReconciliationIdempotency.CreateKey(
            confirmationId, WarehouseA.Value, VariantA.Value, 13m, 15m, "Owner count"));
        Assert.NotEqual(baseline, ReconciliationIdempotency.CreateKey(
            confirmationId, WarehouseA.Value, VariantA.Value, 12m, 16m, "Owner count"));
        Assert.NotEqual(baseline, ReconciliationIdempotency.CreateKey(
            confirmationId, WarehouseA.Value, VariantA.Value, 12m, 15m, "Different reason"));
    }

    [Fact]
    public void IdempotencyKey_RejectsEmptyConfirmationId()
    {
        Assert.Throws<ArgumentException>(() => ReconciliationIdempotency.CreateKey(
            Guid.Empty, WarehouseA.Value, VariantA.Value, 12m, 15m, "Owner count"));
    }

    [Fact]
    public void Preview_CreateIdempotencyKey_MatchesDirectGenerator()
    {
        var confirmationId = Guid.NewGuid();
        var preview = ReconciliationPreviewCalculator.Compute(Snapshot(onHand: 0m, ledger: 15m), 12m, "Ledger-only count");

        Assert.Equal(
            ReconciliationIdempotency.CreateKey(
                confirmationId, WarehouseA.Value, VariantA.Value, 12m, 15m, "Ledger-only count"),
            preview.CreateIdempotencyKey(confirmationId));
    }

    [Fact]
    public void Filters_ParseAndFormat_AllCaptions()
    {
        Assert.Equal(ReconciliationFilter.All, InventoryReconciliationFilters.Parse(null));
        Assert.Equal(ReconciliationFilter.All, InventoryReconciliationFilters.Parse("unknown"));
        Assert.Equal(ReconciliationFilter.DiscrepantOnly, InventoryReconciliationFilters.Parse("Discrepant"));
        Assert.Equal(ReconciliationFilter.BalancedOnly, InventoryReconciliationFilters.Parse("Balanced"));
        Assert.Equal(ReconciliationFilter.LegacyAmbiguityOnly, InventoryReconciliationFilters.Parse("Legacy Ambiguity"));
        Assert.Equal(ReconciliationFilter.LegacyAmbiguityOnly, InventoryReconciliationFilters.Parse("LegacyAmbiguity"));

        Assert.Equal("All", InventoryReconciliationFilters.Format(ReconciliationFilter.All));
        Assert.Equal("Discrepant", InventoryReconciliationFilters.Format(ReconciliationFilter.DiscrepantOnly));
        Assert.Equal("Balanced", InventoryReconciliationFilters.Format(ReconciliationFilter.BalancedOnly));
        Assert.Equal("Legacy Ambiguity", InventoryReconciliationFilters.Format(ReconciliationFilter.LegacyAmbiguityOnly));
    }

    [Theory]
    [InlineData(10.0, 10.0, 0, "Balanced")]
    [InlineData(10.0, 9.0, 0, "Discrepant")]
    [InlineData(10.0, 10.0, 2, "Legacy Ambiguity")]
    [InlineData(10.0, 9.0, 2, "Discrepant + Legacy")]
    public void RowStatus_MapsSnapshotState(double onHand, double ledger, int legacy, string expectedStatus)
    {
        var row = InventoryReconciliationRow.Create(
            Snapshot((decimal)onHand, (decimal)ledger, legacy),
            "Main Warehouse",
            "SKU-1",
            "Product One");

        Assert.Equal(expectedStatus, row.Status);
        Assert.Equal("Main Warehouse", row.WarehouseName);
        Assert.Equal("SKU-1", row.Sku);
        Assert.Equal("Product One", row.ProductName);
        Assert.Equal(legacy, row.LegacyUnqualifiedAdjustmentCount);
    }

    [Fact]
    public void HistoryRow_MapsAppliedAndDuplicatePreventedAudits()
    {
        var appliedAudit = AuditRecord(duplicatePrevented: false);
        var applied = InventoryReconciliationHistoryRow.Create(appliedAudit, "Main", "SKU-1", "Product");

        Assert.Equal("Applied", applied.Result);
        Assert.False(applied.DuplicatePrevented);
        Assert.Equal(10m, applied.AppliedDelta);
        Assert.Equal(70m, applied.AfterRawLedgerSum);
        Assert.Equal(0m, applied.AfterVariance);
        Assert.Equal(appliedAudit.ReconciliationKey, applied.ReconciliationKey);

        var duplicateAudit = AuditRecord(duplicatePrevented: true);
        var duplicate = InventoryReconciliationHistoryRow.Create(duplicateAudit, "Main", "SKU-1", "Product");
        Assert.Equal("Duplicate Prevented", duplicate.Result);
        Assert.True(duplicate.DuplicatePrevented);
    }

    private static ReconciliationAuditRecordDto AuditRecord(bool duplicatePrevented)
    {
        var before = Snapshot(onHand: 70m, ledger: 60m);
        var after = Snapshot(onHand: 70m, ledger: 70m);
        var key = Guid.NewGuid();

        return new ReconciliationAuditRecordDto(
            key,
            WarehouseA,
            VariantA,
            DateTimeOffset.UtcNow,
            "Owner count",
            before,
            after,
            new ReconciliationAdjustmentResultDto(
                WasApplied: !duplicatePrevented,
                DuplicatePrevented: duplicatePrevented,
                TransactionId: Guid.NewGuid(),
                ReferenceType: InventoryReconciliationCalculator.ReconciliationIncreaseReferenceType,
                ReferenceId: key,
                SignedDelta: 10m));
    }
}
