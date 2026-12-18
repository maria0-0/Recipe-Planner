using Capstone.Core.Data;
using Capstone.Core.Models;
using Capstone.Core.ViewModels;
using Capstone.Core.Wiring;

namespace Capstone.Tests;

public class Lab11DatabaseTests
{
    [Fact]
    public void Categories_can_be_managed_assigned_and_filtered_in_the_view_model()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"recipe-categories-{Guid.NewGuid():N}");
        var path = Path.Combine(directory, "recipes.db");
        try
        {
            using (var database = RecipeDatabase.Open(path))
            {
                database.Add(new NoCookRecipe("cake", "Cake"));
                database.Add(new NoCookRecipe("salad", "Salad"));
                var vm = new CatalogueViewModel(database);
                vm.NewCategoryName = "  Dessert  ";
                vm.AddCategoryCommand.Execute(null);
                Assert.Contains("Dessert", vm.Categories);
                vm.NewCategoryName = "Dessert";
                vm.AddCategoryCommand.Execute(null);
                Assert.Contains("Could not add", vm.StatusMessage);
                Assert.Single(database.Groups());

                vm.Selected = vm.Items.Single(item => item.Id == "cake");
                vm.SelectedAssignmentCategory = "Dessert";
                vm.AssignCategoryCommand.Execute(null);
                Assert.Equal("Dessert", vm.SelectedCategory);
                vm.SelectedCategoryFilter = "Dessert";
                Assert.Equal("cake", Assert.Single(vm.Items).Id);
                vm.Filter = "salad";
                Assert.Empty(vm.Items);
                vm.Filter = "";
                vm.DeleteCategoryCommand.Execute(null);
                Assert.Equal("All categories", vm.SelectedCategoryFilter);
                Assert.Equal(2, vm.Items.Count());
                Assert.Null(database.GroupOf("cake"));
                Assert.Empty(database.Groups());
            }

            using var reopened = RecipeDatabase.Open(path);
            Assert.Equal(2, reopened.All().Count);
            Assert.Empty(reopened.Groups());
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Categories_are_unavailable_for_the_in_memory_store()
    {
        var vm = new CatalogueViewModel(new Capstone.Core.RecipeStore());
        Assert.False(vm.CategoriesAvailable);
        Assert.False(vm.AddCategoryCommand.CanExecute(null));
        Assert.False(vm.DeleteCategoryCommand.CanExecute(null));
        Assert.False(vm.AssignCategoryCommand.CanExecute(null));
    }

    [Fact]
    public void Updating_a_recipe_preserves_its_category_and_persists_changes()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"recipe-update-{Guid.NewGuid():N}");
        var path = Path.Combine(directory, "recipes.db");
        try
        {
            using (var database = RecipeDatabase.Open(path))
            {
                var recipe = new NoCookRecipe("salad", "Salad");
                database.Add(recipe);
                database.AddGroup("Lunch");
                database.Assign(recipe.Id, "Lunch");
                recipe.IsFavorite = true;
                database.Update(recipe);
                Assert.Throws<ArgumentException>(() => database.Update(new NoCookRecipe("missing", "Missing")));
            }

            using var reopened = RecipeDatabase.Open(path);
            Assert.True(Assert.IsType<NoCookRecipe>(reopened.FindById("salad")).IsFavorite);
            Assert.Equal("Lunch", reopened.GroupOf("salad"));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Database_backed_view_model_displays_category_and_saves_favorite()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"recipe-view-{Guid.NewGuid():N}");
        var path = Path.Combine(directory, "recipes.db");
        try
        {
            using var database = RecipeDatabase.Open(path);
            database.Add(new NoCookRecipe("cake", "Cake"));
            database.Add(new NoCookRecipe("other", "Other"));
            database.AddGroup("Dessert");
            database.Assign("cake", "Dessert");
            var viewModel = new CatalogueViewModel(database);
            viewModel.Selected = viewModel.Items.Single(item => item.Id == "cake");
            Assert.Equal("Dessert", viewModel.SelectedCategory);
            viewModel.ToggleFavoriteCommand.Execute(null);
            Assert.True(Assert.IsType<NoCookRecipe>(database.FindById("cake")).IsFavorite);
            Assert.Equal("Dessert", database.GroupOf("cake"));
            viewModel.Selected = viewModel.Items.Single(item => item.Id == "other");
            Assert.Null(viewModel.SelectedCategory);
            viewModel.NewRecipeName = "New recipe";
            viewModel.CreateAndAddCommand.Execute(null);
            Assert.Contains(database.All(), item => item.DisplayName == "New recipe");
            Assert.Contains(viewModel.Items, item => item.DisplayName == "New recipe");
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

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