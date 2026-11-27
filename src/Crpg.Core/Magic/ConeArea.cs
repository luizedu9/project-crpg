using Crpg.Core.Grid;

namespace Crpg.Core.Magic;

/// <summary>
/// A cone from the caster toward the clicked cell (snapped to the 8 directions; Rulebook §4.7): every cell within
/// octagonal distance <paramref name="Radius"/> of the caster whose offset is at most <see cref="HalfAngleDegrees"/>
/// (atan ½, plus <see cref="ToleranceDegrees"/>) off the direction — a 53.13° cone, as wide as it is long. The caster's
/// cell is never in it. Radius 3: 7 cells straight, 6 diagonal. Cells in the caster's sight only.
/// </summary>
public sealed record ConeArea(int Radius) : SpellArea
{
    /// <summary>Half the cone's angle, atan(1/2) ≈ 26.565°.</summary>
    public static readonly double HalfAngleDegrees = Math.Atan(0.5) * 180 / Math.PI;

    /// <summary>Slack that keeps the boundary cells (e.g. offset (2, 1) on a straight cone), which sit exactly on the edge.</summary>
    public const double ToleranceDegrees = 0.02;

    /// <inheritdoc />
    public override IReadOnlyList<GridPos> Cells(GridMap map, GridPos caster, GridPos clicked)
    {
        var (ux, uy) = GridDirection.Snap(caster, clicked);
        var cells = new List<GridPos>();
        for (var dy = -Radius; dy <= Radius; dy++)
        {
            for (var dx = -Radius; dx <= Radius; dx++)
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
    /// The cone's far edge among <paramref name="cells"/> (its cells, from <see cref="Cells"/>): those at distance
    /// <see cref="Radius"/> from <paramref name="caster"/>, nearest the center line first (ties: row, then column) —
    /// where Tidal Wave's water lands (Rulebook §13).
    /// </summary>
    public IReadOnlyList<GridPos> FarEdge(GridPos caster, GridPos clicked, IEnumerable<GridPos> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        var (ux, uy) = GridDirection.Snap(caster, clicked);
        return cells
            .Where(c => Octagonal.Distance(caster, c) == Radius)
            .OrderBy(c => Math.Abs(((c.X - caster.X) * uy) - ((c.Y - caster.Y) * ux)))
            .ThenBy(c => c.Y)
            .ThenBy(c => c.X)
            .ToList();
    }

    /// <summary>Not the origin, within <see cref="Radius"/> (octagonal), and within the half angle of (ux, uy).</summary>
    private bool InCone(int dx, int dy, int ux, int uy)
    {
        if ((dx == 0 && dy == 0) || Octagonal.Distance(new GridPos(0, 0), new GridPos(dx, dy)) > Radius)
        {
            return false;
        }

        double dot = (dx * ux) + (dy * uy);
        double cross = (dx * uy) - (dy * ux);
        var angle = Math.Atan2(Math.Abs(cross), dot) * 180 / Math.PI;
        return angle <= HalfAngleDegrees + ToleranceDegrees;
    }
}
