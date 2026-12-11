using Capstone.Core;
using Capstone.Core.Models;
using SharpQuest.Contracts;

namespace Capstone.Api.Wiring;

public sealed class Lab10Wiring : ILab10Wiring
{
    public IItemStore CreateStore() => new RecipeStore();

    public IItem CreateSample(int seed) =>
        new StovetopRecipe($"recipe-{seed}", $"Recipe Number {seed}");

    public IItemMapper CreateMapper() => new RecipeMapper();

    public IReadOnlyList<Type> KindTypes =>
        [typeof(BakedRecipe), typeof(StovetopRecipe), typeof(NoCookRecipe)];

    public IItem CreateOfKind(int kindIndex, int seed) => kindIndex switch
    {
        0 => new BakedRecipe($"baked-{seed}", $"Baked Recipe {seed}", ovenTemperature: 180 + (seed % 40)),
        1 => new StovetopRecipe($"stovetop-{seed}", $"Stovetop Recipe {seed}", heatLevel: "Medium"),
        2 => new NoCookRecipe($"nocook-{seed}", $"No-Cook Recipe {seed}", requiresChilling: seed % 3 == 0),
        _ => throw new ArgumentOutOfRangeException(nameof(kindIndex), "Unknown kind index.")
    };

    public void AddServices(IServiceCollection services) => services.AddCatalogue();

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapCatalogue();
}
