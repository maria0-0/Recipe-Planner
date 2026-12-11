using Capstone.Core.Models;

namespace Capstone.Core.Data;

public sealed class RecipeRow
{
    public int Position { get; set; }
    public required string Id { get; set; }
    public required string DisplayName { get; set; }
    public string Kind { get; set; } = "stovetop";
    public string Cuisine { get; set; } = "General";
    public int TotalTimeMinutes { get; set; }
    public int Servings { get; set; }
    public string IngredientsJson { get; set; } = "[]";
    public string StepsJson { get; set; } = "[]";
    public int? Rating { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public int PrepTimeMinutes { get; set; }
    public int CookTimeMinutes { get; set; }
    public string? NutritionJson { get; set; }
    public Diet DietTags { get; set; }
    public decimal? EstimatedCost { get; set; }
    public bool IsFavorite { get; set; }
    public string? PhotoPath { get; set; }
    public string? SourceUrl { get; set; }
    public int? OvenTemperature { get; set; }
    public string? HeatLevel { get; set; }
    public bool? RequiresChilling { get; set; }
    public int? CategoryPosition { get; set; }
    public CategoryRow? Category { get; set; }
}