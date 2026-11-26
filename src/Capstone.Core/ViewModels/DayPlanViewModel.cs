using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Capstone.Core.Models;

namespace Capstone.Core.ViewModels;

public class DayPlanViewModel : INotifyPropertyChanged
{
    public string DayName { get; }
    public string DateDisplay { get; }
    public DateTime Date { get; }
    public ObservableCollection<ScheduledMealPlanItem> Meals { get; } = [];

    public bool HasMeals => Meals.Count > 0;
    public bool HasNoMeals => Meals.Count == 0;
    public string DayTitle => $"{DayName} · {DateDisplay}";
    public string MealsCountText => Meals.Count == 1 ? "1 recipe" : $"{Meals.Count} recipes";

    public event PropertyChangedEventHandler? PropertyChanged;

    public DayPlanViewModel(DateTime date, string dayName, string dateDisplay)
    {
        Date = date.Date;
        DayName = dayName;
        DateDisplay = dateDisplay;
        Meals.CollectionChanged += (_, _) =>
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasMeals)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasNoMeals)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MealsCountText)));
        };
    }
}
