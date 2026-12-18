using System.Collections.ObjectModel;
using System.Windows.Input;
using SharpQuest.Contracts;

namespace Capstone.Core.ViewModels;

public sealed partial class CatalogueViewModel
{
    private const string AllCategories = "All categories";
    private string _selectedCategoryFilter = AllCategories;
    private string _newCategoryName = "";
    private string? _selectedAssignmentCategory;

    public ObservableCollection<string> Categories { get; } = [AllCategories];
    public ObservableCollection<string> AssignmentCategories { get; } = [];
    public bool CategoriesAvailable => _store is IItemDatabase;
    public ICommand AddCategoryCommand { get; private set; } = null!;
    public ICommand DeleteCategoryCommand { get; private set; } = null!;
    public ICommand AssignCategoryCommand { get; private set; } = null!;

    public string SelectedCategoryFilter
    {
        get => _selectedCategoryFilter;
        set
        {
            var selected = value ?? AllCategories;
            if (_selectedCategoryFilter == selected) return;
            _selectedCategoryFilter = selected;
            OnPropertyChanged();
            ((RelayCommand)DeleteCategoryCommand).RaiseCanExecuteChanged();
            Refill();
        }
    }

    public string NewCategoryName
    {
        get => _newCategoryName;
        set
        {
            _newCategoryName = value ?? "";
            OnPropertyChanged();
            ((RelayCommand)AddCategoryCommand).RaiseCanExecuteChanged();
        }
    }

    public string? SelectedAssignmentCategory
    {
        get => _selectedAssignmentCategory;
        set
        {
            if (_selectedAssignmentCategory == value) return;
            _selectedAssignmentCategory = value;
            OnPropertyChanged();
            ((RelayCommand)AssignCategoryCommand).RaiseCanExecuteChanged();
        }
    }

    private void InitializeCategories()
    {
        AddCategoryCommand = new RelayCommand(_ =>
        {
            var name = NewCategoryName.Trim();
            try
            {
                if (string.Equals(name, AllCategories, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("That name is reserved for the category filter.");
                ((IItemDatabase)_store).AddGroup(name);
                Categories.Add(name);
                AssignmentCategories.Add(name);
                NewCategoryName = "";
                StatusMessage = $"Added category '{name}'.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Could not add category: {ex.Message}";
            }
        }, _ => CategoriesAvailable && !string.IsNullOrWhiteSpace(NewCategoryName));

        DeleteCategoryCommand = new RelayCommand(_ =>
        {
            var name = SelectedCategoryFilter;
            try
            {
                ((IItemDatabase)_store).RemoveGroup(name);
                SelectedCategoryFilter = AllCategories;
                Categories.Remove(name);
                AssignmentCategories.Remove(name);
                if (SelectedAssignmentCategory == name) SelectedAssignmentCategory = null;
                OnPropertyChanged(nameof(SelectedCategory));
                StatusMessage = $"Deleted category '{name}'; recipes were kept.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Could not delete category: {ex.Message}";
            }
        }, _ => CategoriesAvailable && SelectedCategoryFilter != AllCategories && Categories.Contains(SelectedCategoryFilter));

        AssignCategoryCommand = new RelayCommand(_ =>
        {
            try
            {
                var name = SelectedAssignmentCategory!;
                ((IItemDatabase)_store).Assign(_selected!.Id, name);
                OnPropertyChanged(nameof(SelectedCategory));
                StatusMessage = $"Assigned '{_selected.DisplayName}' to '{name}'.";
                Refill();
            }
            catch (Exception ex)
            {
                StatusMessage = $"Could not assign category: {ex.Message}";
            }
        }, _ => CategoriesAvailable && _selected is not null && SelectedAssignmentCategory is not null
                && AssignmentCategories.Contains(SelectedAssignmentCategory));

        if (_store is IItemDatabase database)
        {
            foreach (var category in database.Groups())
            {
                Categories.Add(category);
                AssignmentCategories.Add(category);
            }
        }
    }
}