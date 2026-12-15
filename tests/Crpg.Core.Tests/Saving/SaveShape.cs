using System.Reflection;
using System.Text.Json;

namespace Crpg.Core.Tests.Saving;

/// <summary>
/// The save format's shape (PROJECT_SPEC §4.11): one line per saved field — type, JSON name, field type, optional — and
/// per enum its names (enums are saved by name), found by walking the types from <see cref="Core.Saving.SaveFile"/>.
/// </summary>
public static class SaveShape
{
    private static readonly NullabilityInfoContext Nullability = new();

    /// <summary>The shape of <paramref name="root"/> and every project type it holds, sorted.</summary>
    public static IReadOnlyList<string> Describe(Type root)
    {
        var lines = new SortedSet<string>(StringComparer.Ordinal);
        var seen = new HashSet<Type>();
        var queue = new Queue<Type>([root]);
        while (queue.TryDequeue(out var type))
        {
            if (!seen.Add(type))
            {
                continue;
            }

            if (type.IsEnum)
            {
                lines.Add($"{Name(type)} = {string.Join(", ", Enum.GetNames(type))}");
                continue;
            }

            var optional = type.GetConstructors().SelectMany(c => c.GetParameters())
                .Where(p => p.HasDefaultValue).Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                         .Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && p.Name != "EqualityContract"))
            {
                var nullable = !property.PropertyType.IsValueType
                    && Nullability.Create(property).ReadState == NullabilityState.Nullable;
                lines.Add($"{Name(type)}.{JsonNamingPolicy.CamelCase.ConvertName(property.Name)}: "
                    + $"{Name(property.PropertyType)}{(nullable ? "?" : "")}"
                    + (optional.Contains(property.Name) ? " (optional)" : ""));
                foreach (var inner in Parts(property.PropertyType).Where(IsProjectType))
                {
                    queue.Enqueue(inner);
                }
            }
        }

        return [.. lines];
    }

    private static IEnumerable<Type> Parts(Type type)
    {
        yield return type;
        var inner = type.IsArray ? [type.GetElementType()!] : type.GetGenericArguments();
        foreach (var part in inner.SelectMany(Parts))
        {
            yield return part;
        }
    }

    private static bool IsProjectType(Type type) =>
        type.Namespace?.StartsWith("Crpg.", StringComparison.Ordinal) == true && !type.IsGenericTypeDefinition;

    private static string Name(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return Name(underlying) + "?";
        }

        if (type.IsArray)
        {
            return Name(type.GetElementType()!) + "[]";
        }

        return type.IsGenericType
            ? $"{type.Name[..type.Name.IndexOf('`', StringComparison.Ordinal)]}<{string.Join(", ", type.GetGenericArguments().Select(Name))}>"
            : type.Name;
    }
}
