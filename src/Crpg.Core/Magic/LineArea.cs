using Crpg.Core.Grid;

namespace Crpg.Core.Magic;

/// <summary>
/// A straight line from the caster toward the clicked cell (snapped to the 8 directions; Tidal Wave, Rulebook §13): up to
/// <paramref name="Length"/> cells, not the caster's, stopping before a cell that isn't walkable (a wall, a Cryo Barrier, a
/// chasm) or a cut corner, or the map edge. Unlike <see cref="Visible"/> areas, the cells come in line order, nearest first.
/// </summary>
public sealed record LineArea(int Length) : SpellArea
{
    /// <inheritdoc />
    public override IReadOnlyList<GridPos> Cells(GridMap map, GridPos caster, GridPos clicked)
    {
        ArgumentNullException.ThrowIfNull(map);
        var (dx, dy) = GridDirection.Snap(caster, clicked);
        var cells = new List<GridPos>();
        var current = caster;
        while (cells.Count < Length && GridDirection.CanStep(map, current, dx, dy))
        {
            current = current.Offset(dx, dy);
            cells.Add(current);
        }

        return cells;
    }
}
