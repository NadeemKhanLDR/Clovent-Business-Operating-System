using System.Text.Json;
using Clovent.Inventory.Recipes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Clovent.Inventory.Infrastructure.Persistence.Configurations;

internal sealed class RecipeConfiguration : IEntityTypeConfiguration<Recipe>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public void Configure(EntityTypeBuilder<Recipe> builder)
    {
        builder.ToTable("Recipes");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id)
            .HasConversion(ValueConverters.RecipeIdConverter)
            .ValueGeneratedNever();

        builder.Property(r => r.ProductVariantId)
            .IsRequired();

        builder.Property(r => r.RecipeName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(r => r.YieldQuantity)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(r => r.YieldUnit)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(r => r.Version)
            .IsRequired();

        builder.Property(r => r.IsActive)
            .IsRequired();

        builder.Property(r => r.PreparationNotes)
            .HasMaxLength(2000);

        builder.Property(r => r.CreatedAtUtc)
            .IsRequired();

        builder.Property(r => r.UpdatedAtUtc)
            .IsRequired();

        var ingredientsConverter = new ValueConverter<List<RecipeIngredient>, string>(
            v => JsonSerializer.Serialize(v, JsonOptions),
            v => string.IsNullOrWhiteSpace(v) ? new List<RecipeIngredient>() : (JsonSerializer.Deserialize<List<RecipeIngredient>>(v, JsonOptions) ?? new List<RecipeIngredient>()));

        var ingredientsComparer = new ValueComparer<List<RecipeIngredient>>(
            (a, b) => JsonSerializer.Serialize(a, JsonOptions) == JsonSerializer.Serialize(b, JsonOptions),
            v => JsonSerializer.Serialize(v, JsonOptions).GetHashCode(),
            v => JsonSerializer.Deserialize<List<RecipeIngredient>>(JsonSerializer.Serialize(v, JsonOptions), JsonOptions) ?? new List<RecipeIngredient>());

        var modifiersConverter = new ValueConverter<List<RecipeModifier>, string>(
            v => JsonSerializer.Serialize(v, JsonOptions),
            v => string.IsNullOrWhiteSpace(v) ? new List<RecipeModifier>() : (JsonSerializer.Deserialize<List<RecipeModifier>>(v, JsonOptions) ?? new List<RecipeModifier>()));

        var modifiersComparer = new ValueComparer<List<RecipeModifier>>(
            (a, b) => JsonSerializer.Serialize(a, JsonOptions) == JsonSerializer.Serialize(b, JsonOptions),
            v => JsonSerializer.Serialize(v, JsonOptions).GetHashCode(),
            v => JsonSerializer.Deserialize<List<RecipeModifier>>(JsonSerializer.Serialize(v, JsonOptions), JsonOptions) ?? new List<RecipeModifier>());

        var versionsConverter = new ValueConverter<List<RecipeVersion>, string>(
            v => JsonSerializer.Serialize(v, JsonOptions),
            v => string.IsNullOrWhiteSpace(v) ? new List<RecipeVersion>() : (JsonSerializer.Deserialize<List<RecipeVersion>>(v, JsonOptions) ?? new List<RecipeVersion>()));

        var versionsComparer = new ValueComparer<List<RecipeVersion>>(
            (a, b) => JsonSerializer.Serialize(a, JsonOptions) == JsonSerializer.Serialize(b, JsonOptions),
            v => JsonSerializer.Serialize(v, JsonOptions).GetHashCode(),
            v => JsonSerializer.Deserialize<List<RecipeVersion>>(JsonSerializer.Serialize(v, JsonOptions), JsonOptions) ?? new List<RecipeVersion>());

        builder.Ignore(r => r.Ingredients);
        builder.Ignore(r => r.Modifiers);
        builder.Ignore(r => r.Versions);
        builder.Ignore(r => r.VersionHistory);
        builder.Ignore(r => r.VersionNumber);

        builder.Property<List<RecipeIngredient>>("_ingredients")
            .HasColumnName("IngredientsJson")
            .HasConversion(ingredientsConverter)
            .Metadata.SetValueComparer(ingredientsComparer);

        builder.Property<List<RecipeModifier>>("_modifiers")
            .HasColumnName("ModifiersJson")
            .HasConversion(modifiersConverter)
            .Metadata.SetValueComparer(modifiersComparer);

        builder.Property<List<RecipeVersion>>("_versions")
            .HasColumnName("VersionsJson")
            .HasConversion(versionsConverter)
            .Metadata.SetValueComparer(versionsComparer);

        builder.HasIndex(r => r.ProductVariantId)
            .IsUnique();
    }
}
