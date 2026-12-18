using System.Reflection;
using SharpQuest.Contracts;

namespace Capstone.Core.Checks;

public static class CheckRunner
{
    public static IReadOnlyList<CheckResult> Run(Type fixture, Type marker)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ValidateMarker(marker);

        var results = new List<CheckResult>();
        foreach (var method in fixture.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy))
        {
            if (!method.IsDefined(marker, inherit: true)) continue;

            try
            {
                var attribute = method.GetCustomAttributes(marker, inherit: true).First();
                var skipProperty = marker.GetProperty("Skip", BindingFlags.Public | BindingFlags.Instance);
                var skip = skipProperty?.PropertyType == typeof(string) && skipProperty.GetIndexParameters().Length == 0
                    && skipProperty.GetMethod?.IsPublic == true ? (string?)skipProperty.GetValue(attribute) : null;
                if (skip is not null)
                {
                    results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Skipped, skip));
                    continue;
                }

                if (method.GetParameters().Length != 0)
                {
                    results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Failed, "Check requires arguments."));
                    continue;
                }

                var instance = method.IsStatic ? null : Activator.CreateInstance(fixture);
                var returned = method.Invoke(instance, null);
                if (returned is Task task) task.GetAwaiter().GetResult();
                results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Passed, null));
            }
            catch (Exception exception)
            {
                if (exception is TargetInvocationException { InnerException: { } inner })
                    exception = inner;
                results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Failed, exception.Message));
            }
        }

        return results;
    }

    public static IReadOnlyList<CheckResult> RunAll(Assembly assembly, Type marker)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ValidateMarker(marker);

        return assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract)
            .SelectMany(type => Run(type, marker))
            .ToList();
    }

    private static void ValidateMarker(Type marker)
    {
        ArgumentNullException.ThrowIfNull(marker);
        if (!typeof(Attribute).IsAssignableFrom(marker))
            throw new ArgumentException("Marker must be an attribute type.", nameof(marker));
    }
}