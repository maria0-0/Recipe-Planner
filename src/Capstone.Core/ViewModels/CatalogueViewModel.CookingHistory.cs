using System.Collections.ObjectModel;
using System.Windows.Input;
using Capstone.Core.Models;

namespace Capstone.Core.ViewModels;

public sealed partial class CatalogueViewModel
{
    private string _cookingNotes = "";

    public ObservableCollection<CookingHistoryEntry> CookingHistory { get; } = [];

    public string CookingNotes
    {
        get => _cookingNotes;
        set
        {
            _cookingNotes = value;
            OnPropertyChanged();
        }
    }

    public ICommand MarkAsCookedCommand { get; private set; } = null!;
    public ICommand RemoveCookingHistoryItemCommand { get; private set; } = null!;
    public ICommand ClearCookingHistoryCommand { get; private set; } = null!;

    private void InitializeCookingHistory()
    {
        MarkAsCookedCommand = new RelayCommand(_ =>
        {
            if (SelectedRecipe is { } r)
            {
                var notes = string.IsNullOrWhiteSpace(CookingNotes) ? null : CookingNotes.Trim();
                var entry = new CookingHistoryEntry(r.Id, r.DisplayName, DateTime.Now, notes);
                CookingHistory.Insert(0, entry);
                if (_store is RecipeStore rs)
                {
                    rs.LogCooking(r, notes: notes);
                }
                CookingNotes = "";
                StatusMessage = $"Marked '{r.DisplayName}' as cooked & saved";
                _ = Storage.RecipeFile.SaveCookingHistoryAsync(CookingHistory);
                ((RelayCommand)ClearCookingHistoryCommand).RaiseCanExecuteChanged();
            }
        }, _ => SelectedRecipe is not null);

        RemoveCookingHistoryItemCommand = new RelayCommand(p =>
        {
            if (p is CookingHistoryEntry entry)
            {
                CookingHistory.Remove(entry);
                StatusMessage = $"Removed '{entry.RecipeName}' from history";
                _ = Storage.RecipeFile.SaveCookingHistoryAsync(CookingHistory);
                ((RelayCommand)ClearCookingHistoryCommand).RaiseCanExecuteChanged();
            }
        });

        ClearCookingHistoryCommand = new RelayCommand(_ =>
        {
            if (CookingHistory.Count > 0)
            {
                CookingHistory.Clear();
                StatusMessage = "Cooking history cleared";
                _ = Storage.RecipeFile.SaveCookingHistoryAsync(CookingHistory);
                ((RelayCommand)ClearCookingHistoryCommand).RaiseCanExecuteChanged();
            }
        }, _ => CookingHistory.Count > 0);
    }
}
