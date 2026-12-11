using System.Net;
using System.Net.Http.Json;
using System.Text;
using Capstone.Api;
using Capstone.Core;
using Capstone.Core.Data;
using Capstone.Core.Models;
using Capstone.Core.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharpQuest.Contracts;

namespace Capstone.Tests;

public class CatalogueDatabaseIntegrationTests
{
    [Fact]
    public async Task Database_store_persists_api_changes_across_restarts()
    {
        const string apiKey = "database-integration-key";
        const string databasePath = "data/recipes.db";
        var contentRoot = Path.Combine(Path.GetTempPath(), $"capstone-api-{Guid.NewGuid():N}");
        Directory.CreateDirectory(contentRoot);

        try
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            var recipe = new StovetopRecipe("restart-persistence", "Restart Persistence Recipe");
            var mapper = new RecipeMapper();

            await using (var app = CreateApi(contentRoot, databasePath, apiKey))
            {
                await app.StartAsync(cancellationToken);
                using var client = CreateClient(app);

                using var unauthorizedContent = new StringContent(mapper.ToJson(recipe), Encoding.UTF8, "application/json");
                var unauthorized = await client.PostAsync(ApiConventions.ItemsRoute, unauthorizedContent, cancellationToken);
                Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

                client.DefaultRequestHeaders.Add(ApiConventions.ApiKeyHeader, apiKey);
                using var content = new StringContent(mapper.ToJson(recipe), Encoding.UTF8, "application/json");
                var created = await client.PostAsync(ApiConventions.ItemsRoute, content, cancellationToken);
                Assert.Equal(HttpStatusCode.Created, created.StatusCode);

                Assert.True(File.Exists(Path.Combine(contentRoot, databasePath)));
            }

            await using (var app = CreateApi(contentRoot, databasePath, apiKey))
            {
                await app.StartAsync(cancellationToken);
                using var client = CreateClient(app);
                client.DefaultRequestHeaders.Add(ApiConventions.ApiKeyHeader, apiKey);

                var persisted = await client.GetFromJsonAsync<RecipeDto>(
                    $"{ApiConventions.ItemsRoute}/{Uri.EscapeDataString(recipe.Id)}", RecipeMapper.JsonOptions,
                    cancellationToken);
                Assert.NotNull(persisted);
                Assert.Equal(recipe.Id, persisted.Id);
                Assert.Equal(recipe.DisplayName, persisted.DisplayName);

                var deleted = await client.DeleteAsync(
                    $"{ApiConventions.ItemsRoute}/{Uri.EscapeDataString(recipe.Id)}", cancellationToken);
                Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
            }

            await using (var app = CreateApi(contentRoot, databasePath, apiKey))
            {
                await app.StartAsync(cancellationToken);
                using var client = CreateClient(app);

                var missing = await client.GetAsync(
                    $"{ApiConventions.ItemsRoute}/{Uri.EscapeDataString(recipe.Id)}", cancellationToken);
                Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            }
        }
        finally
        {
            Directory.Delete(contentRoot, recursive: true);
        }
    }

    [Fact]
    public async Task Unconfigured_database_uses_the_in_memory_store()
    {
        var contentRoot = Path.Combine(Path.GetTempPath(), $"capstone-api-{Guid.NewGuid():N}");
        Directory.CreateDirectory(contentRoot);

        try
        {
            await using var app = CreateApi(contentRoot, databasePath: null, apiKey: "in-memory-key");
            Assert.IsType<RecipeStore>(app.Services.GetRequiredService<IItemStore>());
        }
        finally
        {
            Directory.Delete(contentRoot, recursive: true);
        }
    }

    [Fact]
    public async Task Deleted_imported_recipe_stays_deleted_after_database_api_restarts()
    {
        const string databasePath = "data/recipes.db";
        var contentRoot = Path.Combine(Path.GetTempPath(), $"capstone-api-import-{Guid.NewGuid():N}");
        Directory.CreateDirectory(contentRoot);

        try
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            var sourcePath = Path.Combine(contentRoot, "recipes.json");
            var source = new RecipeStore();
            var recipe = new StovetopRecipe("deleted-imported-recipe", "Imported Recipe");
            source.Add(recipe);
            await RecipeFile.SaveAsync(source, sourcePath);

            using (var database = RecipeDatabase.Open(Path.Combine(contentRoot, databasePath)))
            {
                var result = await RecipeImporter.ImportAsync(sourcePath, database);
                Assert.Equal(new RecipeImportResult(1, 0), result);
                Assert.True(database.Remove(recipe.Id));
            }

            await using var app = CreateApi(contentRoot, databasePath, apiKey: "import-restart-key");
            await app.StartAsync(cancellationToken);
            using var client = CreateClient(app);

            var missing = await client.GetAsync(
                $"{ApiConventions.ItemsRoute}/{Uri.EscapeDataString(recipe.Id)}", cancellationToken);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        }
        finally
        {
            Directory.Delete(contentRoot, recursive: true);
        }
    }

    private static WebApplication CreateApi(string contentRoot, string? databasePath, string apiKey)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = contentRoot,
            EnvironmentName = "Testing"
        });
        builder.Configuration.Sources.Clear();
        var settings = new List<KeyValuePair<string, string?>>
        {
            new(ApiConventions.ApiKeySetting, apiKey)
        };
        if (databasePath is not null)
            settings.Add(new("Capstone:Database", databasePath));
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddCatalogue();

        var app = builder.Build();
        app.MapCatalogue();
        return app;
    }

    private static HttpClient CreateClient(WebApplication app)
    {
        var address = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses.First();
        return new HttpClient(new SocketsHttpHandler { UseProxy = false })
        {
            BaseAddress = new Uri(address)
        };
    }
}
