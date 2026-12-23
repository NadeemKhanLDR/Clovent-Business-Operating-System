using Clovent.Catalog.Variants;
using Clovent.Domain;
using Clovent.Restaurant.OrderLines.Events;
using Clovent.Restaurant.Orders;

namespace Clovent.Restaurant.OrderLines;

/// <summary>
/// One line of an <see cref="Orders.Order"/> - a quantity of one
/// <see cref="ProductVariantId"/> at a price/tax rate snapshotted at the
/// moment it was added, so a later catalog price or tax-rate change never
/// retroactively alters an order already in progress or completed. A
/// separate aggregate from <see cref="Orders.Order"/> (not a child entity
/// embedded in it) so it can be reassigned to a different order
/// (<see cref="TransferToOrder"/>) for Table Split/Merge without touching
/// the order aggregates themselves beyond updating their own id lists - see
/// <c>OrderLifecycle.md</c>.
/// </summary>
public sealed class OrderLine : AggregateRoot<OrderLineId>
{
    /// <summary>The order this line currently belongs to - mutable via <see cref="TransferToOrder"/> for Table Split/Merge.</summary>
    public OrderId OrderId { get; private set; }

    /// <summary>The variant being ordered, fixed at creation.</summary>
    public ProductVariantId ProductVariantId { get; }

    /// <summary>The quantity ordered.</summary>
    public decimal Quantity { get; private set; }

    /// <summary>The unit price actually charged - the catalog-snapshotted value, unless <see cref="OverridePrice"/> has since replaced it.</summary>
    public decimal UnitPrice { get; private set; }

    /// <summary>The unit price as originally snapshotted from the catalog at creation - fixed forever, even after <see cref="OverridePrice"/>, so the audit trail always has something to compare the override against.</summary>
    public decimal OriginalUnitPrice { get; }

    /// <summary>Whether <see cref="UnitPrice"/> has been manually overridden away from <see cref="OriginalUnitPrice"/>.</summary>
    public bool IsPriceOverridden { get; private set; }

    /// <summary>Why the price was overridden (required whenever <see cref="IsPriceOverridden"/> is true).</summary>
    public string? PriceOverrideReason { get; private set; }

    /// <summary>Who performed the override (a display name/username, supplied by the caller - this aggregate has no notion of "current user").</summary>
    public string? PriceOverriddenBy { get; private set; }

    /// <summary>UTC instant of the most recent override, if any.</summary>
    public DateTimeOffset? PriceOverriddenAtUtc { get; private set; }

    /// <summary>The tax rate percentage, snapshotted at creation from the product's tax configuration.</summary>
    public decimal TaxRatePercentage { get; }

    /// <summary>Whether <see cref="UnitPrice"/> already includes tax, snapshotted at creation.</summary>
    public bool TaxIsInclusive { get; }

    /// <summary>Free-text item notes (e.g. "no onions"), if any.</summary>
    public string? Notes { get; private set; }

    /// <summary>Whether this line has been voided - excluded from totals and kitchen tickets, but never physically removed once created.</summary>
    public bool IsVoided { get; private set; }

    /// <summary>UTC instant this line was created.</summary>
    public DateTimeOffset CreatedAtUtc { get; }

    /// <summary>This line's total before tax/discounts: <see cref="Quantity"/> times <see cref="UnitPrice"/>.</summary>
    public decimal LineTotal => Quantity * UnitPrice;

    /// <summary>Statutory tax classification snapshotted at creation.</summary>
    public string TaxClassification { get; private set; }

    /// <summary>Revenue authority governing this tax snapshotted at creation.</summary>
    public string TaxAuthority { get; private set; }

    /// <summary>Statutory tax code snapshotted at creation.</summary>
    public string TaxCode { get; private set; }

    /// <summary>Net taxable base amount snapshotted at sale completion.</summary>
    public decimal? TaxableBase { get; private set; }

    /// <summary>Allocated order discount amount.</summary>
    public decimal AllocatedDiscount { get; private set; }

    /// <summary>Calculated tax amount snapshotted at sale completion.</summary>
    public decimal? TaxAmount { get; private set; }

    /// <summary>Calculation policy version under which this line was evaluated.</summary>
    public string? CalculationPolicyVersion { get; private set; }

