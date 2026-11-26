using System;
using System.Windows.Input;
using Capstone.Core.Models;

namespace Capstone.Core.ViewModels;

public sealed partial class CatalogueViewModel
{
    private decimal _activeServings = 4m;
    private Recipe? _displayedRecipe;

    public Recipe? DisplayedRecipe => _displayedRecipe;

    public decimal ActiveServings
    {
        get => _activeServings;
        set
        {
            if (_activeServings == value || value <= 0m) return;
            _activeServings = value;
            OnPropertyChanged();
            if (_selected is Recipe r)
            {
                _displayedRecipe = r.Scale((int)_activeServings);
                OnPropertyChanged(nameof(DisplayedRecipe));
            }
        }
    }

    public ICommand NextPageCommand { get; private set; } = null!;
    public ICommand PreviousPageCommand { get; private set; } = null!;
    public ICommand IncreaseServingsCommand { get; private set; } = null!;
    public ICommand DecreaseServingsCommand { get; private set; } = null!;

    public int CurrentPageNumber => _selected is null || _shown.Count == 0 ? 1 : _shown.IndexOf(_selected) + 1;
    public int TotalPagesCount => Math.Max(1, _shown.Count);

    private void InitializeNavigationAndScaling()
    {
        NextPageCommand = new RelayCommand(_ =>
        {
            if (_shown.Count == 0) return;
            var curIdx = _selected is null ? -1 : _shown.IndexOf(_selected);
            var nextIdx = (curIdx + 1) % _shown.Count;
            Selected = _shown[nextIdx];
        }, _ => _shown.Count > 0);

        PreviousPageCommand = new RelayCommand(_ =>
        {
            if (_shown.Count == 0) return;
            var curIdx = _selected is null ? 0 : _shown.IndexOf(_selected);
            var prevIdx = curIdx - 1;
            if (prevIdx < 0) prevIdx = _shown.Count - 1;
            Selected = _shown[prevIdx];
        }, _ => _shown.Count > 0);

        IncreaseServingsCommand = new RelayCommand(_ =>
        {
            if (ActiveServings < 50m)
            {
                ActiveServings++;
            }
        });

        DecreaseServingsCommand = new RelayCommand(_ =>
        {
            if (ActiveServings > 1m)
            {
                ActiveServings--;
            }
        });
    }
}
