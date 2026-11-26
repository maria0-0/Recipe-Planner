namespace Capstone.Core.Models;

public record CookingHistoryEntry(string RecipeId, string RecipeName, DateTime CookedAt, string? Notes = null);
