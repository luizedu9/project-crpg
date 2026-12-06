using Crpg.Core.Items;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Every item in the content by id (PROJECT_SPEC §4.11): a saved game names items by id, and a hero may carry one that
/// no unit of the map being loaded starts with. Loaded once, on first use.
/// </summary>
public static class ItemCatalog
{
    /// <summary>The folders scanned for item resources.</summary>
    public static readonly IReadOnlyList<string> Folders =
    [
        "res://content/weapons",
        "res://content/ammunition",
        "res://content/consumables",
        "res://content/gear",
    ];

    private static Dictionary<string, ItemDefinition>? _items;

    /// <summary>The item with <paramref name="id"/>; null when the content has none.</summary>
    public static ItemDefinition? Find(string id) => (_items ??= Load()).GetValueOrDefault(id);

    /// <summary>Every item, ordered by id (the cheat console's <c>items</c> list).</summary>
    public static IReadOnlyList<ItemDefinition> All => [.. (_items ??= Load()).Values.OrderBy(i => i.Id, StringComparer.Ordinal)];

    private static Dictionary<string, ItemDefinition> Load()
    {
        var items = new Dictionary<string, ItemDefinition>();
        foreach (var folder in Folders)
        {
            foreach (var file in ResourceLoader.ListDirectory(folder).Where(f => f.EndsWith(".tres", StringComparison.Ordinal)))
            {
                if (ResourceLoader.Load($"{folder}/{file}") is ItemResource resource)
                {
                    var item = ContentMapper.ToItem(resource);
                    items.TryAdd(item.Id, item);
                }
            }
        }

        return items;
    }
}
