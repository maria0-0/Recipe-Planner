using System.Collections.ObjectModel;
using System.Windows.Input;
using Capstone.Core.Models;

namespace Capstone.Core.ViewModels;

public sealed partial class CatalogueViewModel
{
    private string _customFridgeItem = "";
    private int _maxMissingAllowed = 1;

    public ObservableCollection<string> FridgeItems { get; } = [];
    public ObservableCollection<Recipe> ReadyToCookRecipes { get; } = [];
    public ObservableCollection<Recipe> AlmostReadyRecipes { get; } = [];
    public ObservableCollection<FridgeMatchItemViewModel> ReadyToCookMatches { get; } = [];
    public ObservableCollection<FridgeMatchItemViewModel> PartialMatches { get; } = [];

    public ICommand AddFridgeItemCommand { get; private set; } = null!;
    public ICommand RemoveFridgeItemCommand { get; private set; } = null!;
    public ICommand AddCustomFridgeItemCommand { get; private set; } = null!;

    public string CustomFridgeItem
    {
        get => _customFridgeItem;
        set
        {
            _customFridgeItem = value;
            OnPropertyChanged();
            ((RelayCommand)AddCustomFridgeItemCommand).RaiseCanExecuteChanged();
        }
    }

    public int MaxMissingAllowed
    {
        get => _maxMissingAllowed;
        set
        {
            if (_maxMissingAllowed == value) return;
            _maxMissingAllowed = Math.Clamp(value, 0, 5);
            OnPropertyChanged();
            UpdateFridgeMatches();
        }
    }

    private void InitializePantry()
    {
        AddFridgeItemCommand = new RelayCommand(p =>
        {
            if (p is string s && !string.IsNullOrWhiteSpace(s))
            {
                var trimmed = s.Trim();
                if (!FridgeItems.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
                {
                    FridgeItems.Add(trimmed);
                    UpdateFridgeMatches();
                    _ = Storage.RecipeFile.SaveFridgeAsync(FridgeItems);
                }
            }
        });

        RemoveFridgeItemCommand = new RelayCommand(p =>
        {
            if (p is string s && FridgeItems.Contains(s))
            {
                FridgeItems.Remove(s);
                UpdateFridgeMatches();
                _ = Storage.RecipeFile.SaveFridgeAsync(FridgeItems);
            }
        });

        AddCustomFridgeItemCommand = new RelayCommand(_ =>
        {
            if (string.IsNullOrWhiteSpace(CustomFridgeItem)) return;
            var trimmed = CustomFridgeItem.Trim();
            if (!FridgeItems.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
            {
                FridgeItems.Add(trimmed);
                UpdateFridgeMatches();
                _ = Storage.RecipeFile.SaveFridgeAsync(FridgeItems);
            }
            CustomFridgeItem = "";
        }, _ => !string.IsNullOrWhiteSpace(CustomFridgeItem));

        FridgeItems.Add("Eggs");
        FridgeItems.Add("Pasta");
        FridgeItems.Add("Bacon");
        FridgeItems.Add("Cheese");
        FridgeItems.Add("Banana");
        FridgeItems.Add("Milk");
        FridgeItems.Add("Flour");
        FridgeItems.Add("Tomatoes");
    }

    public void AddFridgeItem(string item)
    {
        if (string.IsNullOrWhiteSpace(item)) return;
        var trimmed = item.Trim();
        if (!FridgeItems.Any(i => string.Equals(i, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            FridgeItems.Add(trimmed);
            UpdateFridgeMatches();
        }
    }

    public void RemoveFridgeItem(string item)
    {
        var existing = FridgeItems.FirstOrDefault(i => string.Equals(i, item, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            FridgeItems.Remove(existing);
            UpdateFridgeMatches();
        }
    }

    public void UpdateFridgeMatches()
    {
        var allRecipes = _store.All().OfType<Recipe>().ToList();

        ReadyToCookRecipes.Clear();
        AlmostReadyRecipes.Clear();
        ReadyToCookMatches.Clear();
        PartialMatches.Clear();

        foreach (var r in allRecipes)
        {
            if (r.Ingredients.Count == 0) continue;

            var missing = r.Ingredients
                .Where(ing => !FridgeItems.Any(f =>
                    ing.Name.Contains(f, StringComparison.OrdinalIgnoreCase) ||
                    f.Contains(ing.Name, StringComparison.OrdinalIgnoreCase)))
                .Select(ing => ing.Name)
                .ToList();

            var matchItem = new FridgeMatchItemViewModel(r, missing);

            if (missing.Count == 0)
            {
                ReadyToCookRecipes.Add(r);
                ReadyToCookMatches.Add(matchItem);
            }
            else if (missing.Count <= MaxMissingAllowed)
            {
                AlmostReadyRecipes.Add(r);
                PartialMatches.Add(matchItem);
            }
        }
    }
}
