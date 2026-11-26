namespace Capstone.Core.Models;

public class ScheduledMealPlanItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public Recipe Recipe { get; set; } = null!;
    public DateTime Date { get; set; }
}

public class ScheduledMealDto
{
    public string Id { get; set; } = "";
    public string RecipeId { get; set; } = "";
    public DateTime Date { get; set; }
}
