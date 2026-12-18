using Capstone.Core.Checks;
using Capstone.Core.Models;

namespace Capstone.Core;

public sealed class RecipeChecks
{
    [Check]
    public void Duplicate_recipe_ids_are_refused()
    {
        var store = new RecipeStore();
        store.Add(new NoCookRecipe("salad", "Salad"));
        try
        {
            store.Add(new NoCookRecipe("salad", "Another salad"));
        }
        catch (ArgumentException)
        {
            return;
        }

        throw new InvalidOperationException("Duplicate recipe IDs were accepted.");
    }

    [Check]
    public void Scaling_changes_servings()
    {
        var recipe = new NoCookRecipe("salad", "Salad", servings: 2);
        if (recipe.Scale(4).Servings != 4)
            throw new InvalidOperationException("Scaling did not update servings.");
    }

    [Check]
    public void Details_show_recipe_time()
    {
        var recipe = new StovetopRecipe("soup", "Soup", totalTimeMinutes: 25);
        if (!RecipeDetails.Describe(recipe).Any(row => row.Label == "Time (minutes)" && row.Value == "25"))
            throw new InvalidOperationException("Recipe time is missing from the details.");
    }
}