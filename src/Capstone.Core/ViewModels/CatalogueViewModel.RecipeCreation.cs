using System.Windows.Input;
using Capstone.Core.Models;
using SharpQuest.Contracts;

namespace Capstone.Core.ViewModels;

public sealed partial class CatalogueViewModel
{
    private string _newRecipeName = "";
    private string _newRecipeCuisine = "Italian";
    private decimal _newRecipeTime = 30m;
    private int _newRecipeKindIndex = 0;
    private string _newRecipeIngredients = "Pasta: 200 g, Eggs: 2 pcs";
    private string _newRecipeSteps = "Boil water and cook pasta until al dente.\nMix eggs with grated cheese and pepper.\nToss hot drained pasta with egg mixture.";
    private decimal _newRecipeServings = 4m;
    private decimal _newRecipeCalories = 450m;
    private decimal _newRecipeProtein = 25m;
    private decimal _newRecipeCarbs = 45m;
    private decimal _newRecipeFat = 15m;
    private decimal _newRecipeCost = 12.5m;
    private bool _newRecipeIsVegetarian = false;
    private bool _newRecipeIsGlutenFree = false;
    private string _newRecipePhotoPath = "";

    public ICommand CreateAndAddCommand { get; private set; } = null!;

    public string NewRecipeName
    {
        get => _newRecipeName;
        set
        {
            _newRecipeName = value;
            OnPropertyChanged();
            ((RelayCommand)CreateAndAddCommand).RaiseCanExecuteChanged();
        }
    }

    public string NewRecipeCuisine
    {
        get => _newRecipeCuisine;
        set { _newRecipeCuisine = value; OnPropertyChanged(); }
    }

    public decimal NewRecipeTime
    {
        get => _newRecipeTime;
        set { _newRecipeTime = value; OnPropertyChanged(); }
    }

    public int NewRecipeKindIndex
    {
        get => _newRecipeKindIndex;
        set { _newRecipeKindIndex = value; OnPropertyChanged(); }
    }

    public string NewRecipeIngredients
    {
        get => _newRecipeIngredients;
        set { _newRecipeIngredients = value; OnPropertyChanged(); }
    }

    public string NewRecipeSteps
    {
        get => _newRecipeSteps;
        set { _newRecipeSteps = value; OnPropertyChanged(); }
    }

    public decimal NewRecipeServings
    {
        get => _newRecipeServings;
        set { _newRecipeServings = value; OnPropertyChanged(); }
    }

    public decimal NewRecipeCalories
    {
        get => _newRecipeCalories;
        set { _newRecipeCalories = value; OnPropertyChanged(); }
    }

    public decimal NewRecipeProtein
    {
        get => _newRecipeProtein;
        set { _newRecipeProtein = value; OnPropertyChanged(); }
    }

    public decimal NewRecipeCarbs
    {
        get => _newRecipeCarbs;
        set { _newRecipeCarbs = value; OnPropertyChanged(); }
    }

    public decimal NewRecipeFat
    {
        get => _newRecipeFat;
        set { _newRecipeFat = value; OnPropertyChanged(); }
    }

    public decimal NewRecipeCost
    {
        get => _newRecipeCost;
        set { _newRecipeCost = value; OnPropertyChanged(); }
    }

    public bool NewRecipeIsVegetarian
    {
        get => _newRecipeIsVegetarian;
        set { _newRecipeIsVegetarian = value; OnPropertyChanged(); }
    }

    public bool NewRecipeIsGlutenFree
    {
        get => _newRecipeIsGlutenFree;
        set { _newRecipeIsGlutenFree = value; OnPropertyChanged(); }
    }

    public string NewRecipePhotoPath
    {
        get => _newRecipePhotoPath;
        set { _newRecipePhotoPath = value; OnPropertyChanged(); }
    }

    private void InitializeCreation()
    {
        CreateAndAddCommand = new RelayCommand(_ =>
        {
            if (string.IsNullOrWhiteSpace(NewRecipeName)) return;

            var id = $"r-{Guid.NewGuid():N}"[..8];
            var parsedIngredients = ParseIngredients(NewRecipeIngredients);
            var parsedSteps = ParseSteps(NewRecipeSteps);
            var nutrition = new NutritionInfo((int)NewRecipeCalories, ProteinGrams: NewRecipeProtein, CarbsGrams: NewRecipeCarbs, FatGrams: NewRecipeFat);

            var diet = Diet.None;
            if (NewRecipeIsVegetarian) diet |= Diet.Vegetarian;
            if (NewRecipeIsGlutenFree) diet |= Diet.GlutenFree;

            var photo = string.IsNullOrWhiteSpace(NewRecipePhotoPath) ? null : NewRecipePhotoPath.Trim();

            Recipe created = NewRecipeKindIndex switch
            {
                1 => new BakedRecipe(
                    id,
                    NewRecipeName.Trim(),
                    ovenTemperature: 180,
                    cuisine: NewRecipeCuisine,
                    totalTimeMinutes: (int)NewRecipeTime,
                    servings: (int)NewRecipeServings,
                    ingredients: parsedIngredients,
                    steps: parsedSteps,
                    nutrition: nutrition,
                    dietTags: diet,
                    estimatedCost: NewRecipeCost,
                    photoPath: photo),
                2 => new NoCookRecipe(
                    id,
                    NewRecipeName.Trim(),
                    requiresChilling: true,
                    cuisine: NewRecipeCuisine,
                    totalTimeMinutes: (int)NewRecipeTime,
                    servings: (int)NewRecipeServings,
                    ingredients: parsedIngredients,
                    steps: parsedSteps,
                    nutrition: nutrition,
                    dietTags: diet,
                    estimatedCost: NewRecipeCost,
                    photoPath: photo),
                _ => new StovetopRecipe(
                    id,
                    NewRecipeName.Trim(),
                    heatLevel: "Medium",
                    cuisine: NewRecipeCuisine,
                    totalTimeMinutes: (int)NewRecipeTime,
                    servings: (int)NewRecipeServings,
                    ingredients: parsedIngredients,
                    steps: parsedSteps,
                    nutrition: nutrition,
                    dietTags: diet,
                    estimatedCost: NewRecipeCost,
                    photoPath: photo)
            };

            _store.Add(created);
            if (_store is not RecipeStore) OnItemAdded(created);
            Selected = created;
            NewRecipeName = "";
            NewRecipePhotoPath = "";
            StatusMessage = $"Added '{created.DisplayName}' & saved at {DateTime.Now:HH:mm:ss}";
            if (_store is not IItemDatabase) _ = Storage.RecipeFile.SaveAsync(_store);
        }, _ => !string.IsNullOrWhiteSpace(NewRecipeName));
    }

    private static List<IngredientLine> ParseIngredients(string input)
    {
        var list = new List<IngredientLine>();
        if (string.IsNullOrWhiteSpace(input)) return list;

        var entries = input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var entry in entries)
        {
            var parts = entry.Split(':', StringSplitOptions.TrimEntries);
            if (parts.Length == 2)
            {
                var name = parts[0];
                var qtyPart = parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (qtyPart.Length >= 1 && decimal.TryParse(qtyPart[0], out var qty))
                {
                    var unit = qtyPart.Length > 1 && qtyPart[1].StartsWith("g", StringComparison.OrdinalIgnoreCase)
                        ? Unit.Gram
                        : Unit.Piece;
                    list.Add(new IngredientLine(name, qty, unit));
                    continue;
                }
            }
            list.Add(new IngredientLine(entry, 1, Unit.Piece));
        }

        return list;
    }

    private static List<string> ParseSteps(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return [];

        return input.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();
    }
}
