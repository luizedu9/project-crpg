using Crpg.Core.Grid;

namespace Crpg.Core.Tests.Grid;

/// <summary>Builds maps from ASCII rows for readable tests.</summary>
public static class TestMap
{
    /// <summary>
    /// <c>.</c> floor, <c>#</c> wall (not walkable, blocks sight), <c>~</c> chasm (not walkable, see-through),
    /// <c>|</c> glass (walkable, blocks sight), <c>,</c> wet floor; ground states and area effects on floor (Rulebook §4.9):
    /// <c>%</c> rubble, <c>&amp;</c> oil, <c>*</c> burning, <c>=</c> ice, <c>+</c> smoke, <c>!</c> darkness — each
    /// recorded as a marker of its character; any letter is floor recorded as a marker.
    /// </summary>
    public static ParsedMap Parse(params string[] rows)
    {
        var height = rows.Length;
        var width = rows[0].Length;
        var cells = new List<CellFlags>(width * height);
        var markers = new Dictionary<char, List<GridPos>>();
        for (var y = 0; y < height; y++)
        {
            if (rows[y].Length != width)
            {
                throw new ArgumentException($"Row {y} has length {rows[y].Length}, expected {width}.");
            }

            for (var x = 0; x < width; x++)
            {
                var c = rows[y][x];
                cells.Add(ToFlags(c));
                if (char.IsLetter(c) || Floors.Contains(c))
                {
                    markers.TryAdd(c, []);
                    markers[c].Add(new GridPos(x, y));
                }
            }
        }

        var readOnly = markers.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<GridPos>)kv.Value);
        return new ParsedMap(new GridMap(width, height, cells), readOnly);
    }

    /// <summary>Marker characters that are floor with something on it.</summary>
    public const string Floors = ",%&*=+!";

    /// <summary>An open map of the given size with no obstacles.</summary>
    public static GridMap Open(int width, int height) =>
        new(width, height, Enumerable.Repeat(CellFlags.Walkable, width * height).ToList());

    private static CellFlags ToFlags(char c) => c switch
    {
        '#' => CellFlags.BlocksSight,
        '~' => CellFlags.None,
        '|' => CellFlags.Walkable | CellFlags.BlocksSight,
        _ when c == '.' || Floors.Contains(c) => CellFlags.Walkable,
        _ when char.IsLetter(c) => CellFlags.Walkable,
        _ => throw new ArgumentException($"Unknown map character '{c}'."),
    };
}
