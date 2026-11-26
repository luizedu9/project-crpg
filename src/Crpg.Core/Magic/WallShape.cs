using Crpg.Core.Battle;
using Crpg.Core.Grid;

namespace Crpg.Core.Magic;

/// <summary>
/// Where a wall goes (Rulebook §12.4). The caster clicks one of its 4 straight neighbours; the wall covers that cell and
/// the two cells beside it, across the facing direction:
/// <code>
/// . W
/// U W   ← clicked
/// . W
/// </code>
/// </summary>
public static class WallShape
{
    /// <summary>
    /// The wall's cells (clicked cell first, then its two sides) when <paramref name="clicked"/> is a straight neighbour
    /// of <paramref name="caster"/>; null otherwise (diagonals, farther cells, the caster's own cell).
    /// </summary>
    public static IReadOnlyList<GridPos>? Cells(GridPos caster, GridPos clicked)
    {
        var dx = clicked.X - caster.X;
        var dy = clicked.Y - caster.Y;
        if (Math.Abs(dx) + Math.Abs(dy) != 1)
        {
            return null;
        }

        return [clicked, clicked.Offset(-dy, dx), clicked.Offset(dy, -dx)];
    }

    /// <summary>
    /// The cells of the wall that can hold ice now: inside the map, walkable (not a wall, chasm or another Cryo Barrier) and
    /// with no living unit. Empty when none (or the click is not a straight neighbour).
    /// </summary>
    internal static IReadOnlyList<GridPos> FreeCells(BattleState state, GridPos caster, GridPos clicked) =>
        (Cells(caster, clicked) ?? [])
            .Where(c => state.Map.IsWalkable(c) && state.UnitAt(c) is null)
            .ToList();
}
