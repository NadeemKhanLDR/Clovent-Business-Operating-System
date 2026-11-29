using Clovent.Platform.Bootstrap;
using Clovent.Platform.Configuration;
using Microsoft.EntityFrameworkCore;

namespace Clovent.Inventory.Infrastructure.Persistence;

/// <summary>Applies pending EF Core migrations for <see cref="InventoryDbContext"/> at startup.</summary>
public sealed class InventoryPersistenceInitializer(InventoryDbContext dbContext) : IPersistenceInitializer
{
    /// <inheritdoc/>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);

        if (dbContext.Database.IsSqlServer())
        {
            const string schemaSql = """
                IF EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Inventory].[InventoryTransactions]'))
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM sys.indexes
                        WHERE name = N'IX_InventoryTransactions_Reference_Deduplication'
                        AND object_id = OBJECT_ID(N'[Inventory].[InventoryTransactions]')
                    )
                    BEGIN
                        CREATE UNIQUE INDEX [IX_InventoryTransactions_Reference_Deduplication]
                        ON [Inventory].[InventoryTransactions] ([ReferenceType], [ReferenceId], [WarehouseId], [ProductVariantId])
                        WHERE [ReferenceType] IS NOT NULL AND [ReferenceId] IS NOT NULL;
                    END
                END

                IF OBJECT_ID(N'[Inventory].[Recipes]', N'U') IS NULL
                BEGIN
                    CREATE TABLE [Inventory].[Recipes] (
                        [Id] uniqueidentifier NOT NULL,
                        [ProductVariantId] uniqueidentifier NOT NULL,
                        [RecipeName] nvarchar(200) NOT NULL,
                        [YieldQuantity] decimal(18,4) NOT NULL,
                        [YieldUnit] nvarchar(50) NOT NULL,
                        [Version] int NOT NULL,
                        [IsActive] bit NOT NULL,
                        [PreparationNotes] nvarchar(2000) NULL,
                        [CreatedAtUtc] datetimeoffset NOT NULL,
                        [UpdatedAtUtc] datetimeoffset NOT NULL,
                        [IngredientsJson] nvarchar(max) NOT NULL,
                        [ModifiersJson] nvarchar(max) NOT NULL,
                        [VersionsJson] nvarchar(max) NOT NULL,
                        CONSTRAINT [PK_Recipes] PRIMARY KEY ([Id])
                    );
                    CREATE UNIQUE INDEX [IX_Recipes_ProductVariantId] ON [Inventory].[Recipes] ([ProductVariantId]);
                END
                """;
            await dbContext.Database.ExecuteSqlRawAsync(schemaSql, cancellationToken);
        }

        if (!CbosInstanceScope.Current.IsQaMode)
        {
            var migrator = new Recipes.LegacyRecipeJsonMigrator(dbContext);
            await migrator.MigrateIfPresentAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        }
    }
}
