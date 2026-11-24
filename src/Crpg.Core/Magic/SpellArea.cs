using Crpg.Core.Grid;

namespace Crpg.Core.Magic;

/// <summary>
/// An area of effect (MAGIC_SPEC §7.21): the cells a spell hits from the caster's cell and the clicked cell. Cells
/// outside the map are dropped, and so are cells a wall hides from the area's origin (line of sight).
/// </summary>
public abstract record SpellArea
{
    /// <summary>The cells hit, row by row, when <paramref name="caster"/> targets <paramref name="clicked"/>.</summary>
    public abstract IReadOnlyList<GridPos> Cells(GridMap map, GridPos caster, GridPos clicked);

    /// <summary>Keeps the cells inside the map and in sight of <paramref name="origin"/> (the origin itself always).</summary>
    protected static IReadOnlyList<GridPos> Visible(GridMap map, GridPos origin, IEnumerable<GridPos> cells)
    {
        ArgumentNullException.ThrowIfNull(map);
        return cells
            .Where(c => map.Contains(c) && (c == origin || LineOfSight.HasLineOfSight(map, origin, c)))
            .Distinct()
            .OrderBy(c => c.Y)
            .ThenBy(c => c.X)
            .ToList();
    }
}
