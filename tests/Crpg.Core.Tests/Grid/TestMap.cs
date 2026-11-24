using Crpg.Core.Grid;

namespace Crpg.Core.Tests.Grid;

/// <summary>Builds maps from ASCII rows for readable tests.</summary>
public static class TestMap
{
    /// <summary>
    /// <c>.</c> floor, <c>#</c> wall (not walkable, blocks sight), <c>~</c> chasm (not walkable, see-through),
    /// <c>|</c> glass (walkable, blocks sight), <c>,</c> wet floor (recorded as marker ','); any letter is floor
    /// recorded as a marker.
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
                if (char.IsLetter(c) || c == ',')
                {
                    markers.TryAdd(c, []);
                    markers[c].Add(new GridPos(x, y));
                }
            }
        }

        var readOnly = markers.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<GridPos>)kv.Value);
        return new ParsedMap(new GridMap(width, height, cells), readOnly);
    }

    /// <summary>An open map of the given size with no obstacles.</summary>
    public static GridMap Open(int width, int height) =>
        new(width, height, Enumerable.Repeat(CellFlags.Walkable, width * height).ToList());

    private static CellFlags ToFlags(char c) => c switch
    {
        '#' => CellFlags.BlocksSight,
        '~' => CellFlags.None,
        '|' => CellFlags.Walkable | CellFlags.BlocksSight,
        '.' or ',' => CellFlags.Walkable,
        _ when char.IsLetter(c) => CellFlags.Walkable,
        _ => throw new ArgumentException($"Unknown map character '{c}'."),
    };
}
