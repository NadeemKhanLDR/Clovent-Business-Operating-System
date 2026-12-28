using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Clovent.Desktop.Forms.Base;
using Clovent.Inventory.Application.Adjustments.Reconciliation;

namespace Clovent.Desktop.Inventory.Reconciliation;

/// <summary>
/// Pure, testable preview of a proposed owner-confirmed reconciliation adjustment.
/// The signed delta is <c>physical quantity - system ledger quantity</c>
/// (<see cref="WarehouseInventoryReconciliationDto.RawLedgerSum"/>), so a positive
/// delta raises the ledger sum (<c>Reconciliation:Increase</c>) and a negative delta
/// lowers it (<c>Reconciliation:Decrease</c>).
/// </summary>
/// <param name="WarehouseId">Warehouse being reconciled.</param>
/// <param name="ProductVariantId">Product variant being reconciled.</param>
/// <param name="StoredQuantityOnHand">Stored on-hand quantity from <c>WarehouseStocks</c>.</param>
/// <param name="SystemLedgerQuantity">Signed ledger sum (system quantity).</param>
/// <param name="PhysicalQuantity">Owner-entered physical count.</param>
/// <param name="ProposedDelta">Signed delta = physical - system ledger quantity.</param>
/// <param name="ProjectedLedgerSum">Ledger sum after applying the delta.</param>
/// <param name="ProjectedVariance">Stored on-hand minus projected ledger sum.</param>
/// <param name="Reason">Trimmed audit reason.</param>
/// <param name="IsValid">Whether the preview can be applied.</param>
/// <param name="ValidationError">Validation message when <paramref name="IsValid"/> is false.</param>
internal sealed record ReconciliationPreview(
    Guid WarehouseId,
    Guid ProductVariantId,
    decimal StoredQuantityOnHand,
    decimal SystemLedgerQuantity,
    decimal PhysicalQuantity,
    decimal ProposedDelta,
    decimal ProjectedLedgerSum,
    decimal ProjectedVariance,
    string Reason,
    bool IsValid,
    string ValidationError)
{
    /// <summary>Whether the proposed adjustment increases the ledger.</summary>
    public bool IsIncrease => ProposedDelta > 0m;

    /// <summary>Whether the proposed adjustment decreases the ledger.</summary>
    public bool IsDecrease => ProposedDelta < 0m;

    /// <summary>Whether the physical count matches the ledger and no adjustment is needed.</summary>
    public bool IsNoOp => ProposedDelta == 0m;

    /// <summary>Human-readable adjustment direction.</summary>
    public string Direction => IsIncrease ? "Increase" : IsDecrease ? "Decrease" : "None";

    /// <summary>Whether the stored quantity equals the projected ledger sum after the adjustment.</summary>
    public bool WillBeBalanced => ProjectedVariance == 0m;

    /// <summary>Whether the physical count differs from the stored on-hand quantity.</summary>
    public bool PhysicalDiffersFromStoredOnHand => PhysicalQuantity != StoredQuantityOnHand;

    /// <summary>Creates a deterministic idempotency key for this preview and confirmation.</summary>
    public Guid CreateIdempotencyKey(Guid confirmationId) =>
        ReconciliationIdempotency.CreateKey(
            confirmationId,
            WarehouseId,
            ProductVariantId,
            PhysicalQuantity,
            SystemLedgerQuantity,
            Reason);

    /// <summary>Formats the live preview text shown to the owner.</summary>
    public string Describe()
    {
        if (IsNoOp)
        {
            return $"System ledger: {QuantityDisplay.Format(SystemLedgerQuantity)} | Physical: {QuantityDisplay.Format(PhysicalQuantity)} | Proposed delta: {QuantityDisplay.Format(0m)} (None)";
        }

        var sign = ProposedDelta > 0m ? "+" : string.Empty;
        return $"System ledger: {QuantityDisplay.Format(SystemLedgerQuantity)} | Physical: {QuantityDisplay.Format(PhysicalQuantity)} | Proposed delta: {sign}{QuantityDisplay.Format(ProposedDelta)} ({Direction}) | Projected ledger: {QuantityDisplay.Format(ProjectedLedgerSum)} | Projected variance: {QuantityDisplay.Format(ProjectedVariance)}";
    }
}

