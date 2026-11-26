using Capstone.Core.Models;

namespace Capstone.Core.ViewModels;

public sealed class FridgeMatchItemViewModel
{
    public Recipe Recipe { get; }
    public IReadOnlyList<string> MissingIngredients { get; }

    public string DisplayName => Recipe.DisplayName;
    public string Cuisine => Recipe.Cuisine;
    public int TotalTimeMinutes => Recipe.TotalTimeMinutes;

    public string MissingSummary => MissingIngredients.Count switch
    {
        0 => "Ready to cook! (0 missing)",
        1 => $"Missing: {MissingIngredients[0]}",
        _ => $"Missing {MissingIngredients.Count} items: {string.Join(", ", MissingIngredients)}"
    };

    public string FirstMissingItem => MissingIngredients.Count > 0 ? MissingIngredients[0] : "";

    public bool HasMissing => MissingIngredients.Count > 0;

    public FridgeMatchItemViewModel(Recipe recipe, IReadOnlyList<string> missingIngredients)
    {
        Recipe = recipe;
        MissingIngredients = missingIngredients;
    }
}
