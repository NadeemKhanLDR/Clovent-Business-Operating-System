using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clovent.Inventory.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRecipesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
            {
                migrationBuilder.Sql("""
                    IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[Inventory].[Recipes]'))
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
                    """);
            }
            else
            {
                migrationBuilder.CreateTable(
                    name: "Recipes",
                    schema: "Inventory",
                    columns: table => new
                    {
                        Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                        ProductVariantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                        RecipeName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                        YieldQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                        YieldUnit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                        Version = table.Column<int>(type: "int", nullable: false),
                        IsActive = table.Column<bool>(type: "bit", nullable: false),
                        PreparationNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                        CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                        UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                        IngredientsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                        ModifiersJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                        VersionsJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                    },
                    constraints: table =>
                    {
                        table.PrimaryKey("PK_Recipes", x => x.Id);
                    });

                migrationBuilder.CreateIndex(
                    name: "IX_Recipes_ProductVariantId",
                    schema: "Inventory",
                    table: "Recipes",
                    column: "ProductVariantId",
                    unique: true);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Recipes",
                schema: "Inventory");
        }
    }
}
