using Crpg.Core.Saving;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// What saved games are read against (PROJECT_SPEC §4.11): the maps by stable id (<see cref="EncounterResource.Id"/>,
/// every encounter in <see cref="MapFolders"/>) and the aliases of renamed content. Loaded once, on first use; a map
/// without an id or two maps with one id fail loudly.
/// </summary>
public static class SaveContent
{
    /// <summary>The folders scanned for maps.</summary>
    public static readonly IReadOnlyList<string> MapFolders = ["res://content/campaign", "res://content/encounters"];

    /// <summary>The aliases file.</summary>
    public const string AliasesPath = "res://content/settings/save_aliases.tres";

    private static Dictionary<string, string>? _maps;
    private static SaveAliases? _aliases;

    /// <summary>The aliases of renamed content.</summary>
    public static SaveAliases Aliases => _aliases ??= LoadAliases();

    /// <summary>The id of the map at <paramref name="path"/>; throws when it is not in <see cref="MapFolders"/>.</summary>
    public static string MapId(string path) =>
        (_maps ??= LoadMaps()).FirstOrDefault(m => m.Value == path).Key
        ?? throw new InvalidOperationException($"'{path}' is not a map in {string.Join(", ", MapFolders)}.");

    /// <summary>The path of the map saved as <paramref name="id"/> (after aliases); null when the content has none.</summary>
    public static string? MapPath(string id) => (_maps ??= LoadMaps()).GetValueOrDefault(Aliases.Map(id));

    private static Dictionary<string, string> LoadMaps()
    {
        var maps = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var folder in MapFolders)
        {
            foreach (var file in ResourceLoader.ListDirectory(folder).Where(f => f.EndsWith(".tres", StringComparison.Ordinal)))
            {
                var path = $"{folder}/{file}";
                if (ResourceLoader.Load(path) is not EncounterResource encounter)
                {
                    continue;
                }

                if (encounter.Id.Length == 0)
                {
                    throw new InvalidOperationException($"The map '{path}' has no Id.");
                }

                if (!maps.TryAdd(encounter.Id, path))
                {
                    throw new InvalidOperationException($"The maps '{maps[encounter.Id]}' and '{path}' share the Id '{encounter.Id}'.");
                }
            }
        }

        return maps;
    }

    private static SaveAliases LoadAliases()
    {
        var resource = GD.Load<SaveAliasesResource>(AliasesPath)
            ?? throw new InvalidOperationException($"Missing '{AliasesPath}'.");
        static Dictionary<string, string> Of(Godot.Collections.Dictionary<string, string> d) =>
            d.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
        return new SaveAliases(Of(resource.Items), Of(resource.Units), Of(resource.Conditions), Of(resource.Maps));
    }
}
