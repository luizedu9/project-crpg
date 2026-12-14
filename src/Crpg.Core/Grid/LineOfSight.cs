namespace Crpg.Core.Grid;

/// <summary>
/// Line of sight between cell centers using a supercover line (Rulebook §4.5). Units never block sight. Where the line
/// passes exactly through a cell corner it squeezes between the two side cells and is blocked only if <b>both</b> block
/// sight (permissive corners — you can see and attack past a single wall corner).
/// </summary>
public static class LineOfSight
{
    /// <summary>
    /// Every cell the segment between the two cell centers touches, in order from <paramref name="from"/>
    /// to <paramref name="to"/> (both included). When the segment passes exactly through a cell corner,
    /// both side cells are included, so the set of cells is symmetric.
    /// </summary>
    public static IReadOnlyList<GridPos> SupercoverLine(GridPos from, GridPos to)
    {
        var cells = new List<GridPos> { from };
        foreach (var step in Steps(from, to))
        {
            if (step.Corner is { } corner)
            {
                cells.Add(corner.A);
                cells.Add(corner.B);
            }

            cells.Add(step.Cell);
        }

        return cells;
    }

    /// <summary>
    /// True when nothing strictly between <paramref name="from"/> and <paramref name="to"/> blocks sight: no crossed
    /// cell blocks it, and no corner the line passes through has <b>both</b> side cells blocking it. Both cells must be
    /// inside the map.
    /// </summary>
    public static bool HasLineOfSight(GridMap map, GridPos from, GridPos to) => FirstBlocker(map, from, to) is null;

    /// <summary>
    /// The first cell from <paramref name="from"/> that blocks the sight line to <paramref name="to"/>, or null when it
    /// is clear (same rule as <see cref="HasLineOfSight"/>). A blocked corner returns its first side cell: the line
    /// touches it exactly at that corner. Both cells must be inside the map.
    /// </summary>
    public static GridPos? FirstBlocker(GridMap map, GridPos from, GridPos to)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (!map.Contains(from) || !map.Contains(to))
        {
            throw new ArgumentOutOfRangeException(nameof(to), $"Both cells must be inside the map: {from} → {to}.");
        }

        foreach (var step in Steps(from, to))
        {
            if (step.Corner is { } corner && map.BlocksSight(corner.A) && map.BlocksSight(corner.B))
            {
                return corner.A;
            }

            if (step.Cell != to && map.BlocksSight(step.Cell))
            {
                return step.Cell;
            }
        }

        return null;
    }

    /// <summary>
    /// A thin ray (Lightning Bolt, Rulebook §4.7): the cells a straight segment from <paramref name="from"/>'s center
    /// through <paramref name="toward"/>'s center enters, at any angle and beyond <paramref name="toward"/>, nearest first,
    /// one cell per step (through a corner it goes straight to the diagonal cell). It takes every cell within
    /// <paramref name="length"/> of <paramref name="from"/> (octagonal distance, a radius) and stops before the map edge,
    /// a cell that isn't walkable (a wall, a Stone Wall, a chasm), or a corner whose two side cells both block sight.
    /// Empty when <paramref name="toward"/> is <paramref name="from"/>.
    /// </summary>
    public static IReadOnlyList<GridPos> Ray(GridMap map, GridPos from, GridPos toward, int length)
    {
        ArgumentNullException.ThrowIfNull(map);
        var (dx, dy) = (toward.X - from.X, toward.Y - from.Y);
        var cells = new List<GridPos>();
        if ((dx, dy) == (0, 0) || length <= 0)
        {
            return cells;
        }

        var scale = (2 * length / Math.Max(Math.Abs(dx), Math.Abs(dy))) + 2; // a far point on the same ray
        var far = new GridPos(from.X + (dx * scale), from.Y + (dy * scale));
        foreach (var (cell, corner) in Steps(from, far))
        {
            if (Octagonal.Distance(from, cell) > length || !map.Contains(cell) || !map.IsWalkable(cell)
                || (corner is { } c && map.Contains(c.A) && map.Contains(c.B) && map.BlocksSight(c.A) && map.BlocksSight(c.B)))
            {
                break;
            }

            cells.Add(cell);
        }

        return cells;
    }

    /// <summary>
    /// Walks the segment cell by cell. Each step enters <c>Cell</c>; when it does so exactly through a corner,
    /// <c>Corner</c> holds the two side cells the segment touches on the way.
    /// </summary>
    private static IEnumerable<(GridPos Cell, (GridPos A, GridPos B)? Corner)> Steps(GridPos from, GridPos to)
    {
        int nx = Math.Abs(to.X - from.X), ny = Math.Abs(to.Y - from.Y);
        int sx = Math.Sign(to.X - from.X), sy = Math.Sign(to.Y - from.Y);
        var current = from;
        for (int ix = 0, iy = 0; ix < nx || iy < ny;)
        {
            // Compares when the segment crosses the next vertical vs. horizontal cell border (scaled by 2·nx·ny).
            var decision = ((1L + (2L * ix)) * ny) - ((1L + (2L * iy)) * nx);
            (GridPos, GridPos)? corner = null;
            if (decision == 0)
            {
                corner = (current.Offset(sx, 0), current.Offset(0, sy));
                current = current.Offset(sx, sy);
                ix++;
                iy++;
            }
            else if (decision < 0)
            {
                current = current.Offset(sx, 0);
                ix++;
            }
            else
            {
                current = current.Offset(0, sy);
                iy++;
            }

            yield return (current, corner);
        }
    }
}
