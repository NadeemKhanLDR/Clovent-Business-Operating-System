namespace Clovent.Restaurant.Application.OrderLines.Commands;

/// <summary>Validates a new sale and returns the dated selling price if set.</summary>
public interface IMenuQuote
{
    /// <summary>Throws for unpublished or sold-out portions.</summary>
    decimal? Check(Guid product, Guid variant);

    /// <summary>Quantity increases must remain eligible at the original sale price.</summary>
    void ValidateIncrease(Guid variant,decimal price);
}
