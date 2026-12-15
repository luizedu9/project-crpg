namespace Crpg.Core.Saving;

/// <summary>
/// Renamed content (PROJECT_SPEC §4.11): old id → new id for items, units, conditions and maps, so a save that names an
/// old id still loads. Chains are followed (a → b → c); a loop is a content error.
/// </summary>
public sealed class SaveAliases
{
    private static readonly IReadOnlyDictionary<string, string> Empty = new Dictionary<string, string>();

    /// <summary>Aliases by kind; null = none of that kind.</summary>
    public SaveAliases(
        IReadOnlyDictionary<string, string>? items = null,
        IReadOnlyDictionary<string, string>? units = null,
        IReadOnlyDictionary<string, string>? conditions = null,
        IReadOnlyDictionary<string, string>? maps = null)
    {
        Items = items ?? Empty;
        Units = units ?? Empty;
        Conditions = conditions ?? Empty;
        Maps = maps ?? Empty;
    }

    /// <summary>No aliases.</summary>
    public static SaveAliases None { get; } = new();

    /// <summary>Item ids.</summary>
    public IReadOnlyDictionary<string, string> Items { get; }

    /// <summary>Unit ids (placements and heroes).</summary>
    public IReadOnlyDictionary<string, string> Units { get; }

    /// <summary>Condition ids.</summary>
    public IReadOnlyDictionary<string, string> Conditions { get; }

    /// <summary>Map ids.</summary>
    public IReadOnlyDictionary<string, string> Maps { get; }

    /// <summary>The current id of the item saved as <paramref name="id"/>.</summary>
    public string Item(string id) => Follow(Items, id);

    /// <summary>The current id of the unit saved as <paramref name="id"/>.</summary>
    public string Unit(string id) => Follow(Units, id);

    /// <summary>The current id of the condition saved as <paramref name="id"/>.</summary>
    public string Condition(string id) => Follow(Conditions, id);

    /// <summary>The current id of the map saved as <paramref name="id"/>.</summary>
    public string Map(string id) => Follow(Maps, id);

    private static string Follow(IReadOnlyDictionary<string, string> aliases, string id)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal) { id };
        while (aliases.TryGetValue(id, out var next))
        {
            if (!seen.Add(next))
            {
                throw new InvalidDataException($"The save aliases loop at '{next}'.");
            }

            id = next;
        }

        return id;
    }
}
