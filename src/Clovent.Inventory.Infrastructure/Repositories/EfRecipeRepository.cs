using Clovent.Inventory.Infrastructure.Persistence;
using Clovent.Inventory.Recipes;
using Microsoft.EntityFrameworkCore;

namespace Clovent.Inventory.Infrastructure.Repositories;

/// <summary>
/// Authoritative EF Core implementation of <see cref="IRecipeRepository"/> backed by
/// <see cref="InventoryDbContext"/>, ensuring all POS terminals sharing the restaurant database
/// see consistent recipes that survive restarts and database backup/restore.
/// </summary>
public sealed class EfRecipeRepository(InventoryDbContext dbContext) : IRecipeRepository
{
    /// <inheritdoc/>
    public Task<Recipe?> GetByIdAsync(RecipeId id, CancellationToken cancellationToken = default) =>
        dbContext.Recipes
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    /// <inheritdoc/>
    public Task<Recipe?> GetByProductVariantIdAsync(Guid productVariantId, CancellationToken cancellationToken = default) =>
        dbContext.Recipes
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.ProductVariantId == productVariantId && r.IsActive, cancellationToken);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Recipe>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Recipes
            .AsNoTracking()
            .OrderBy(r => r.RecipeName)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    /// <inheritdoc/>
    public async Task AddAsync(Recipe recipe, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        await dbContext.Recipes.AddAsync(recipe, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task UpdateAsync(Recipe recipe, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        if (dbContext.Entry(recipe).State == EntityState.Detached)
        {
            dbContext.Recipes.Update(recipe);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task DeleteAsync(RecipeId id, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Recipes
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            .ConfigureAwait(false);
        if (existing is not null)
        {
            dbContext.Recipes.Remove(existing);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
