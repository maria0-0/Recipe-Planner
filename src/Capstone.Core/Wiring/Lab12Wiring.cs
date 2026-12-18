using System.Reflection;
using Capstone.Core.Checks;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab12Wiring : ILab12Wiring
{
    public Type LabelAttribute => typeof(ShowAttribute);
    public IReadOnlyList<Type> KindTypes => new Lab04Wiring().KindTypes;
    public IItem CreateOfKind(int kindIndex, int seed) => new Lab04Wiring().CreateOfKind(kindIndex, seed);
    public IReadOnlyList<DetailRow> Describe(object item) => RecipeDetails.Describe(item);
    public Type CheckAttribute => typeof(CheckAttribute);
    public IReadOnlyList<CheckResult> Run(Type fixture, Type marker) => CheckRunner.Run(fixture, marker);
    public IReadOnlyList<CheckResult> RunAll(Assembly assembly, Type marker) => CheckRunner.RunAll(assembly, marker);
}