namespace Clovent.Restaurant.Application.Customers.Commands;

/// <summary>Recognizes tenders that may receive money against a customer balance.</summary>
public static class CustomerCollectionTender
{
    private static readonly HashSet<string> LedgerOnlyMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "On Account", "Customer Account", "Credit", "Customer Credit", "Customer Advance", "Advance", "Refund Credit"
    };

    /// <summary>Returns whether the tender represents money received.</summary>
    public static bool IsReceivable(string method) => !string.IsNullOrWhiteSpace(method) && !LedgerOnlyMethods.Contains(method.Trim());
}
