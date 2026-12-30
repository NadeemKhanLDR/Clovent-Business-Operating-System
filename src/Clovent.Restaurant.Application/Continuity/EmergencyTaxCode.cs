namespace Clovent.Restaurant.Application.Continuity;

/// <summary>Continuity journals store the sale-time rate, not the cached catalog tax code.</summary>
public static class EmergencyTaxCode
{
    /// <summary>Returns the same tax identifier for the immediate receipt and its replay.</summary>
    public static string FromRate(decimal ratePercentage) =>
        ratePercentage > 0m ? FormattableString.Invariant($"PK-TAX-{ratePercentage:0.##}") : "PK-EXEMPT";
}
