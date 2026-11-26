using System.Collections.ObjectModel;
using Capstone.Core.Models;
using SharpQuest.Contracts;

namespace Capstone.Core.ViewModels;

public sealed partial class CatalogueViewModel
{
    private string _selectedCuisineFilter = "All Cuisines";
    private bool _isVegetarianFilter = false;
    private bool _isQuickFilter = false;
    private bool _isFavoritesOnlyFilter = false;
    private string _ingredientFilter = "";

    public ObservableCollection<string> AvailableCuisines { get; } = ["All Cuisines"];

    public bool IsFavoritesOnlyFilter
    {
        get => _isFavoritesOnlyFilter;
        set
        {
            if (_isFavoritesOnlyFilter != value)
            {
                _isFavoritesOnlyFilter = value;
                OnPropertyChanged();
                Refill();
            }
        }
    }

    public string SelectedCuisineFilter
    {
        get => _selectedCuisineFilter;
        set
        {
            if (_selectedCuisineFilter != value)
            {
                _selectedCuisineFilter = value ?? "All Cuisines";
                OnPropertyChanged();
                Refill();
            }
        }
    }

    public bool IsVegetarianFilter
    {
        get => _isVegetarianFilter;
        set
        {
            if (_isVegetarianFilter != value)
            {
                _isVegetarianFilter = value;
                OnPropertyChanged();
                Refill();
            }
        }
    }

    public bool IsQuickFilter
    {
        get => _isQuickFilter;
        set
        {
            if (_isQuickFilter != value)
            {
                _isQuickFilter = value;
                OnPropertyChanged();
                Refill();
            }
        }
    }

    public string IngredientFilter
    {
        get => _ingredientFilter;
        set
        {
            var wanted = value ?? "";
            if (!string.Equals(_ingredientFilter, wanted, StringComparison.Ordinal))
            {
                _ingredientFilter = wanted;
                OnPropertyChanged();
                Refill();
            }
        }
    }

    private bool MatchesFilter(IItem item)
    {
        if (!string.IsNullOrWhiteSpace(_filter))
        {
            bool nameMatch = item.DisplayName.Contains(_filter, StringComparison.OrdinalIgnoreCase);
            bool extraMatch = item is Recipe r && (
                r.Cuisine.Contains(_filter, StringComparison.OrdinalIgnoreCase) ||
                r.Ingredients.Any(i => i.Name.Contains(_filter, StringComparison.OrdinalIgnoreCase)) ||
                r.Steps.Any(s => s.Contains(_filter, StringComparison.OrdinalIgnoreCase)));

            if (!nameMatch && !extraMatch) return false;
        }

        if (!string.IsNullOrWhiteSpace(_ingredientFilter))
        {
            if (item is not Recipe r || !r.Ingredients.Any(i => i.Name.Contains(_ingredientFilter, StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }
        }

        if (item is Recipe recipe)
        {
            if (_isFavoritesOnlyFilter && !recipe.IsFavorite)
            {
                return false;
            }

            if (_isVegetarianFilter && !recipe.DietTags.HasFlag(Diet.Vegetarian))
            {
                return false;
            }

            if (_isQuickFilter && recipe.TotalTimeMinutes > 30)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(_selectedCuisineFilter) &&
                !string.Equals(_selectedCuisineFilter, "All Cuisines", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(recipe.Cuisine, _selectedCuisineFilter, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private void UpdateAvailableCuisines()
    {
        var existing = _store.All().OfType<Recipe>()
            .Select(r => r.Cuisine?.Trim())
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c)
            .ToList();

        if (AvailableCuisines.Count == 0)
        {
            AvailableCuisines.Add("All Cuisines");
        }

        for (int i = AvailableCuisines.Count - 1; i >= 1; i--)
        {
            var c = AvailableCuisines[i];
            if (!existing.Contains(c, StringComparer.OrdinalIgnoreCase))
            {
                AvailableCuisines.RemoveAt(i);
            }
        }

        foreach (var c in existing)
        {
            if (!AvailableCuisines.Contains(c, StringComparer.OrdinalIgnoreCase))
            {
                AvailableCuisines.Add(c!);
            }
        }

        if (!AvailableCuisines.Contains(_selectedCuisineFilter, StringComparer.OrdinalIgnoreCase))
        {
            SelectedCuisineFilter = "All Cuisines";
        }
    }
}
