namespace Crpg.Core.Grid;

/// <summary>Line of sight between cell centers using a supercover line (spec §3.6). Units never block sight.</summary>
public static class LineOfSight
{
    /// <summary>
    /// Every cell the segment between the two cell centers touches, in order from <paramref name="from"/>
    /// to <paramref name="to"/> (both included). When the segment passes exactly through a cell corner,
    /// both side cells are included, so the set of cells is symmetric.
    /// </summary>
    public static IReadOnlyList<GridPos> SupercoverLine(GridPos from, GridPos to)
    {
        int nx = Math.Abs(to.X - from.X), ny = Math.Abs(to.Y - from.Y);
        int sx = Math.Sign(to.X - from.X), sy = Math.Sign(to.Y - from.Y);
        var cells = new List<GridPos> { from };
        var current = from;
        for (int ix = 0, iy = 0; ix < nx || iy < ny;)
        {
            // Compares when the segment crosses the next vertical vs. horizontal cell border (scaled by 2·nx·ny).
            var decision = ((1L + (2L * ix)) * ny) - ((1L + (2L * iy)) * nx);
            if (decision == 0)
            {
                cells.Add(current.Offset(sx, 0));
                cells.Add(current.Offset(0, sy));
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

            cells.Add(current);
        }

        return cells;
    }

    /// <summary>
    /// True when no cell strictly between <paramref name="from"/> and <paramref name="to"/> on the supercover
    /// line blocks sight. Both cells must be inside the map.
    /// </summary>
    public static bool HasLineOfSight(GridMap map, GridPos from, GridPos to)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (!map.Contains(from) || !map.Contains(to))
        {
            throw new ArgumentOutOfRangeException(nameof(to), $"Both cells must be inside the map: {from} → {to}.");
        }

        var line = SupercoverLine(from, to);
        for (var i = 1; i < line.Count - 1; i++)
        {
            if (map.BlocksSight(line[i]))
            {
                return false;
            }
        }

        return true;
    }
}
