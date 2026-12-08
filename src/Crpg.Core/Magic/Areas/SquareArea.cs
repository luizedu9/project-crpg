using Crpg.Core.Grid;

namespace Crpg.Core.Magic;

/// <summary>
/// Square 2 (Rulebook §4.7): a 2×2 block with the clicked cell as one corner, extending toward the caster. On an axis
/// where the caster is level with the clicked cell, it extends to the side 90° clockwise from the caster → target
/// direction; on the caster's own cell, east and south. Cells in the clicked cell's sight.
/// </summary>
public sealed record SquareArea : SpellArea
{
    /// <inheritdoc />
    public override IReadOnlyList<GridPos> Cells(GridMap map, GridPos caster, GridPos clicked)
    {
        var (sx, sy) = Extent(caster, clicked);
        return Visible(map, clicked, [clicked, clicked.Offset(sx, 0), clicked.Offset(0, sy), clicked.Offset(sx, sy)]);
    }

    /// <summary>The block's direction from the clicked corner on each axis (−1 or +1).</summary>
    internal static (int Sx, int Sy) Extent(GridPos caster, GridPos clicked)
    {
        // toward the caster on each axis
        var sx = Math.Sign(caster.X - clicked.X);
        var sy = Math.Sign(caster.Y - clicked.Y);
        if (sx == 0 && sy == 0)
        {
            return (1, 1);
        }

        // level on one axis: 90° clockwise of the caster → target direction (screen axes, y down): (dx, dy) → (−dy, dx)
        var (dx, dy) = (-sx, -sy);
        return (sx == 0 ? -dy : sx, sy == 0 ? dx : sy);
    }
}
