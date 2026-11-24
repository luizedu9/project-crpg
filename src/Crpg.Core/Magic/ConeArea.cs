using Crpg.Core.Grid;

namespace Crpg.Core.Magic;

/// <summary>
/// A cone from the caster toward the clicked cell (snapped to the 8 directions), <paramref name="Length"/> steps long and
/// widening by one cell on each side per step: 1, 3, 5 cells (Cone of Cold: length 3, 9 cells). Diagonal cones are the
/// same shape turned 45°. Cells in the caster's sight only.
/// </summary>
public sealed record ConeArea(int Length) : SpellArea
{
    /// <inheritdoc />
    public override IReadOnlyList<GridPos> Cells(GridMap map, GridPos caster, GridPos clicked)
    {
        var (ux, uy) = GridDirection.Snap(caster, clicked);
        var cells = new List<GridPos>();
        for (var dy = -Length; dy <= Length; dy++)
        {
            for (var dx = -Length; dx <= Length; dx++)
            {
                if (InCone(dx, dy, ux, uy))
                {
                    cells.Add(caster.Offset(dx, dy));
                }
            }
        }

        return Visible(map, caster, cells);
    }

    /// <summary>
    /// Forward distance f (1..Length) and sideways distance l along the direction; in the cone when l ≤ f − 1. Orthogonal:
    /// f along the axis, l across it. Diagonal: f = the larger of the two forward components, l = their difference.
    /// </summary>
    private bool InCone(int dx, int dy, int ux, int uy)
    {
        int forward, side;
        if (ux != 0 && uy != 0)
        {
            int a = dx * ux, b = dy * uy;
            if (a < 0 || b < 0)
            {
                return false;
            }

            (forward, side) = (Math.Max(a, b), Math.Abs(a - b));
        }
        else
        {
            (forward, side) = ux != 0 ? (dx * ux, Math.Abs(dy)) : (dy * uy, Math.Abs(dx));
        }

        return forward >= 1 && forward <= Length && side <= forward - 1;
    }
}
