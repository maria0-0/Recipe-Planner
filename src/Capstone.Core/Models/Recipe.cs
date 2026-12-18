using System.ComponentModel;

namespace Capstone.Core.Models;


public abstract class Recipe : IRecipe, INotifyPropertyChanged
{
    private bool _isFavorite;

    public string Id { get; }
    [Show("Recipe")]
    public string DisplayName { get; }
    [Show("Cuisine")]
    public string Cuisine { get; }
    [Show("Time (minutes)")]
    public int TotalTimeMinutes { get; }
    [Show("Servings")]
    public int Servings { get; }
    public IReadOnlyList<IngredientLine> Ingredients { get; }
    public IReadOnlyList<string> Steps { get; }
    public int? Rating { get; }
    public DifficultyLevel Difficulty { get; }
    public int PrepTimeMinutes { get; }
    public int CookTimeMinutes { get; }
    public NutritionInfo? Nutrition { get; }
    public Diet DietTags { get; }
    public decimal? EstimatedCost { get; }

    public bool IsFavorite
    {
        get => _isFavorite;
        set
        {
            if (_isFavorite == value) return;
            _isFavorite = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsFavorite)));
        }
    }

    public string? PhotoPath { get; set; }
    public string? SourceUrl { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected Recipe(
        string id,
        string displayName,
        string cuisine = "General",
        int totalTimeMinutes = 30,
        int servings = 4,
        IReadOnlyList<IngredientLine>? ingredients = null,
        IReadOnlyList<string>? steps = null,
        int? rating = null,
        DifficultyLevel difficulty = DifficultyLevel.Medium,
        int prepTimeMinutes = 10,
        int cookTimeMinutes = 20,
        NutritionInfo? nutrition = null,
        Diet dietTags = Diet.None,
        decimal? estimatedCost = null,
        bool isFavorite = false,
        string? photoPath = null,
        string? sourceUrl = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Recipe Id cannot be empty or null.", nameof(id));

        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Recipe DisplayName cannot be empty or null.", nameof(displayName));

        Id = id;
        DisplayName = displayName;
        Cuisine = cuisine;
        TotalTimeMinutes = totalTimeMinutes;
        Servings = servings;
        Ingredients = ingredients ?? [];
        Steps = steps ?? [];
        Rating = rating;
        Difficulty = difficulty;
        PrepTimeMinutes = prepTimeMinutes;
        CookTimeMinutes = cookTimeMinutes;
        Nutrition = nutrition;
        DietTags = dietTags;
        EstimatedCost = estimatedCost;
        IsFavorite = isFavorite;
        PhotoPath = photoPath;
        SourceUrl = sourceUrl;
    }

    public abstract string Describe();

    public Recipe Scale(int targetServings)
    {
        if (targetServings <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetServings), "Target servings must be positive.");

        decimal factor = (decimal)targetServings / Servings;
        var scaledIngredients = Ingredients
            .Select(i => new IngredientLine(i.Name, i.Quantity * factor, i.Unit, i.PricePerUnit, i.CaloriesPer100g) { IsChecked = i.IsChecked })
            .ToList();

        return CreateScaled(targetServings, scaledIngredients);
    }

    protected abstract Recipe CreateScaled(int targetServings, IReadOnlyList<IngredientLine> scaledIngredients);
}
