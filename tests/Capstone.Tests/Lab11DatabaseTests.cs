using Capstone.Core.Models;
using Capstone.Core.Wiring;

namespace Capstone.Tests;

public class Lab11DatabaseTests
{
    [Fact]
    public void Recipe_fields_and_category_survive_reopening()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"recipe-lab11-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "recipes.db");
        var recipe = new BakedRecipe(
            "baked-1",
            "Apple Crumble",
            ovenTemperature: 190,
            cuisine: "British",
            totalTimeMinutes: 55,
            servings: 6,
            ingredients: [new IngredientLine("Apples", 3, Unit.Piece), new IngredientLine("Flour", 200, Unit.Gram)],
            steps: ["Prepare fruit", "Bake"],
            rating: 5,
            difficulty: DifficultyLevel.Easy,
            prepTimeMinutes: 15,
            cookTimeMinutes: 40,
            nutrition: new NutritionInfo(320, 4.5m, 52m, 11m),
            dietTags: Diet.Vegetarian,
            estimatedCost: 8.25m,
            isFavorite: true,
            photoPath: "crumble.jpg",
            sourceUrl: "https://example.test/crumble");

        try
        {
            using (var database = new Lab11Wiring().Open(path))
            {
                database.AddGroup("Dessert");
                database.Add(recipe);
                database.Assign(recipe.Id, "Dessert");
            }

            using var reopened = new Lab11Wiring().Open(path);
            var stored = Assert.IsType<BakedRecipe>(reopened.FindById(recipe.Id));
            Assert.Equal("Dessert", reopened.GroupOf(recipe.Id));
            Assert.Equal(recipe.DisplayName, stored.DisplayName);
            Assert.Equal(recipe.Cuisine, stored.Cuisine);
            Assert.Equal(recipe.TotalTimeMinutes, stored.TotalTimeMinutes);
            Assert.Equal(recipe.Servings, stored.Servings);
            Assert.Equal(recipe.Ingredients, stored.Ingredients);
            Assert.Equal(recipe.Steps, stored.Steps);
            Assert.Equal(recipe.Rating, stored.Rating);
            Assert.Equal(recipe.Difficulty, stored.Difficulty);
            Assert.Equal(recipe.PrepTimeMinutes, stored.PrepTimeMinutes);
            Assert.Equal(recipe.CookTimeMinutes, stored.CookTimeMinutes);
            Assert.Equal(recipe.Nutrition, stored.Nutrition);
            Assert.Equal(recipe.DietTags, stored.DietTags);
            Assert.Equal(recipe.EstimatedCost, stored.EstimatedCost);
            Assert.Equal(recipe.IsFavorite, stored.IsFavorite);
            Assert.Equal(recipe.PhotoPath, stored.PhotoPath);
            Assert.Equal(recipe.SourceUrl, stored.SourceUrl);
            Assert.Equal(recipe.OvenTemperature, stored.OvenTemperature);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Removing_a_category_keeps_its_recipes_ungrouped()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"recipe-lab11-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "recipes.db");

        try
        {
            using (var database = new Lab11Wiring().Open(path))
            {
                var recipe = new StovetopRecipe("stovetop-1", "Pasta");
                database.Add(recipe);
                database.AddGroup("Dinner");
                database.Assign(recipe.Id, "Dinner");
                Assert.True(database.RemoveGroup("Dinner"));
            }

            using var reopened = new Lab11Wiring().Open(path);
            Assert.Equal(1, reopened.Count);
            Assert.Null(reopened.GroupOf("stovetop-1"));
            Assert.Empty(reopened.Groups());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}