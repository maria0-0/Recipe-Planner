using Capstone.Api;
using Capstone.Core.Storage;
using Microsoft.Extensions.DependencyInjection;
using SharpQuest.Contracts;

const string importCommand = "--import-recipes";
var isImportCommand = args.Length > 0 && args[0] == importCommand;
var builder = WebApplication.CreateBuilder(isImportCommand ? [] : args);
builder.Services.AddCatalogue();

var app = builder.Build();

if (isImportCommand)
{
    try
    {
        if (args.Length > 2)
            throw new ArgumentException($"Usage: {importCommand} [json-path]");

        if (string.IsNullOrWhiteSpace(app.Configuration["Capstone:Database"]))
            throw new InvalidOperationException("Configure Capstone:Database before importing recipes.");

        var repositoryRoot = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", ".."));
        var sourcePath = args.Length == 2
            ? Path.GetFullPath(args[1], repositoryRoot)
            : Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "Capstone.Ui", "recipes.json"));
        var store = app.Services.GetRequiredService<IItemStore>();
        var result = await RecipeImporter.ImportAsync(sourcePath, store);
        Console.WriteLine($"Imported {result.Imported} recipe(s); skipped {result.Skipped} existing ID(s).");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Recipe import failed: {Message}", ex.Message);
        Environment.ExitCode = 1;
    }

    await app.DisposeAsync();
    return;
}

if (string.IsNullOrWhiteSpace(app.Configuration["Capstone:Database"]))
{
    var seedPath = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "Capstone.Ui", "recipes.json"));
    if (File.Exists(seedPath))
    {
        var store = app.Services.GetRequiredService<IItemStore>();
        var seeded = await RecipeFile.LoadAsync(seedPath);
        foreach (var item in seeded.All())
        {
            if (store.FindById(item.Id) is null)
                store.Add(item);
        }
    }
}

if (string.IsNullOrWhiteSpace(app.Configuration[ApiConventions.ApiKeySetting]))
    app.Logger.LogWarning("No API key configured under '{Setting}'. All POST and DELETE requests will return 401.", ApiConventions.ApiKeySetting);

app.MapCatalogue();
await app.RunAsync();
