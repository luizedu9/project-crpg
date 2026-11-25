using Crpg.Core.Grid;

namespace Crpg.Core.Exploration;

/// <summary>What a unit sees outside combat (EXPLORATION_SPEC §1.3): a cone along its facing, cut by line of sight.</summary>
public static class VisionCone
{
    private const double Epsilon = 1e-9;

    /// <summary>
    /// True when an eye on <paramref name="eye"/> facing <paramref name="facing"/> sees <paramref name="cell"/>: within
    /// <see cref="ExplorationRules.VisionRange"/> (octagonal), within half the <see cref="ExplorationRules.VisionAngle"/>
    /// of the facing (cell centers), and in line of sight (spec §3.6). The eye's own cell is never seen.
    /// </summary>
    public static bool Sees(GridMap map, GridPos eye, Facing facing, GridPos cell, ExplorationRules rules)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(rules);
        if (cell == eye || !map.Contains(cell) || Octagonal.Distance(eye, cell) > rules.VisionRange)
        {
            return false;
        }

        var (fx, fy) = facing.Step();
        double vx = cell.X - eye.X, vy = cell.Y - eye.Y;
        var cos = ((vx * fx) + (vy * fy)) / (Math.Sqrt((vx * vx) + (vy * vy)) * Math.Sqrt((fx * fx) + (fy * fy)));
        return cos >= Math.Cos(rules.VisionAngle / 2 * Math.PI / 180) - Epsilon
            && LineOfSight.HasLineOfSight(map, eye, cell);
    }

    /// <summary>Every cell the eye sees that doesn't block sight itself, row by row (for drawing the cone).</summary>
    public static IReadOnlyList<GridPos> Cells(GridMap map, GridPos eye, Facing facing, ExplorationRules rules)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(rules);
        var range = rules.VisionRange;
        var cells = new List<GridPos>();
        for (var y = eye.Y - range; y <= eye.Y + range; y++)
        {
            for (var x = eye.X - range; x <= eye.X + range; x++)
            {
                var cell = new GridPos(x, y);
                if (map.Contains(cell) && !map.BlocksSight(cell) && Sees(map, eye, facing, cell, rules))
                {
                    cells.Add(cell);
                }
            }
        }

        return cells;
    }
}
