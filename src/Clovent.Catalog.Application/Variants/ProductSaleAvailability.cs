namespace Clovent.Catalog.Application.Variants;

/// <summary>Current sale eligibility, independent of the lifetime of catalog and receipt records.</summary>
public static class ProductSaleAvailability
{
    /// <summary>Allows an available variant only while both it and its parent product are active.</summary>
    public static bool CanSell(string variantStatus, string? productStatus, bool isAvailable) =>
        isAvailable && variantStatus == "Active" && productStatus == "Active";
}