    /// <summary>Takes every persisted field explicitly so this is the single, unambiguous constructor an EF Core Infrastructure implementation can bind to.</summary>
    private OrderLine(
        OrderLineId id,
        OrderId orderId,
        ProductVariantId productVariantId,
        decimal quantity,
        decimal unitPrice,
        decimal originalUnitPrice,
        bool isPriceOverridden,
        string? priceOverrideReason,
        string? priceOverriddenBy,
        DateTimeOffset? priceOverriddenAtUtc,
        decimal taxRatePercentage,
        bool taxIsInclusive,
        string? notes,
        bool isVoided,
        DateTimeOffset createdAtUtc,
        string? taxClassification = null,
        string? taxAuthority = null,
        string? taxCode = null,
        decimal? taxableBase = null,
        decimal allocatedDiscount = 0m,
        decimal? taxAmount = null,
        string? calculationPolicyVersion = null)
    {
        Id = id;
        OrderId = orderId;
        ProductVariantId = productVariantId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        OriginalUnitPrice = originalUnitPrice;
        IsPriceOverridden = isPriceOverridden;
        PriceOverrideReason = priceOverrideReason;
        PriceOverriddenBy = priceOverriddenBy;
        PriceOverriddenAtUtc = priceOverriddenAtUtc;
        TaxRatePercentage = taxRatePercentage;
        TaxIsInclusive = taxIsInclusive;
        Notes = notes;
        IsVoided = isVoided;
        CreatedAtUtc = createdAtUtc;
        TaxClassification = taxClassification ?? (taxRatePercentage > 0m ? "Taxable" : "OutOfScope");
        TaxAuthority = taxAuthority ?? "PRA";
        TaxCode = taxCode ?? (taxRatePercentage > 0m ? $"PK-TAX-{taxRatePercentage:0.##}" : "PK-EXEMPT");
        TaxableBase = taxableBase;
        AllocatedDiscount = allocatedDiscount;
        TaxAmount = taxAmount;
        CalculationPolicyVersion = calculationPolicyVersion ?? "1.3.0-AwayFromZero-v1";
    }

    /// <summary>Creates a new order line.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="quantity"/> is not positive, or <paramref name="unitPrice"/> is negative.</exception>
    public static OrderLine Create(
        OrderId orderId,
        ProductVariantId productVariantId,
        decimal quantity,
        decimal unitPrice,
        decimal taxRatePercentage,
        bool taxIsInclusive,
        string? notes = null,
        string? taxClassification = null,
        string? taxAuthority = null,
        string? taxCode = null)
    {
        RequirePositiveQuantity(quantity);
        RequireNonNegativePrice(unitPrice);

        var now = DateTimeOffset.UtcNow;
        var classification = taxClassification ?? (taxRatePercentage > 0m ? "Taxable" : "OutOfScope");
        var authority = taxAuthority ?? "PRA";
        var code = taxCode ?? (taxRatePercentage > 0m ? $"PK-TAX-{taxRatePercentage:0.##}" : "PK-EXEMPT");

        var line = new OrderLine(
            OrderLineId.New(), orderId, productVariantId, quantity, unitPrice, unitPrice,
            false, null, null, null, taxRatePercentage, taxIsInclusive, notes, false, now,
            classification, authority, code, null, 0m, null, "1.3.0-AwayFromZero-v1");
        line.AddDomainEvent(new OrderLineCreated(line.Id, line.OrderId, line.ProductVariantId, line.Quantity, line.UnitPrice, now));
        return line;
    }

    /// <summary>Captures immutable tax and discount facts calculated at completion.</summary>
    public void SetTaxSnapshot(
        decimal taxableBase,
        decimal taxAmount,
        decimal allocatedDiscount,
        string policyVersion = "1.3.0-AwayFromZero-v1")
    {
        TaxableBase = taxableBase;
        TaxAmount = taxAmount;
        AllocatedDiscount = allocatedDiscount;
        CalculationPolicyVersion = policyVersion;
    }

    /// <summary>Captures immutable tax and discount facts calculated at completion with explicit tax metadata.</summary>
    public void SetTaxSnapshot(
        string taxClassification,
        string taxAuthority,
        string taxCode,
        decimal taxableBase,
        decimal allocatedDiscount,
        decimal taxAmount,
        string policyVersion = "1.3.0-AwayFromZero-v1")
    {
        TaxClassification = taxClassification;
        TaxAuthority = taxAuthority;
        TaxCode = taxCode;
        TaxableBase = taxableBase;
        AllocatedDiscount = allocatedDiscount;
        TaxAmount = taxAmount;
        CalculationPolicyVersion = policyVersion;
    }

