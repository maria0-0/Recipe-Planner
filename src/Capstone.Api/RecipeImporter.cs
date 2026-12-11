using Capstone.Core.Storage;
using SharpQuest.Contracts;

namespace Capstone.Api;

public readonly record struct RecipeImportResult(int Imported, int Skipped);

public static class RecipeImporter
{
    public static async Task<RecipeImportResult> ImportAsync(string sourcePath, IItemStore store)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentNullException.ThrowIfNull(store);

        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("The recipe JSON file was not found.", sourcePath);

        var source = await RecipeFile.LoadAsync(sourcePath);
        var imported = 0;
        var skipped = 0;
        foreach (var item in source.All())
        {
            if (store.FindById(item.Id) is not null)
            {
                skipped++;
                continue;
            }

            store.Add(item);
            imported++;
        }

        return new RecipeImportResult(imported, skipped);
    }
}