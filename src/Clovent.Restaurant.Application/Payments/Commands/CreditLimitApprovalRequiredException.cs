namespace Clovent.Restaurant.Application.Payments.Commands;

/// <summary>Rejects a credit payment before posting and describes the current exposure.</summary>
public sealed class CreditLimitApprovalRequiredException(
    Guid customerId,
    string customerName,
    decimal outstanding,
    decimal creditLimit,
    decimal amount)
    : InvalidOperationException(
        $"Credit limit exceeded. The resulting balance of {outstanding + amount:N2} exceeds the credit limit of {creditLimit:N2}. Ask an authorized manager to approve the credit sale.")
{
    /// <summary>Customer whose credit exposure was evaluated.</summary>
    public Guid CustomerId { get; } = customerId;
    /// <summary>Customer label for the approval prompt.</summary>
    public string CustomerName { get; } = customerName;
    /// <summary>Authoritative balance immediately before the proposed payment.</summary>
    public decimal Outstanding { get; } = outstanding;
    /// <summary>Authoritative credit limit at evaluation.</summary>
    public decimal CreditLimit { get; } = creditLimit;
}
