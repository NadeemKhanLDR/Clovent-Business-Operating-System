using Clovent.Domain;

namespace Clovent.Restaurant.Customers;

/// <summary>
/// A single transaction/ledger entry in a customer's credit account history.
/// Represents debits (credit sales/purchases) or credits (payments received).
/// </summary>
public sealed class CustomerLedgerEntry : AggregateRoot<CustomerLedgerEntryId>
{
    /// <summary>Owning company, matching the customer's explicitly mapped owner.</summary>
    public Guid? CompanyId { get; private set; }

    /// <summary>Assigns ownership once without changing the immutable financial facts.</summary>
    public void AssignCompany(Guid companyId)
    {
        if (companyId == Guid.Empty) throw new ArgumentException("Company is required.", nameof(companyId));
        if (CompanyId.HasValue && CompanyId != companyId)
            throw new InvalidOperationException("Ledger company ownership cannot be reassigned.");
        CompanyId = companyId;
    }
    /// <summary>The customer this ledger entry belongs to.</summary>
    public CustomerId CustomerId { get; }

    /// <summary>UTC date and time the entry was recorded.</summary>
    public DateTimeOffset Date { get; }

    /// <summary>Reference document number (e.g. order number ORD-XXXX or payment PAY-XXXX).</summary>
    public string Reference { get; }

    /// <summary>Brief description of the transaction.</summary>
    public string Description { get; }

    /// <summary>The debit amount (increases outstanding balance, e.g. credit sales).</summary>
    public decimal Debit { get; }

    /// <summary>The credit amount (decreases outstanding balance, e.g. payments received).</summary>
    public decimal Credit { get; }

    /// <summary>The customer's running outstanding balance after this entry.</summary>
    public decimal RunningBalance { get; }

    /// <summary>Shift during which this transaction occurred, if applicable.</summary>
    public Clovent.Restaurant.Shifts.ShiftId? ShiftId { get; }

    /// <summary>Payment method name used for payments (e.g. "Cash", "Card"), if applicable.</summary>
    public string? PaymentMethod { get; }

    /// <summary>Stable identity of a collection attempt, when one was supplied.</summary>
    public Guid? CollectionAttemptId { get; }

    /// <summary>Takes every persisted field explicitly so this is the single, unambiguous constructor an EF Core Infrastructure implementation can bind to.</summary>
    private CustomerLedgerEntry(
        CustomerLedgerEntryId id,
        CustomerId customerId,
        DateTimeOffset date,
        string reference,
        string description,
        decimal debit,
        decimal credit,
        decimal runningBalance,
        Clovent.Restaurant.Shifts.ShiftId? shiftId,
        string? paymentMethod,
        Guid? collectionAttemptId)
    {
        Id = id;
        CustomerId = customerId;
        Date = date;
        Reference = reference;
        Description = description;
        Debit = debit;
        Credit = credit;
        RunningBalance = runningBalance;
        ShiftId = shiftId;
        PaymentMethod = paymentMethod;
        CollectionAttemptId = collectionAttemptId;
    }

    /// <summary>Creates a new CustomerLedgerEntry.</summary>
    public static CustomerLedgerEntry Create(
        CustomerId customerId,
        string reference,
        string description,
        decimal debit,
        decimal credit,
        decimal runningBalance,
        Clovent.Restaurant.Shifts.ShiftId? shiftId = null,
        string? paymentMethod = null,
        DateTimeOffset? date = null,
        Guid? collectionAttemptId = null)
    {
        if (string.IsNullOrWhiteSpace(reference))
            throw new ArgumentException("Reference is required.", nameof(reference));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.", nameof(description));

        return new CustomerLedgerEntry(
            CustomerLedgerEntryId.New(),
            customerId,
            date ?? DateTimeOffset.UtcNow,
            reference.Trim(),
            description.Trim(),
            debit,
            credit,
            runningBalance,
            shiftId,
            paymentMethod?.Trim(),
            collectionAttemptId);
    }
}