/// <summary>
/// Validates and computes <see cref="ReconciliationPreview"/> values without any UI dependencies.
/// </summary>
internal static class ReconciliationPreviewCalculator
{
    /// <summary>Validation message when no physical quantity has been entered.</summary>
    public const string PhysicalQuantityRequiredMessage = "Enter the physical quantity.";

    /// <summary>Validation message when the physical quantity is negative.</summary>
    public const string PhysicalQuantityNegativeMessage = "Physical quantity cannot be negative.";

    /// <summary>Validation message when the adjustment reason is blank.</summary>
    public const string ReasonRequiredMessage = "Reason is required.";

    /// <summary>Validation message when the physical count already matches the ledger sum.</summary>
    public const string NoAdjustmentRequiredMessage = "No adjustment required: physical quantity matches the ledger system balance.";

    /// <summary>
    /// Computes the proposed signed adjustment and validation state for the given snapshot and input.
    /// </summary>
    public static ReconciliationPreview Compute(
        WarehouseInventoryReconciliationDto snapshot,
        decimal? physicalQuantity,
        string? reason)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var reasonText = (reason ?? string.Empty).Trim();
        var physical = physicalQuantity ?? 0m;
        var delta = physical - snapshot.RawLedgerSum;
        var projectedLedgerSum = snapshot.RawLedgerSum + delta;
        var projectedVariance = snapshot.QuantityOnHand - projectedLedgerSum;

        string error;
        if (physicalQuantity is null)
        {
            error = PhysicalQuantityRequiredMessage;
        }
        else if (physicalQuantity < 0m)
        {
            error = PhysicalQuantityNegativeMessage;
        }
        else if (reasonText.Length == 0)
        {
            error = ReasonRequiredMessage;
        }
        else if (delta == 0m)
        {
            error = NoAdjustmentRequiredMessage;
        }
        else
        {
            error = string.Empty;
        }

        return new ReconciliationPreview(
            snapshot.WarehouseId.Value,
            snapshot.ProductVariantId.Value,
            snapshot.QuantityOnHand,
            snapshot.RawLedgerSum,
            physical,
            delta,
            projectedLedgerSum,
            projectedVariance,
            reasonText,
            IsValid: error.Length == 0,
            ValidationError: error);
    }
}

/// <summary>
/// Deterministic idempotency-key generation for owner-confirmed reconciliation adjustments.
/// A confirmation identifier is created once per pending confirmation and reused for retries,
/// so re-submitting the same confirmation always computes the exact same key.
/// </summary>
internal static class ReconciliationIdempotency
{
    private const string CanonicalPrefix = "inventory-reconciliation-v1";

    /// <summary>Creates a new confirmation identifier (one per user confirmation attempt).</summary>
    public static Guid NewConfirmationId() => Guid.NewGuid();

    /// <summary>
    /// Creates a deterministic idempotency key from the confirmation identifier and the exact
    /// reconciliation inputs. Whitespace and case differences in the reason are normalized;
    /// trailing decimal zeros are normalized.
    /// </summary>
    public static Guid CreateKey(
        Guid confirmationId,
        Guid warehouseId,
        Guid productVariantId,
        decimal physicalQuantity,
        decimal systemLedgerQuantity,
        string? reason)
    {
        if (confirmationId == Guid.Empty)
        {
            throw new ArgumentException("A confirmation identifier is required for deterministic idempotency.", nameof(confirmationId));
        }

        var canonical = string.Join(
            '|',
            CanonicalPrefix,
            confirmationId.ToString("N"),
            warehouseId.ToString("N"),
            productVariantId.ToString("N"),
            NormalizeDecimal(physicalQuantity),
            NormalizeDecimal(systemLedgerQuantity),
            (reason ?? string.Empty).Trim().ToUpperInvariant());

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return new Guid(hash.AsSpan(0, 16));
    }

    private static string NormalizeDecimal(decimal value) =>
        (value == 0m ? 0m : value).ToString("0.############################", CultureInfo.InvariantCulture);
}
