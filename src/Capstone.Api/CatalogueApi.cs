using System.Text.Json;
using System.Text.Json.Serialization;
using Capstone.Core;
using Capstone.Core.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using SharpQuest.Contracts;

namespace Capstone.Api;

public static class CatalogueApi
{
    public static IServiceCollection AddCatalogue(this IServiceCollection services)
    {
        services.AddSingleton<IItemStore>(provider =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var databasePath = configuration["Capstone:Database"];
            if (string.IsNullOrWhiteSpace(databasePath))
                return new RecipeStore();

            var contentRoot = provider.GetRequiredService<IHostEnvironment>().ContentRootPath;
            var resolvedPath = Path.IsPathRooted(databasePath)
                ? databasePath
                : Path.Combine(contentRoot, databasePath);
            return RecipeDatabase.Open(resolvedPath);
        });
        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        return services;
    }

    public static IEndpointRouteBuilder MapCatalogue(this IEndpointRouteBuilder app)
    {
        var items = app.MapGroup(ApiConventions.ItemsRoute);
        items.MapGet("", List);
        items.MapGet("/{id}", GetOne);

        var changes = items.MapGroup("").AddEndpointFilter(ApiKey.Require);
        changes.MapPost("", Add);
        changes.MapDelete("/{id}", Remove);

        return app;
    }

    private static Ok<List<RecipeDto>> List(IItemStore store)
    {
        var dtos = store.All().Select(RecipeMapper.ToDto).ToList();
        return TypedResults.Ok(dtos);
    }

    private static Results<Ok<RecipeDto>, NotFound> GetOne(string id, IItemStore store) =>
        store.FindById(id) is { } item
            ? TypedResults.Ok(RecipeMapper.ToDto(item))
            : TypedResults.NotFound();

    private static async Task<IResult> Add(HttpRequest request, IItemStore store)
    {
        string body;
        using (var reader = new StreamReader(request.Body))
        {
            body = await reader.ReadToEndAsync();
        }

        if (string.IsNullOrWhiteSpace(body))
            return TypedResults.BadRequest();

        RecipeDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<RecipeDto>(body, RecipeMapper.JsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return TypedResults.BadRequest();
        }

        var item = dto is null ? null : RecipeMapper.ToItem(dto);
        if (item is null)
            return TypedResults.BadRequest();

        if (store.FindById(item.Id) is not null)
            return TypedResults.Conflict();

        try
        {
            store.Add(item);
        }
        catch (ArgumentException)
        {
            return TypedResults.Conflict();
        }

        var location = $"{ApiConventions.ItemsRoute}/{Uri.EscapeDataString(item.Id)}";
        return TypedResults.Created(location, RecipeMapper.ToDto(item));
    }

    private static Results<NoContent, NotFound> Remove(string id, IItemStore store) =>
        store.Remove(id)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
}
