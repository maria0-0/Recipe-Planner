using System.Reflection;
using SharpQuest.Contracts;

namespace Capstone.Core;

public static class RecipeDetails
{
    public static IReadOnlyList<DetailRow> Describe(object item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var rows = new List<DetailRow>();
        foreach (var property in item.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var label = property.GetCustomAttribute<ShowAttribute>();
            if (label is null || property.GetIndexParameters().Length != 0) continue;
            rows.Add(new DetailRow(label.Label, property.GetValue(item)?.ToString() ?? ""));
        }

        return rows;
    }
}