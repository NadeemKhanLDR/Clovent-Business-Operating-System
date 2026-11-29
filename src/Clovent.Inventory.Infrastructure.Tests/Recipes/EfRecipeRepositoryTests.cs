using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Clovent.Inventory.Infrastructure.Persistence;
using Clovent.Inventory.Infrastructure.Recipes;
using Clovent.Inventory.Infrastructure.Repositories;
using Clovent.Inventory.Recipes;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Clovent.Inventory.Infrastructure.Tests.Recipes;

/// <summary>
/// TASK-37B (P0): Verifies shared database persistence for recipes across terminals and restarts,
/// and safe non-overwriting migration from legacy recipes.json files.
/// </summary>
public sealed class EfRecipeRepositoryTests
{
    [Fact]
    public async Task MultiTerminalVisibility_AndRestartDurability_ShareDatabaseState()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using (var initDb = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlite(connection).Options))
        {
            await initDb.Database.EnsureCreatedAsync();
        }

        var variantId = Guid.NewGuid();
        var ingredientId = Guid.NewGuid();
        var recipe = Recipe.Create(RecipeId.New(), variantId, "Signature Karahi", 2m, "PORTION", "High flame");
        recipe.AddOrUpdateIngredient(ingredientId, "Mutton", 0.5000m, "KG", 10m);
        recipe.AddModifier("Extra Butter", Guid.NewGuid(), "Butter", 0.0500m, "KG");

        // Terminal 1 creates recipe
        await using (var terminal1Db = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlite(connection).Options))
        {
            var term1Repo = new EfRecipeRepository(terminal1Db);
            await term1Repo.AddAsync(recipe);
        }

        // Terminal 2 (separate DbContext, simulating second POS terminal or restart) reads & updates
        await using (var terminal2Db = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlite(connection).Options))
        {
            var term2Repo = new EfRecipeRepository(terminal2Db);
            var loaded = await term2Repo.GetByProductVariantIdAsync(variantId);
            Assert.NotNull(loaded);
            Assert.Equal("Signature Karahi", loaded!.RecipeName);
            Assert.Single(loaded.Ingredients);
            Assert.Single(loaded.Modifiers);

            loaded.UpdateDetails("Special Karahi", 2m, "PORTION", "Updated");
            await term2Repo.UpdateAsync(loaded);
        }

        // Terminal 1 sees Terminal 2's update immediately
        await using (var terminal1ReloadDb = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlite(connection).Options))
        {
            var term1Repo = new EfRecipeRepository(terminal1ReloadDb);
            var reloaded = await term1Repo.GetByIdAsync(recipe.Id);
            Assert.NotNull(reloaded);
            Assert.Equal("Special Karahi", reloaded!.RecipeName);
        }
    }

    [Fact]
    public async Task MigrateFromLegacyJson_ImportsNewRecipes_DoesNotOverwriteExisting_AndArchivesFile()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"cbos-recipe-mig-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var jsonPath = Path.Combine(tempDir, "recipes.json");

        try
        {
            await using var connection = new SqliteConnection("DataSource=:memory:");
            await connection.OpenAsync();

            await using var db = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlite(connection).Options);
            await db.Database.EnsureCreatedAsync();

            var repo = new EfRecipeRepository(db);
            var existingVariantId = Guid.NewGuid();
            var existingRecipe = Recipe.Create(RecipeId.New(), existingVariantId, "DB Authoritative Burger", 1m, "PORTION");
            await repo.AddAsync(existingRecipe);

            var newVariantId = Guid.NewGuid();
            var legacyPayload = new[]
            {
                // Duplicate ProductVariantId -> MUST be skipped without overwriting DB recipe
                new
                {
                    Id = Guid.NewGuid(),
                    ProductVariantId = existingVariantId,
                    RecipeName = "Stale Legacy Burger",
                    YieldQuantity = 1m,
                    YieldUnit = "PORTION",
                    Version = 1,
                    IsActive = true,
                    PreparationNotes = (string?)null,
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    UpdatedAtUtc = DateTimeOffset.UtcNow,
                    Ingredients = Array.Empty<RecipeIngredient>(),
                    Modifiers = Array.Empty<RecipeModifier>(),
                    Versions = Array.Empty<RecipeVersion>()
                },
                // New recipe -> MUST be imported
                new
                {
                    Id = Guid.NewGuid(),
                    ProductVariantId = newVariantId,
                    RecipeName = "Legacy Pasta",
                    YieldQuantity = 1m,
                    YieldUnit = "PORTION",
                    Version = 1,
                    IsActive = true,
                    PreparationNotes = (string?)"Al dente",
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    UpdatedAtUtc = DateTimeOffset.UtcNow,
                    Ingredients = new[] { new RecipeIngredient(Guid.NewGuid(), "Pasta", 0.2000m, "KG", 0m) },
                    Modifiers = Array.Empty<RecipeModifier>(),
                    Versions = Array.Empty<RecipeVersion>()
                }
            };
            await File.WriteAllTextAsync(jsonPath, JsonSerializer.Serialize(legacyPayload));

            var migrator = new LegacyRecipeJsonMigrator(db);
            var importedCount = await migrator.MigrateIfPresentAsync(jsonPath);

            Assert.Equal(1, importedCount);
            Assert.False(File.Exists(jsonPath));
            var archivedFiles = Directory.GetFiles(tempDir, "recipes.json.migrated-*.bak");
            Assert.Single(archivedFiles);

            var dbBurger = await repo.GetByProductVariantIdAsync(existingVariantId);
            Assert.Equal("DB Authoritative Burger", dbBurger!.RecipeName);

            var dbPasta = await repo.GetByProductVariantIdAsync(newVariantId);
            Assert.NotNull(dbPasta);
            Assert.Equal("Legacy Pasta", dbPasta!.RecipeName);
            Assert.Single(dbPasta.Ingredients);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task MigrateFromLegacyJson_WhenImportFails_PreservesSourceJsonWithoutArchiving()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"cbos-recipe-fail-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var jsonPath = Path.Combine(tempDir, "recipes.json");

        try
        {
            await File.WriteAllTextAsync(jsonPath, "{ invalid json");

            await using var connection = new SqliteConnection("DataSource=:memory:");
            await connection.OpenAsync();

            await using var db = new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>().UseSqlite(connection).Options);
            await db.Database.EnsureCreatedAsync();

            var migrator = new LegacyRecipeJsonMigrator(db);
            await Assert.ThrowsAnyAsync<JsonException>(() => migrator.MigrateIfPresentAsync(jsonPath));

            Assert.True(File.Exists(jsonPath));
            Assert.Empty(Directory.GetFiles(tempDir, "recipes.json.migrated-*.bak"));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task DisposableSqlServer_RecipeMigration_AndMultiTerminalVisibility_WithConcurrentLock()
    {
        var dbName = $"CBOS_Disposable_Recipes_{Guid.NewGuid():N}";
        var cs = $"Server=.;Database={dbName};Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True;";
        var masterCs = "Server=.;Database=master;Integrated Security=True;TrustServerCertificate=True;";
        var tempDir = Path.Combine(Path.GetTempPath(), $"cbos-sql-recipe-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var jsonPath1 = Path.Combine(tempDir, "term1-recipes.json");
        var jsonPath2 = Path.Combine(tempDir, "term2-recipes.json");

        try
        {
            var options = new DbContextOptionsBuilder<InventoryDbContext>()
                .UseSqlServer(cs, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "Inventory"))
                .Options;

            await using (var initDb = new InventoryDbContext(options))
            {
                await initDb.Database.MigrateAsync();
            }

            var variantId = Guid.NewGuid();
            var payload = new[]
            {
                new
                {
                    Id = Guid.NewGuid(),
                    ProductVariantId = variantId,
                    RecipeName = "SQL Server Biryani",
                    YieldQuantity = 1m,
                    YieldUnit = "PORTION",
                    Version = 1,
                    IsActive = true,
                    PreparationNotes = (string?)"Slow steam",
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    UpdatedAtUtc = DateTimeOffset.UtcNow,
                    Ingredients = new[] { new RecipeIngredient(Guid.NewGuid(), "Basmati Rice", 0.2500m, "KG", 0m) },
                    Modifiers = Array.Empty<RecipeModifier>(),
                    Versions = Array.Empty<RecipeVersion>()
                }
            };
            var json = JsonSerializer.Serialize(payload);
            await File.WriteAllTextAsync(jsonPath1, json);
            await File.WriteAllTextAsync(jsonPath2, json);

            // Simulate two terminals initializing concurrently with identical legacy recipes.json
            await Task.WhenAll(
                Task.Run(async () =>
                {
                    await using var db1 = new InventoryDbContext(options);
                    await new LegacyRecipeJsonMigrator(db1).MigrateIfPresentAsync(jsonPath1);
                }),
                Task.Run(async () =>
                {
                    await using var db2 = new InventoryDbContext(options);
                    await new LegacyRecipeJsonMigrator(db2).MigrateIfPresentAsync(jsonPath2);
                }));

            await using var verifyDb = new InventoryDbContext(options);
            var repo = new EfRecipeRepository(verifyDb);
            var allRecipes = await repo.GetAllAsync();
            Assert.Single(allRecipes);
            Assert.Equal("SQL Server Biryani", allRecipes[0].RecipeName);
            Assert.Single(allRecipes[0].Ingredients);

            // Terminal 2 creates a new recipe and Terminal 1 immediately reads it
            var term2Variant = Guid.NewGuid();
            await using (var t2Db = new InventoryDbContext(options))
            {
                var t2Repo = new EfRecipeRepository(t2Db);
                await t2Repo.AddAsync(Recipe.Create(RecipeId.New(), term2Variant, "SQL Server Karahi", 1m, "PORTION"));
            }

            await using (var t1Db = new InventoryDbContext(options))
            {
                var t1Repo = new EfRecipeRepository(t1Db);
                var fetched = await t1Repo.GetByProductVariantIdAsync(term2Variant);
                Assert.NotNull(fetched);
                Assert.Equal("SQL Server Karahi", fetched!.RecipeName);
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }

            try
            {
                await using var conn = new SqlConnection(masterCs);
                await conn.OpenAsync();
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = $"IF DB_ID('{dbName}') IS NOT NULL BEGIN ALTER DATABASE [{dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{dbName}]; END";
                await cmd.ExecuteNonQueryAsync();
            }
            catch
            {
                // Best-effort cleanup
            }
        }
    }
}
