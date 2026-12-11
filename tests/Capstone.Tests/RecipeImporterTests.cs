using System.Text.Json;
using Capstone.Api;
using Capstone.Core;
using Capstone.Core.Data;
using Capstone.Core.Models;
using Capstone.Core.Storage;

namespace Capstone.Tests;

public class RecipeImporterTests
{
    [Fact]
    public async Task Bundled_recipes_import_with_all_fields_and_kinds_and_survive_reopening()
    {
        var sourcePath = FindBundledRecipes();
        var databasePath = Path.Combine(Path.GetTempPath(), $"recipe-import-{Guid.NewGuid():N}", "recipes.db");
        var source = await RecipeFile.LoadAsync(sourcePath);
        var expected = source.All().ToDictionary(item => item.Id, RecipeMapper.ToDto);

        try
        {
            using (var database = RecipeDatabase.Open(databasePath))
            {
                var result = await RecipeImporter.ImportAsync(sourcePath, database);

                Assert.Equal(source.Count, result.Imported);
                Assert.Equal(0, result.Skipped);
                Assert.Equal(source.Count, database.Count);
            }

            using var reopened = RecipeDatabase.Open(databasePath);
            Assert.Equal(source.Count, reopened.Count);
            Assert.Equal(expected.Keys.Order(), reopened.All().Select(item => item.Id).Order());

            var actualKinds = reopened.All()
                .Select(RecipeMapper.ToDto)
                .Select(dto => dto.Kind)
                .Distinct()
                .Order()
                .ToArray();
            Assert.Equal(new[] { "baked", "no-cook", "stovetop" }, actualKinds);

            foreach (var item in reopened.All())
            {
                var actualJson = JsonSerializer.Serialize(RecipeMapper.ToDto(item), RecipeMapper.JsonOptions);
                var expectedJson = JsonSerializer.Serialize(expected[item.Id], RecipeMapper.JsonOptions);
                Assert.Equal(expectedJson, actualJson);
            }
        }
        finally
        {
            var directory = Path.GetDirectoryName(databasePath)!;
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Import_skips_existing_ids_without_overwriting_and_is_safe_to_repeat()
    {
        var sourcePath = FindBundledRecipes();
        var databasePath = Path.Combine(Path.GetTempPath(), $"recipe-import-{Guid.NewGuid():N}", "recipes.db");
        var source = await RecipeFile.LoadAsync(sourcePath);
        var firstItem = source.All().First();
        var existingItem = new StovetopRecipe(firstItem.Id, "Keep this existing recipe");

        try
        {
            using (var database = RecipeDatabase.Open(databasePath))
            {
                database.Add(existingItem);

                var firstImport = await RecipeImporter.ImportAsync(sourcePath, database);
                Assert.Equal(source.Count - 1, firstImport.Imported);
                Assert.Equal(1, firstImport.Skipped);
                Assert.Equal("Keep this existing recipe", database.FindById(firstItem.Id)!.DisplayName);

                var secondImport = await RecipeImporter.ImportAsync(sourcePath, database);
                Assert.Equal(0, secondImport.Imported);
                Assert.Equal(source.Count, secondImport.Skipped);
                Assert.Equal(source.Count, database.Count);
            }

            using var reopened = RecipeDatabase.Open(databasePath);
            Assert.Equal("Keep this existing recipe", reopened.FindById(firstItem.Id)!.DisplayName);
            Assert.Equal(source.Count, reopened.Count);
        }
        finally
        {
            var directory = Path.GetDirectoryName(databasePath)!;
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Import_rejects_missing_or_invalid_json_before_changing_the_database()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"recipe-import-{Guid.NewGuid():N}");
        var databasePath = Path.Combine(directory, "recipes.db");
        var invalidJsonPath = Path.Combine(directory, "invalid.json");

        try
        {
            Directory.CreateDirectory(directory);
            await File.WriteAllTextAsync(invalidJsonPath, "not valid JSON", TestContext.Current.CancellationToken);
            using var database = RecipeDatabase.Open(databasePath);

            await Assert.ThrowsAsync<FileNotFoundException>(() =>
                RecipeImporter.ImportAsync(Path.Combine(directory, "missing.json"), database));
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                RecipeImporter.ImportAsync(invalidJsonPath, database));
            Assert.Equal(0, database.Count);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private static string FindBundledRecipes()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var path = Path.Combine(directory.FullName, "src", "Capstone.Ui", "recipes.json");
            if (File.Exists(path))
                return path;
        }

        throw new FileNotFoundException("Could not locate the bundled Capstone.Ui recipes.json file.");
    }
}