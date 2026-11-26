using System.ComponentModel;
using Capstone.Core;
using Capstone.Core.Models;
using Capstone.Core.ViewModels;
using Xunit;

namespace Capstone.Tests;

public class CatalogueViewModelTests
{
    [Fact]
    public void RelayCommand_obeys_CanExecute_and_executes_action()
    {
        var executed = false;
        var canRun = false;
        var command = new RelayCommand(_ => executed = true, _ => canRun);

        Assert.False(command.CanExecute(null));
        command.Execute(null);
        Assert.False(executed);

        var eventFired = false;
        command.CanExecuteChanged += (_, _) => eventFired = true;

        canRun = true;
        command.RaiseCanExecuteChanged();

        Assert.True(eventFired);
        Assert.True(command.CanExecute(null));
        command.Execute(null);
        Assert.True(executed);
    }

    [Fact]
    public void ViewModel_initializes_with_store_items_and_retains_collection_reference()
    {
        var store = new RecipeStore();
        var r1 = new StovetopRecipe("r-1", "Spaghetti Bolognese", cuisine: "Italian");
        var r2 = new BakedRecipe("r-2", "Apple Pie", cuisine: "American");
        store.Add(r1);
        store.Add(r2);

        var vm = new CatalogueViewModel(store);

        Assert.Equal(2, vm.Count);
        var initialReference = vm.Items;

        vm.Filter = "apple";
        Assert.Equal(1, vm.Count);
        Assert.Same(initialReference, vm.Items); 

        vm.Filter = "";
        Assert.Equal(2, vm.Count);
        Assert.Same(initialReference, vm.Items);
    }

