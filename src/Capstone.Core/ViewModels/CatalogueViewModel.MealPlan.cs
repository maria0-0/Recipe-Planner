using System.Collections.ObjectModel;
using System.Windows.Input;
using Capstone.Core.Models;

namespace Capstone.Core.ViewModels;

public sealed partial class CatalogueViewModel
{
    public MealPlan CurrentMealPlan { get; } = new();
    public ObservableCollection<Recipe> PlannedMeals { get; } = [];
    public ObservableCollection<ShoppingListItemViewModel> ShoppingItems { get; } = [];
    public ObservableCollection<ScheduledMealPlanItem> AllScheduledMeals { get; } = [];
    public ObservableCollection<DayPlanViewModel> WeekDays { get; } = [];

    public ObservableCollection<string> TargetWeekOptions { get; } =
    [
        "Next Week (Default)",
        "Current Week",
        "In 2 Weeks",
        "In 3 Weeks"
    ];

    public ObservableCollection<string> TargetDayOptions { get; } =
    [
        "Monday",
        "Tuesday",
        "Wednesday",
        "Thursday",
        "Friday",
        "Saturday",
        "Sunday"
    ];

    private int _selectedTargetWeekIndex = 0;
    private int _selectedTargetDayIndex = 0;
    private int _activeWeekOffset = 1;
    private string _activeWeekDisplay = "";

    public int SelectedTargetWeekIndex
    {
        get => _selectedTargetWeekIndex;
        set { _selectedTargetWeekIndex = value; OnPropertyChanged(); }
    }

    public int SelectedTargetDayIndex
    {
        get => _selectedTargetDayIndex;
        set { _selectedTargetDayIndex = value; OnPropertyChanged(); }
    }

    public int ActiveWeekOffset
    {
        get => _activeWeekOffset;
        set
        {
            _activeWeekOffset = value;
            OnPropertyChanged();
            RefreshWeekDays();
        }
    }

    public string ActiveWeekDisplay
    {
        get => _activeWeekDisplay;
        set { _activeWeekDisplay = value; OnPropertyChanged(); }
    }

    public ICommand AddToMealPlanCommand { get; private set; } = null!;
    public ICommand RemoveFromMealPlanCommand { get; private set; } = null!;
    public ICommand ClearCheckedShoppingItemsCommand { get; private set; } = null!;
    public ICommand NextWeekCommand { get; private set; } = null!;
    public ICommand PreviousWeekCommand { get; private set; } = null!;
    public ICommand RemoveScheduledMealCommand { get; private set; } = null!;
    public ICommand ClearWeekPlanCommand { get; private set; } = null!;

    public decimal TotalPlanCost => CurrentMealPlan.CalculateEstimatedCost();
    public int TotalPlanCalories => CurrentMealPlan.TotalCalories();

    private void InitializeMealPlan()
    {
        AddToMealPlanCommand = new RelayCommand(_ =>
        {
            if (SelectedRecipe is { } r)
            {
                var weekOffset = SelectedTargetWeekIndex switch
                {
                    1 => 0,
                    2 => 2,
                    3 => 3,
                    _ => 1
                };

                var targetMonday = GetStartOfWeek(DateTime.Today).AddDays(weekOffset * 7);
                var targetDate = targetMonday.AddDays(SelectedTargetDayIndex);

                var item = new ScheduledMealPlanItem
                {
                    Recipe = r,
                    Date = targetDate
                };
                AllScheduledMeals.Add(item);

                var dayName = TargetDayOptions[SelectedTargetDayIndex];
                var weekDesc = SelectedTargetWeekIndex == 0 ? "next week" : SelectedTargetWeekIndex == 1 ? "current week" : $"+{weekOffset} weeks";
                StatusMessage = $"Scheduled '{r.DisplayName}' for {dayName} ({weekDesc})";

                RefreshWeekDays();
                _ = SaveScheduledMealsAsync();
            }
        }, _ => SelectedRecipe is not null);

        RemoveScheduledMealCommand = new RelayCommand(p =>
        {
            if (p is ScheduledMealPlanItem item)
            {
                AllScheduledMeals.Remove(item);
                StatusMessage = $"Removed '{item.Recipe.DisplayName}' from plan";
                RefreshWeekDays();
                _ = SaveScheduledMealsAsync();
            }
        });

        NextWeekCommand = new RelayCommand(_ =>
        {
            ActiveWeekOffset++;
        });

        PreviousWeekCommand = new RelayCommand(_ =>
        {
            ActiveWeekOffset--;
        });

        ClearWeekPlanCommand = new RelayCommand(_ =>
        {
            var monday = GetStartOfWeek(DateTime.Today).AddDays(ActiveWeekOffset * 7);
            var sunday = monday.AddDays(6);
            var toRemove = AllScheduledMeals.Where(m => m.Date.Date >= monday && m.Date.Date <= sunday).ToList();
            foreach (var item in toRemove)
            {
                AllScheduledMeals.Remove(item);
            }
            StatusMessage = "Meal plan for this week cleared";
            RefreshWeekDays();
            _ = SaveScheduledMealsAsync();
        }, _ => CurrentMealPlan.Meals.Count > 0);

        RemoveFromMealPlanCommand = new RelayCommand(p =>
        {
            if (p is Recipe r)
            {
                var matching = AllScheduledMeals.FirstOrDefault(m => m.Recipe.Id == r.Id);
                if (matching != null)
                {
                    AllScheduledMeals.Remove(matching);
                }
                CurrentMealPlan.RemoveRecipe(r.Id);
                RefreshMealPlan();
                _ = SaveScheduledMealsAsync();
            }
        });

        ClearCheckedShoppingItemsCommand = new RelayCommand(_ =>
        {
            var checkedItems = ShoppingItems.Where(i => i.IsChecked).ToList();
            foreach (var item in checkedItems)
            {
                ShoppingItems.Remove(item);
            }
        });

        RefreshWeekDays();
    }

