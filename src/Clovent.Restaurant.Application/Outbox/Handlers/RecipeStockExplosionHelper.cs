using Clovent.Inventory.Recipes;

namespace Clovent.Restaurant.Application.Outbox.Handlers;

/// <summary>
/// Shared recipe ingredient &amp; modifier explosion helper used identically by both
/// <see cref="InventoryPostingOutboxHandler"/> and the inline fallback paths in
/// <c>CompleteOrderCommandHandler</c> and <c>ProcessRefundCommandHandler</c>.
/// </summary>
internal static class RecipeStockExplosionHelper
{
    internal sealed record ExplodedMovement(Guid ProductVariantId, decimal Quantity, string Note);

    internal static async Task<IReadOnlyList<ExplodedMovement>> ExplodeAsync(
        IEnumerable<(Guid ProductVariantId, decimal Quantity, string? Notes)> items,
        IRecipeRepository? recipeRepository,
        string baseReferenceLabel,
        bool isRestock,
        CancellationToken cancellationToken)
    {
        var exploded = new List<ExplodedMovement>();

        foreach (var item in items)
        {
            Recipe? recipe = null;
            if (recipeRepository != null)
            {
                recipe = await recipeRepository.GetByProductVariantIdAsync(item.ProductVariantId, cancellationToken).ConfigureAwait(false);
            }

            if (recipe != null && recipe.IsActive && recipe.Ingredients.Count > 0)
            {
                foreach (var ing in recipe.Ingredients)
                {
                    decimal qty = recipe.YieldQuantity > 0m
                        ? Math.Round((ing.GrossQuantityRequired * item.Quantity) / recipe.YieldQuantity, 4, MidpointRounding.AwayFromZero)
                        : Math.Round(ing.GrossQuantityRequired * item.Quantity, 4, MidpointRounding.AwayFromZero);

                    var note = isRestock
                        ? $"Restock from {baseReferenceLabel} ({recipe.RecipeName} - {ing.IngredientName})"
                        : $"{baseReferenceLabel} - Recipe: {recipe.RecipeName} ({ing.IngredientName})";

                    exploded.Add(new ExplodedMovement(ing.IngredientVariantId, qty, note));
                }

                if (!string.IsNullOrWhiteSpace(item.Notes) && recipe.Modifiers.Count > 0)
                {
                    foreach (var mod in recipe.Modifiers)
                    {
                        if (item.Notes.Contains(mod.ModifierName, StringComparison.OrdinalIgnoreCase) ||
                            item.Notes.Contains(mod.IngredientVariantId.ToString(), StringComparison.OrdinalIgnoreCase))
                        {
                            decimal modQty = Math.Round(mod.GrossQuantityRequired * item.Quantity, 4, MidpointRounding.AwayFromZero);
                            var modNote = isRestock
                                ? $"Restock from {baseReferenceLabel} ({mod.ModifierName})"
                                : $"{baseReferenceLabel} - Modifier: {mod.ModifierName}";

                            exploded.Add(new ExplodedMovement(mod.IngredientVariantId, modQty, modNote));
                        }
                    }
                }
            }
            else
            {
                var directNote = isRestock ? $"Restock from {baseReferenceLabel}" : baseReferenceLabel;
                exploded.Add(new ExplodedMovement(item.ProductVariantId, item.Quantity, directNote));
            }
        }

        return exploded
            .GroupBy(i => i.ProductVariantId)
            .Select(g => new ExplodedMovement(
                g.Key,
                g.Sum(i => i.Quantity),
                string.Join("; ", g.Select(i => i.Note).Distinct())))
            .ToList();
    }
}
