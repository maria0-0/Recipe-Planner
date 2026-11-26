using System.ComponentModel;
using System.Text.Json.Serialization;

namespace Capstone.Core.Models;

public record IngredientLine(
    string Name,
    decimal Quantity,
    Unit Unit,
    decimal? PricePerUnit = null,
    decimal? CaloriesPer100g = null) : INotifyPropertyChanged
{
    private bool _isChecked;

    public event PropertyChangedEventHandler? PropertyChanged;

    [JsonIgnore]
    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (_isChecked != value)
            {
                _isChecked = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
            }
        }
    }
}
