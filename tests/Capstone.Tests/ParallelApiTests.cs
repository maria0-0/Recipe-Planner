using System.Net;
using System.Net.Http.Json;
using System.Text;
using Capstone.Api;
using Capstone.Core;
using Capstone.Core.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharpQuest.Contracts;

namespace Capstone.Tests;

public class ParallelApiTests
{
    [Fact]
    public async Task Posting_100_items_in_parallel_adds_all_100_safely()
    {
        const string testKey = "parallel-stretch-key";

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Testing"
        });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection([
            new KeyValuePair<string, string?>(ApiConventions.ApiKeySetting, testKey)
        ]);
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddCatalogue();

        await using var app = builder.Build();
        app.MapCatalogue();
        await app.StartAsync();

        var address = app.Services
            .GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses.First();

        using var handler = new SocketsHttpHandler { UseProxy = false };
        using var client = new HttpClient(handler) { BaseAddress = new Uri(address) };
        client.DefaultRequestHeaders.Add(ApiConventions.ApiKeyHeader, testKey);

        var mapper = new RecipeMapper();

        var requests = Enumerable.Range(1, 100).Select(async i =>
        {
            var recipe = new StovetopRecipe($"stretch-{i}", $"Parallel Recipe {i}");
            using var content = new StringContent(mapper.ToJson(recipe), Encoding.UTF8, "application/json");
            return await client.PostAsync(ApiConventions.ItemsRoute, content);
        });

        var responses = await Task.WhenAll(requests);

        foreach (var response in responses)
        {
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            response.Dispose();
        }

        var listed = await client.GetFromJsonAsync<List<RecipeDto>>(ApiConventions.ItemsRoute, RecipeMapper.JsonOptions);
        var store = app.Services.GetRequiredService<IItemStore>();

        Assert.NotNull(listed);
        Assert.Equal(100, listed.Count);
        Assert.Equal(100, store.Count);

        await app.StopAsync();
    }
}
