using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Capstone.Core.ViewModels;

public sealed class ShoppingListItemViewModel : INotifyPropertyChanged
{
    private bool _isChecked;

    public string Name { get; }
    public string QuantityText { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (_isChecked == value) return;
            _isChecked = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ShoppingListItemViewModel(string name, string quantityText, bool isChecked = false)
    {
        Name = name;
        QuantityText = quantityText;
        _isChecked = isChecked;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
