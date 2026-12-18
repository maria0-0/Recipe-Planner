using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Capstone.Core;
using Capstone.Core.Data;
using Capstone.Core.Models;
using Capstone.Core.Storage;
using Capstone.Core.ViewModels;
using Capstone.Core.Wiring;
using SharpQuest.Contracts;

namespace Capstone.Ui;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var wiring = new Lab09Wiring();
            var databasePath = FindDatabasePath();
            IItemStore store = databasePath is null ? wiring.CreateStore() : RecipeDatabase.Open(databasePath);

            if (databasePath is null) LoadJsonRecipes(store);

            var vm = (CatalogueViewModel)wiring.CreateViewModel(store);
            if (databasePath is null)
                vm.StatusMessage = "SQLite database not found; showing local JSON recipes without categories.";

            if (File.Exists(RecipeFile.DefaultWeeklyPlanPath))
            {
                try
                {
                    var json = File.ReadAllText(RecipeFile.DefaultWeeklyPlanPath);
                    var dtos = JsonSerializer.Deserialize<List<ScheduledMealDto>>(json, RecipeMapper.JsonOptions);
                    if (dtos != null && dtos.Count > 0)
                    {
                        vm.LoadScheduledMeals(dtos);
                    }
                }
                catch { }
            }
            else
            {
                var recipes = store.All().OfType<Recipe>().Take(2).ToList();
                if (recipes.Count > 0)
                {
                    var nextMonday = CatalogueViewModel.GetStartOfWeek(DateTime.Today).AddDays(7);
                    vm.AllScheduledMeals.Add(new ScheduledMealPlanItem { Recipe = recipes[0], Date = nextMonday });
                    if (recipes.Count > 1)
                    {
                        vm.AllScheduledMeals.Add(new ScheduledMealPlanItem { Recipe = recipes[1], Date = nextMonday.AddDays(2) });
                    }
                    vm.RefreshWeekDays();
                    _ = vm.SaveScheduledMealsAsync();
                }
            }

            if (File.Exists(RecipeFile.DefaultFridgePath))
            {
                try
                {
                    var json = File.ReadAllText(RecipeFile.DefaultFridgePath);
                    var items = JsonSerializer.Deserialize<List<string>>(json, RecipeMapper.JsonOptions);
                    if (items != null && items.Count > 0)
                    {
                        vm.FridgeItems.Clear();
                        foreach (var f in items)
                        {
                            vm.FridgeItems.Add(f);
                        }
                        vm.UpdateFridgeMatches();
                    }
                }
                catch { }
            }

            if (File.Exists(RecipeFile.DefaultHistoryPath))
            {
                try
                {
                    var json = File.ReadAllText(RecipeFile.DefaultHistoryPath);
                    var history = JsonSerializer.Deserialize<List<CookingHistoryEntry>>(json, RecipeMapper.JsonOptions);
                    if (history != null && history.Count > 0)
                    {
                        vm.CookingHistory.Clear();
                        foreach (var h in history)
                        {
                            vm.CookingHistory.Add(h);
                        }
                    }
                }
                catch { }
            }

            if (store.All().FirstOrDefault() is IItem first)
            {
                vm.Selected = first;
            }

            desktop.MainWindow = new MainWindow
            {
                DataContext = vm
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void LoadJsonRecipes(IItemStore store)
    {
        var recipesPath = RecipeFile.DefaultPath;
        if (!File.Exists(recipesPath))
        {
            var candidate = Path.Combine(Directory.GetCurrentDirectory(), "src", "Capstone.Ui", "recipes.json");
            if (File.Exists(candidate)) recipesPath = candidate;
            else if (File.Exists("recipes.json")) recipesPath = "recipes.json";
        }

        if (File.Exists(recipesPath))
        {
            try
            {
                var json = File.ReadAllText(recipesPath);
                var dtos = JsonSerializer.Deserialize<List<RecipeDto>>(json, RecipeMapper.JsonOptions);
                if (dtos != null)
                {
                    foreach (var dto in dtos)
                    {
                        if (RecipeMapper.ToItem(dto) is { } item)
                        {
                            store.Add(item);
                        }
                    }
                }
            }
            catch
            {
                SeedDefaultRecipes(store);
            }
        }

        if (!store.All().Any())
        {
            SeedDefaultRecipes(store);
            try
            {
                var dtos = store.All().Select(RecipeMapper.ToDto).ToList();
                File.WriteAllText(RecipeFile.DefaultPath, JsonSerializer.Serialize(dtos, RecipeMapper.JsonOptions));
            }
            catch { }
        }
    }

    private static string? FindDatabasePath()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
            {
                var candidate = Path.Combine(directory.FullName, "src", "Capstone.Api", "data", "recipes.db");
                if (File.Exists(candidate)) return candidate;
            }
        }

        return null;
    }

    private static void SeedDefaultRecipes(IItemStore store)
    {
        store.Add(new StovetopRecipe(
            "r-1", "Spaghetti Carbonara",
            cuisine: "Italian",
            totalTimeMinutes: 25,
            servings: 4,
            estimatedCost: 18.5m,
            nutrition: new NutritionInfo(650, ProteinGrams: 28m, CarbsGrams: 75m, FatGrams: 24m),
            dietTags: Diet.None,
            photoPath: "carbonara.jpg",
            ingredients: [
                new("Pasta", 400, Unit.Gram),
                new("Bacon", 150, Unit.Gram),
                new("Eggs", 4, Unit.Piece),
                new("Cheese", 60, Unit.Gram)
            ],
            steps: [
                "Cook pasta in salted boiling water until al dente.",
                "Crisp the bacon in a skillet over medium heat.",
                "Whisk eggs with grated cheese and freshly cracked black pepper.",
                "Toss drained pasta with bacon, remove from heat, and stir in egg-cheese mixture until creamy."
            ]));

        store.Add(new BakedRecipe(
            "r-2", "Apple Crumble",
            ovenTemperature: 180,
            cuisine: "British",
            totalTimeMinutes: 45,
            servings: 6,
            estimatedCost: 14.0m,
            nutrition: new NutritionInfo(420, ProteinGrams: 6m, CarbsGrams: 62m, FatGrams: 16m),
            dietTags: Diet.Vegetarian,
            photoPath: "apple-crumble.jpg",
            ingredients: [
                new("Apples", 4, Unit.Piece),
                new("Flour", 200, Unit.Gram),
                new("Butter", 100, Unit.Gram),
                new("Sugar", 100, Unit.Gram)
            ],
            steps: [
                "Preheat oven to 180°C.",
                "Peel, core, and slice apples, placing them in a baking dish with a pinch of cinnamon.",
                "Rub butter into flour and sugar with your fingertips until crumbly.",
                "Scatter crumble evenly over apples and bake for 40-45 minutes until golden and bubbling."
            ]));

        store.Add(new NoCookRecipe(
            "r-3", "Greek Salad",
            requiresChilling: true,
            cuisine: "Greek",
            totalTimeMinutes: 15,
            servings: 4,
            estimatedCost: 12.0m,
            nutrition: new NutritionInfo(280, ProteinGrams: 11m, CarbsGrams: 14m, FatGrams: 20m),
            dietTags: Diet.Vegetarian | Diet.GlutenFree,
            photoPath: "greek-salad.jpg",
            ingredients: [
                new("Tomatoes", 3, Unit.Piece),
                new("Cucumber", 1, Unit.Piece),
                new("Cheese", 200, Unit.Gram)
            ],
            steps: [
                "Cut fresh tomatoes and cucumber into bite-sized chunks.",
                "Combine in a shallow bowl, top with a block of feta cheese and olives.",
                "Drizzle generously with olive oil and sprinkle dried oregano."
            ]));

        store.Add(new StovetopRecipe(
            "r-4", "Banana Pancakes",
            cuisine: "American",
            totalTimeMinutes: 20,
            servings: 2,
            estimatedCost: 8.5m,
            nutrition: new NutritionInfo(350, ProteinGrams: 12m, CarbsGrams: 55m, FatGrams: 8m),
            dietTags: Diet.Vegetarian,
            photoPath: "banana-pancakes.jpg",
            ingredients: [
                new("Banana", 2, Unit.Piece),
                new("Eggs", 2, Unit.Piece),
                new("Flour", 120, Unit.Gram),
                new("Milk", 100, Unit.Milliliter)
            ],
            steps: [
                "Mash ripe bananas in a bowl until smooth.",
                "Whisk in eggs, flour, and milk until a smooth batter forms.",
                "Ladle batter onto a greased skillet on medium heat; cook 2 minutes per side until fluffy."
            ]));
    }
}
