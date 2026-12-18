using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Capstone.Core.Data;
using Capstone.Core.Models;
using SharpQuest.Contracts;

namespace Capstone.Core.ViewModels;

public sealed partial class CatalogueViewModel : ICatalogueViewModel
{
    private readonly IItemStore _store;
    private readonly ObservableCollection<IItem> _shown = [];
    private string _filter = "";
    private IItem? _selected;
    private string _statusMessage = "Ready";

    public event PropertyChangedEventHandler? PropertyChanged;

    public CatalogueViewModel(IItemStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));

        if (_store is RecipeStore recipeStore)
        {
            recipeStore.ItemAdded += OnItemAdded;
            recipeStore.ItemRemoved += OnItemRemoved;
            recipeStore.FavoriteToggled += _ =>
            {
                OnPropertyChanged(nameof(SelectedRecipe));
                OnPropertyChanged(nameof(DisplayedRecipe));
                if (IsFavoritesOnlyFilter)
                {
                    Refill();
                }
            };
        }

        AddCommand = new RelayCommand(p =>
        {
            if (p is IItem item)
            {
                _store.Add(item);
                if (_store is not RecipeStore) OnItemAdded(item);
            }
        });

        RemoveCommand = new RelayCommand(_ =>
        {
            if (_selected is not null)
            {
                var id = _selected.Id;
                var name = _selected.DisplayName;
                _store.Remove(id);
                OnItemRemoved(id);
                StatusMessage = $"Deleted '{name}' at {DateTime.Now:HH:mm:ss}";
                if (_store is not IItemDatabase) _ = Storage.RecipeFile.SaveAsync(_store);
            }
        }, _ => _selected is not null);

        DeleteRecipeItemCommand = new RelayCommand(p =>
        {
            var target = p as IItem ?? _selected;
            if (target != null)
            {
                var id = target.Id;
                var name = target.DisplayName;
                _store.Remove(id);
                OnItemRemoved(id);
                StatusMessage = $"Deleted '{name}' at {DateTime.Now:HH:mm:ss}";
                if (_store is not IItemDatabase) _ = Storage.RecipeFile.SaveAsync(_store);
            }
        });

        ToggleFavoriteCommand = new RelayCommand(p =>
        {
            var target = p as Recipe ?? SelectedRecipe;
            if (target is not null && SelectedRecipe is { } selected && target.Id == selected.Id)
                target = selected;
            if (target != null)
            {
                if (_store is RecipeStore rs)
                {
                    rs.ToggleFavorite(target);
                }
                else
                {
                    target.IsFavorite = !target.IsFavorite;
                    if (_store is RecipeDatabase database) database.Update(target);
                }

                if (_displayedRecipe is not null && _displayedRecipe.Id == target.Id)
                    _displayedRecipe.IsFavorite = target.IsFavorite;

                StatusMessage = target.IsFavorite
                    ? $"Added '{target.DisplayName}' to favorites"
                    : $"Removed '{target.DisplayName}' from favorites";

                OnPropertyChanged(nameof(SelectedRecipe));
                OnPropertyChanged(nameof(DisplayedRecipe));
                if (IsFavoritesOnlyFilter)
                {
                    Refill();
                }
                if (_store is not IItemDatabase) _ = Storage.RecipeFile.SaveAsync(_store);
            }
        });

        SaveCommand = new RelayCommand(async _ =>
        {
            StatusMessage = "Saving changes to disk...";
            if (_store is not IItemDatabase) await Storage.RecipeFile.SaveAsync(_store);
            await Storage.RecipeFile.SaveMealPlanAsync(CurrentMealPlan);
            await Storage.RecipeFile.SaveFridgeAsync(FridgeItems);
            await Storage.RecipeFile.SaveCookingHistoryAsync(CookingHistory);
            StatusMessage = $"Saved {_store.All().Count()} recipes & cooking history at {DateTime.Now:HH:mm:ss}";
        });

        InitializeCreation();
        InitializePantry();
        InitializeMealPlan();
        InitializeCookingHistory();
        InitializeNavigationAndScaling();
        InitializeCategories();

        UpdateAvailableCuisines();
        Refill();
        UpdateFridgeMatches();
    }

    public IEnumerable<IItem> Items => _shown;

    public int Count => _shown.Count;

    public string Filter
    {
        get => _filter;
        set
        {
            var wanted = value ?? "";
            if (string.Equals(_filter, wanted, StringComparison.Ordinal))
            {
                return;
            }

            _filter = wanted;
            OnPropertyChanged();
            Refill();
        }
    }

    public IItem? Selected
    {
        get => _selected;
        set
        {
            if (Equals(_selected, value))
            {
                return;
            }

            _selected = value;
            if (_selected is Recipe r)
            {
                _activeServings = r.Servings > 0 ? r.Servings : 4;
                _displayedRecipe = r;
            }
            else
            {
                _displayedRecipe = null;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(Details));
            OnPropertyChanged(nameof(SelectedRecipe));
            OnPropertyChanged(nameof(SelectedCategory));
            OnPropertyChanged(nameof(ActiveServings));
            OnPropertyChanged(nameof(DisplayedRecipe));
            OnPropertyChanged(nameof(CurrentPageNumber));
            OnPropertyChanged(nameof(TotalPagesCount));
            ((RelayCommand)RemoveCommand).RaiseCanExecuteChanged();
            ((RelayCommand)AddToMealPlanCommand).RaiseCanExecuteChanged();
            ((RelayCommand)MarkAsCookedCommand).RaiseCanExecuteChanged();
            ((RelayCommand)NextPageCommand).RaiseCanExecuteChanged();
            ((RelayCommand)PreviousPageCommand).RaiseCanExecuteChanged();
            ((RelayCommand)AssignCategoryCommand).RaiseCanExecuteChanged();
        }
    }

    public Recipe? SelectedRecipe => _selected as Recipe;

    public string? SelectedCategory => _selected is not null && _store is IItemDatabase database
        ? database.GroupOf(_selected.Id)
        : null;

    public string Details
    {
        get
        {
            if (_selected is null)
            {
                return "No recipe selected.";
            }

            if (_selected is Recipe recipe)
            {
                return recipe.Describe();
            }

            return $"{_selected.DisplayName} (ID: {_selected.Id})";
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set
        {
            if (_statusMessage == value) return;
            _statusMessage = value;
            OnPropertyChanged();
        }
    }

    public ICommand AddCommand { get; }

    public ICommand RemoveCommand { get; }

    public ICommand DeleteRecipeItemCommand { get; }

    public ICommand ToggleFavoriteCommand { get; }

    public ICommand SaveCommand { get; }

    private void OnItemAdded(IItem item)
    {
        UpdateAvailableCuisines();
        if (SelectedCategoryFilter != AllCategories)
        {
            Refill();
            UpdateFridgeMatches();
            return;
        }
        if (MatchesFilter(item))
        {
            _shown.Add(item);
            OnPropertyChanged(nameof(Count));
        }

        UpdateFridgeMatches();
    }

    private void OnItemRemoved(string id)
    {
        var item = _shown.FirstOrDefault(i => string.Equals(i.Id, id, StringComparison.Ordinal));
        if (item is not null)
        {
            _shown.Remove(item);
            OnPropertyChanged(nameof(Count));
        }

        if (_selected is not null && string.Equals(_selected.Id, id, StringComparison.Ordinal))
        {
            Selected = null;
        }

        UpdateAvailableCuisines();
        UpdateFridgeMatches();
    }

    private void Refill()
    {
        var selectedId = _store is IItemDatabase ? _selected?.Id : null;
        var categoryIds = _store is IItemDatabase database && SelectedCategoryFilter != AllCategories
            ? database.ItemsIn(SelectedCategoryFilter).Select(item => item.Id).ToHashSet()
            : null;
        _shown.Clear();
        foreach (var item in _store.All())
        {
            if ((categoryIds is null || categoryIds.Contains(item.Id)) && MatchesFilter(item))
            {
                _shown.Add(item);
            }
        }

        if (selectedId is not null)
        {
            Selected = _shown.FirstOrDefault(item => item.Id == selectedId);
        }
        else if (_selected is not null && !_shown.Contains(_selected))
        {
            Selected = null;
        }

        OnPropertyChanged(nameof(Count));
        OnPropertyChanged(nameof(CurrentPageNumber));
        OnPropertyChanged(nameof(TotalPagesCount));
        ((RelayCommand)NextPageCommand).RaiseCanExecuteChanged();
        ((RelayCommand)PreviousPageCommand).RaiseCanExecuteChanged();
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