    [Fact]
    public void ViewModel_announces_property_changes_correctly()
    {
        var store = new RecipeStore();
        var recipe = new StovetopRecipe("r-1", "Risotto");
        store.Add(recipe);

        var vm = new CatalogueViewModel(store);
        var notifiedProps = new List<string>();
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != null) notifiedProps.Add(e.PropertyName);
        };

        vm.Filter = "ris";
        Assert.Contains(nameof(vm.Filter), notifiedProps);

        notifiedProps.Clear();
        vm.Selected = recipe;

        Assert.Contains(nameof(vm.Selected), notifiedProps);
        Assert.Contains(nameof(vm.Details), notifiedProps);
        Assert.Contains(nameof(vm.SelectedRecipe), notifiedProps);
    }

    [Fact]
    public void ViewModel_RemoveCommand_is_enabled_only_when_selected()
    {
        var store = new RecipeStore();
        var recipe = new StovetopRecipe("r-1", "Soup");
        store.Add(recipe);

        var vm = new CatalogueViewModel(store);

        Assert.False(vm.RemoveCommand.CanExecute(null));

        vm.Selected = recipe;
        Assert.True(vm.RemoveCommand.CanExecute(null));

        vm.RemoveCommand.Execute(null);
        Assert.Equal(0, vm.Count);
        Assert.Null(vm.Selected);
        Assert.False(vm.RemoveCommand.CanExecute(null));
        Assert.Equal("No recipe selected.", vm.Details);
    }

    [Fact]
    public void Store_event_ItemAdded_updates_ViewModel_automatically()
    {
        var store = new RecipeStore();
        var vm = new CatalogueViewModel(store);

        Assert.Equal(0, vm.Count);

        var newRecipe = new BakedRecipe("r-10", "Brownies");
        store.Add(newRecipe); 

        Assert.Equal(1, vm.Count);
        Assert.Contains(vm.Items, item => item.DisplayName == "Brownies");
    }

    [Fact]
    public void RecipeCreation_creates_and_adds_recipe_to_store_and_viewmodel()
    {
        var store = new RecipeStore();
        var vm = new CatalogueViewModel(store);

        vm.NewRecipeName = "Guacamole";
        vm.NewRecipeCuisine = "Mexican";
        vm.NewRecipeTime = 10;
        vm.NewRecipeKindIndex = 2; 
        vm.NewRecipeIngredients = "Avocado: 2 pcs, Lime: 1 pcs, Salt: 1 tsp";

        Assert.True(vm.CreateAndAddCommand.CanExecute(null));
        vm.CreateAndAddCommand.Execute(null);

        Assert.Equal(1, vm.Count);
        var created = vm.Items.First() as Recipe;
        Assert.NotNull(created);
        Assert.Equal("Guacamole", created.DisplayName);
        Assert.Equal("Mexican", created.Cuisine);
        Assert.IsType<NoCookRecipe>(created);
    }

    [Fact]
    public void MealPlan_AddToMealPlan_adds_to_planned_meals_and_generates_shopping_list()
    {
        var store = new RecipeStore();
        var recipe = new StovetopRecipe("r-1", "Omelette",
            ingredients: [new IngredientLine("Eggs", 3, Unit.Piece), new IngredientLine("Butter", 10, Unit.Gram)]);
        store.Add(recipe);

        var vm = new CatalogueViewModel(store);
        vm.Selected = recipe;

        Assert.True(vm.AddToMealPlanCommand.CanExecute(null));
        vm.AddToMealPlanCommand.Execute(null);

        Assert.Single(vm.PlannedMeals);
        Assert.Equal("Omelette", vm.PlannedMeals[0].DisplayName);
        Assert.NotEmpty(vm.ShoppingItems);
        Assert.Contains(vm.ShoppingItems, item => item.Name == "Eggs");
    }

    [Fact]
    public void Fridge_management_updates_matching_recipes()
    {
        var store = new RecipeStore();
        var recipe = new StovetopRecipe("r-1", "Scrambled Eggs",
            ingredients: [new IngredientLine("Eggs", 2, Unit.Piece)]);
        store.Add(recipe);

        var vm = new CatalogueViewModel(store);
        vm.FridgeItems.Clear();
        Assert.Empty(vm.FridgeItems);

        vm.AddFridgeItemCommand.Execute("Eggs");

        Assert.Contains("Eggs", vm.FridgeItems);
        Assert.Contains(vm.ReadyToCookMatches, m => m.Recipe.DisplayName == "Scrambled Eggs");
    }

    [Fact]
    public void CookingHistory_logs_cooked_recipe_and_resets_notes()
    {
        var store = new RecipeStore();
        var recipe = new BakedRecipe("r-1", "Chocolate Cake");
        store.Add(recipe);

        var vm = new CatalogueViewModel(store);
        vm.Selected = recipe;
        vm.CookingNotes = "Turned out delicious!";

        Assert.True(vm.MarkAsCookedCommand.CanExecute(null));
        vm.MarkAsCookedCommand.Execute(null);

        Assert.Single(vm.CookingHistory);
        Assert.Equal("Chocolate Cake", vm.CookingHistory[0].RecipeName);
        Assert.Equal("Turned out delicious!", vm.CookingHistory[0].Notes);
        Assert.Equal("", vm.CookingNotes); 
    }

    [Fact]
    public void Scaling_ActiveServings_updates_scaled_recipe()
    {
        var store = new RecipeStore();
        var recipe = new StovetopRecipe("r-1", "Pancakes", servings: 2,
            ingredients: [new IngredientLine("Flour", 100, Unit.Gram)]);
        store.Add(recipe);

        var vm = new CatalogueViewModel(store);
        vm.Selected = recipe;

        Assert.Equal(2, vm.ActiveServings);
        Assert.NotNull(vm.DisplayedRecipe);

        // Double the servings to 4
        vm.ActiveServings = 4;
        Assert.Equal(4, vm.ActiveServings);
        Assert.NotNull(vm.DisplayedRecipe);
        Assert.Equal(200m, vm.DisplayedRecipe.Ingredients[0].Quantity); 
    }

    [Fact]
    public void ToggleFavorite_and_FavoritesFilter_works_properly()
    {
        var store = new RecipeStore();
        var r1 = new StovetopRecipe("r-1", "Carbonara", isFavorite: false);
        var r2 = new BakedRecipe("r-2", "Apple Pie", isFavorite: true);
        store.Add(r1);
        store.Add(r2);

        var vm = new CatalogueViewModel(store);
        Assert.Equal(2, vm.Count);

        vm.IsFavoritesOnlyFilter = true;
        Assert.Equal(1, vm.Count);
        Assert.Equal("Apple Pie", vm.Items.First().DisplayName);

        vm.ToggleFavoriteCommand.Execute(r1);
        Assert.True(r1.IsFavorite);
        Assert.Equal(2, vm.Count);

        vm.ToggleFavoriteCommand.Execute(r2);
        Assert.False(r2.IsFavorite);
        Assert.Equal(1, vm.Count);
        Assert.Equal("Carbonara", vm.Items.First().DisplayName);
    }
}