    /// <summary>
    /// Manually sets this line's unit price away from its catalog-snapshotted
    /// value - the "Half Chicken Karahi, marked down to 300" case a menu's
    /// fixed price list can't anticipate. <see cref="OriginalUnitPrice"/>
    /// never changes, so re-overriding a line still shows what the catalog
    /// originally charged, not just the last override.
    /// </summary>
    /// <exception cref="RestaurantDomainException"><paramref name="newUnitPrice"/> is negative.</exception>
    public void OverridePrice(decimal newUnitPrice, string reason, string performedBy) =>
        OverridePriceAt(newUnitPrice, reason, performedBy, DateTimeOffset.UtcNow);

    /// <summary>Recreates a journaled line with the captured sale price and any original override facts.</summary>
    public static OrderLine FromEmergencySale(OrderId orderId, Continuity.EmergencyTransactionLine snapshot,
        string taxClassification, string taxAuthority, string taxCode)
    {
        var line = Create(orderId, new ProductVariantId(snapshot.ProductVariantId), snapshot.Quantity,
            snapshot.PriceOverride?.OriginalUnitPrice ?? snapshot.UnitPrice, snapshot.TaxRatePercentage,
            snapshot.TaxIsInclusive, snapshot.Notes, taxClassification, taxAuthority, taxCode);
        if (snapshot.PriceOverride is { } audit)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(audit.PerformedBy);
            ArgumentException.ThrowIfNullOrWhiteSpace(audit.Reason);
            line.OverridePriceAt(snapshot.UnitPrice, audit.Reason, audit.PerformedBy, audit.AtUtc.ToUniversalTime());
        }
        return line;
    }

    private void OverridePriceAt(decimal newUnitPrice, string reason, string performedBy, DateTimeOffset now)
    {
        if (newUnitPrice < 0)
            throw RestaurantDomainException.InvalidPriceOverrideAmount(Id);

        UnitPrice = newUnitPrice;
        IsPriceOverridden = true;
        PriceOverrideReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        PriceOverriddenBy = performedBy;
        PriceOverriddenAtUtc = now;

        AddDomainEvent(new OrderLinePriceOverridden(Id, OriginalUnitPrice, newUnitPrice, PriceOverrideReason ?? string.Empty, performedBy, now));
    }

    /// <summary>Changes the ordered quantity.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="quantity"/> is not positive.</exception>
    public void SetQuantity(decimal quantity)
    {
        RequirePositiveQuantity(quantity);
        if (Quantity == quantity) return;

        Quantity = quantity;
        AddDomainEvent(new OrderLineQuantityChanged(Id, quantity, DateTimeOffset.UtcNow));
    }

    /// <summary>Sets this line's item notes. A no-op (no event raised) if unchanged.</summary>
    public void SetNotes(string? notes)
    {
        if (Notes == notes) return;

        Notes = notes;
        AddDomainEvent(new OrderLineNotesChanged(Id, notes, DateTimeOffset.UtcNow));
    }

    /// <summary>Voids this line - excludes it from totals and future kitchen tickets.</summary>
    /// <exception cref="RestaurantDomainException">The line is already voided.</exception>
    public void Void()
    {
        if (IsVoided)
            throw RestaurantDomainException.OrderLineAlreadyVoided(Id);

        IsVoided = true;
        AddDomainEvent(new OrderLineVoided(Id, DateTimeOffset.UtcNow));
    }

    /// <summary>Restores a voided line.</summary>
    /// <exception cref="RestaurantDomainException">The line is not voided.</exception>
    public void Unvoid()
    {
        if (!IsVoided)
            throw RestaurantDomainException.OrderLineNotVoided(Id);

        IsVoided = false;
        AddDomainEvent(new OrderLineUnvoided(Id, DateTimeOffset.UtcNow));
    }

    /// <summary>Moves this line to a different order - the mechanism behind Table Split/Merge.</summary>
    public void TransferToOrder(OrderId orderId)
    {
        if (OrderId == orderId) return;

        OrderId = orderId;
        AddDomainEvent(new OrderLineTransferredToOrder(Id, orderId, DateTimeOffset.UtcNow));
    }

    private static void RequirePositiveQuantity(decimal quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, "Quantity must be positive.");
    }

    private static void RequireNonNegativePrice(decimal unitPrice)
    {
        if (unitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), unitPrice, "Unit price cannot be negative.");
    }
}
