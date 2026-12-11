using Microsoft.EntityFrameworkCore;

namespace Capstone.Core.Data;

public sealed class CapstoneDb(DbContextOptions<CapstoneDb> options) : DbContext(options)
{
    public DbSet<RecipeRow> Recipes => Set<RecipeRow>();
    public DbSet<CategoryRow> Categories => Set<CategoryRow>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<RecipeRow>(recipe =>
        {
            recipe.ToTable("Recipes");
            recipe.HasKey(row => row.Position);
            recipe.HasIndex(row => row.Id).IsUnique();
            recipe.Property(row => row.Id).IsRequired();
            recipe.Property(row => row.DisplayName).IsRequired();
            recipe.Property(row => row.Kind).IsRequired();
            recipe.Property(row => row.Cuisine).IsRequired();
            recipe.Property(row => row.IngredientsJson).IsRequired();
            recipe.Property(row => row.StepsJson).IsRequired();
            recipe.HasOne(row => row.Category)
                .WithMany(category => category.Recipes)
                .HasForeignKey(row => row.CategoryPosition)
                .OnDelete(DeleteBehavior.SetNull);
        });

        model.Entity<CategoryRow>(category =>
        {
            category.ToTable("Categories");
            category.HasKey(row => row.Position);
            category.HasIndex(row => row.Name).IsUnique();
            category.Property(row => row.Name).IsRequired();
        });
    }
}