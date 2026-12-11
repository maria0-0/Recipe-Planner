namespace Capstone.Core.Data;

public sealed class CategoryRow
{
    public int Position { get; set; }
    public required string Name { get; set; }
    public List<RecipeRow> Recipes { get; } = [];
}