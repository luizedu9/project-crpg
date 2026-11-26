namespace Crpg.Core.Grid;

/// <summary>The 8 grid directions (Rulebook §10 push line).</summary>
public static class GridDirection
{
    /// <summary>
    /// The step (dx, dy ∈ {−1, 0, 1}) of the 8-direction closest to the line from <paramref name="from"/> to
    /// <paramref name="to"/>. For neighbours it is exactly the step between them. Ties round to the diagonal.
    /// </summary>
    public static (int Dx, int Dy) Snap(GridPos from, GridPos to)
    {
        int dx = to.X - from.X, dy = to.Y - from.Y;
        if (dx == 0 && dy == 0)
        {
            throw new ArgumentException($"No direction from a cell to itself {from}.", nameof(to));
        }

        int ax = Math.Abs(dx), ay = Math.Abs(dy);

        // tan(22.5°) ≈ 0.4142: below it the line is closer to the axis than to the diagonal.
        const double tan22 = 0.41421356237309503;
        var sx = ay <= ax * tan22 ? Math.Sign(dx) : ax <= ay * tan22 ? 0 : Math.Sign(dx);
        var sy = ax <= ay * tan22 ? Math.Sign(dy) : ay <= ax * tan22 ? 0 : Math.Sign(dy);
        return (sx, sy);
    }

    /// <summary>
    /// True when a single step (<paramref name="dx"/>, <paramref name="dy"/>) from <paramref name="from"/> is allowed
    /// by the walking rules: the destination is walkable and a diagonal does not cut a corner (Rulebook §4.2).
    /// Units are not considered.
    /// </summary>
    public static bool CanStep(GridMap map, GridPos from, int dx, int dy)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (!map.IsWalkable(from.Offset(dx, dy)))
        {
            return false;
        }

        return dx == 0 || dy == 0 || (map.IsWalkable(from.Offset(dx, 0)) && map.IsWalkable(from.Offset(0, dy)));
    }
}