    public static DateTime GetStartOfWeek(DateTime dt)
    {
        int diff = (7 + (dt.DayOfWeek - DayOfWeek.Monday)) % 7;
        return dt.Date.AddDays(-1 * diff);
    }

    public void RefreshWeekDays()
    {
        var monday = GetStartOfWeek(DateTime.Today).AddDays(ActiveWeekOffset * 7);
        var sunday = monday.AddDays(6);

        var weekLabel = ActiveWeekOffset switch
        {
            0 => "Current Week",
            1 => "Next Week",
            -1 => "Last Week",
            > 1 => $"In {ActiveWeekOffset} Weeks",
            _ => $"{-ActiveWeekOffset} Weeks Ago"
        };
        ActiveWeekDisplay = $"{weekLabel} ({monday:dd MMM} - {sunday:dd MMM yyyy})";

        string[] dayNames = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];

        WeekDays.Clear();
        CurrentMealPlan.Clear();

        for (int i = 0; i < 7; i++)
        {
            var dayDate = monday.AddDays(i);
            var dayVm = new DayPlanViewModel(dayDate, dayNames[i], dayDate.ToString("dd MMMM", System.Globalization.CultureInfo.InvariantCulture));

            var mealsForDay = AllScheduledMeals.Where(m => m.Date.Date == dayDate.Date).ToList();
            foreach (var meal in mealsForDay)
            {
                dayVm.Meals.Add(meal);
                CurrentMealPlan.AddRecipe(meal.Recipe);
            }

            WeekDays.Add(dayVm);
        }

        RefreshMealPlan();
    }

    public void LoadScheduledMeals(List<ScheduledMealDto> dtos)
    {
        AllScheduledMeals.Clear();
        foreach (var dto in dtos)
        {
            if (_store.FindById(dto.RecipeId) is Recipe r)
            {
                AllScheduledMeals.Add(new ScheduledMealPlanItem
                {
                    Id = dto.Id,
                    Recipe = r,
                    Date = dto.Date
                });
            }
        }
        RefreshWeekDays();
    }

    public Task SaveScheduledMealsAsync()
    {
        var dtos = AllScheduledMeals.Select(m => new ScheduledMealDto
        {
            Id = m.Id,
            RecipeId = m.Recipe.Id,
            Date = m.Date
        });
        _ = Storage.RecipeFile.SaveMealPlanAsync(CurrentMealPlan);
        return Storage.RecipeFile.SaveWeeklyPlanAsync(dtos);
    }

    public void RefreshMealPlan()
    {
        PlannedMeals.Clear();
        foreach (var meal in CurrentMealPlan.Meals)
        {
            PlannedMeals.Add(meal);
        }

        ShoppingItems.Clear();
        foreach (var line in CurrentMealPlan.GenerateShoppingList())
        {
            ShoppingItems.Add(new ShoppingListItemViewModel(line.Name, $"{line.Quantity} {line.Unit}"));
        }

        OnPropertyChanged(nameof(TotalPlanCost));
        OnPropertyChanged(nameof(TotalPlanCalories));
    }
}
