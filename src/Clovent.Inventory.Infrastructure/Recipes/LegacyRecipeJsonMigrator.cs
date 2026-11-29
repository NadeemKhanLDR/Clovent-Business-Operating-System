using System.Data;
using System.Text.Json;
using Clovent.Inventory.Infrastructure.Persistence;
using Clovent.Inventory.Recipes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Clovent.Inventory.Infrastructure.Recipes;

/// <summary>
/// Safely imports legacy terminal-local <c>%ProgramData%\Clovent\Recipes\recipes.json</c>
/// entries into <c>[Inventory].[Recipes]</c> without overwriting existing database records,
/// using a SQL Server application lock when available so concurrent terminal initialization
/// cannot duplicate imports, and archiving the JSON file only after commit succeeds.
/// </summary>
public sealed class LegacyRecipeJsonMigrator(
    InventoryDbContext dbContext,
    ILogger<LegacyRecipeJsonMigrator>? logger = null)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed record LegacyRecipeDto(
        Guid Id,
        Guid ProductVariantId,
        string RecipeName,
        decimal YieldQuantity,
        string YieldUnit,
        int Version,
        bool IsActive,
        string? PreparationNotes,
        DateTimeOffset CreatedAtUtc,
        DateTimeOffset UpdatedAtUtc,
        List<RecipeIngredient> Ingredients,
        List<RecipeModifier> Modifiers,
        List<RecipeVersion> Versions);

    /// <summary>Default legacy recipe JSON path.</summary>
    public static string DefaultJsonPath
    {
        get
        {
            var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            var baseDir = !string.IsNullOrWhiteSpace(programData)
                ? Path.Combine(programData, "Clovent", "Recipes")
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "Recipes");
            return Path.Combine(baseDir, "recipes.json");
        }
    }

    /// <summary>
    /// Imports any non-conflicting legacy JSON recipes into <see cref="InventoryDbContext.Recipes"/>
    /// and archives the source JSON file upon successful persistence.
    /// </summary>
    public async Task<int> MigrateIfPresentAsync(string? overridePath = null, CancellationToken cancellationToken = default)
    {
        var path = string.IsNullOrWhiteSpace(overridePath) ? DefaultJsonPath : overridePath;
        if (!File.Exists(path))
        {
            return 0;
        }

        if (dbContext.Database.IsSqlServer())
        {
            await using var tx = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken).ConfigureAwait(false);
            await dbContext.Database.ExecuteSqlRawAsync(
                "EXEC sp_getapplock @Resource = N'Clovent:LegacyRecipeJsonMigration', @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 15000;",
                cancellationToken).ConfigureAwait(false);

            var imported = await ImportCoreAsync(path, cancellationToken).ConfigureAwait(false);
            await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
            ArchiveSourceFile(path);
            return imported;
        }

        var count = await ImportCoreAsync(path, cancellationToken).ConfigureAwait(false);
        ArchiveSourceFile(path);
        return count;
    }

    private async Task<int> ImportCoreAsync(string path, CancellationToken cancellationToken)
    {
        var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(json))
        {
            return 0;
        }

        var records = JsonSerializer.Deserialize<List<LegacyRecipeDto>>(json, JsonOptions);
        if (records is null || records.Count == 0)
        {
            return 0;
        }

        var existingIds = (await dbContext.Recipes.AsNoTracking().Select(r => r.Id).ToListAsync(cancellationToken).ConfigureAwait(false))
            .Select(id => id.Value)
            .ToHashSet();
        var existingVariantIds = (await dbContext.Recipes.AsNoTracking().Where(r => r.IsActive).Select(r => r.ProductVariantId).ToListAsync(cancellationToken).ConfigureAwait(false))
            .ToHashSet();

        var imported = 0;
        foreach (var r in records)
        {
            if (r.Id == Guid.Empty || r.ProductVariantId == Guid.Empty || string.IsNullOrWhiteSpace(r.RecipeName))
            {
                continue;
            }

            if (existingIds.Contains(r.Id) || (r.IsActive && existingVariantIds.Contains(r.ProductVariantId)))
            {
                logger?.LogWarning(
                    "Skipped legacy recipe '{RecipeName}' ({RecipeId}) for variant {ProductVariantId} because a database recipe already exists.",
                    r.RecipeName, r.Id, r.ProductVariantId);
                continue;
            }

            var recipe = new Recipe(
                new RecipeId(r.Id),
                r.ProductVariantId,
                r.RecipeName,
                r.YieldQuantity > 0m ? r.YieldQuantity : 1m,
                r.YieldUnit,
                r.Version,
                r.IsActive,
                r.PreparationNotes,
                r.CreatedAtUtc,
                r.UpdatedAtUtc,
                r.Ingredients,
                r.Modifiers,
                r.Versions);

            await dbContext.Recipes.AddAsync(recipe, cancellationToken).ConfigureAwait(false);
            existingIds.Add(r.Id);
            if (r.IsActive)
            {
                existingVariantIds.Add(r.ProductVariantId);
            }

            imported++;
        }

        if (imported > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return imported;
    }

    private void ArchiveSourceFile(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        var archivePath = $"{path}.migrated-{DateTime.UtcNow:yyyyMMddHHmmss}.bak";
        File.Move(path, archivePath, overwrite: true);
        logger?.LogInformation("Archived migrated legacy recipe file '{SourcePath}' to '{ArchivePath}'.", path, archivePath);
    }
}
