using Crpg.Core.Grid;

namespace Crpg.Core.Exploration;

/// <summary>
/// The area a running fight pulls units into (PROJECT_SPEC §3.15.4, debug view): the union of the combat ranges of all
/// its fighters — exactly where the join rule reaches.
/// </summary>
public static class CombatRange
{
    /// <summary>
    /// Every map cell within <paramref name="radius"/> (octagonal) of one of <paramref name="fighters"/>, row by row;
    /// empty without fighters.
    /// </summary>
    public static IReadOnlyList<GridPos> Cells(GridMap map, IEnumerable<GridPos> fighters, int radius)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(fighters);
        var cells = new HashSet<GridPos>();
        foreach (var center in fighters.Distinct())
        {
            for (var y = center.Y - radius; y <= center.Y + radius; y++)
            {
                for (var x = center.X - radius; x <= center.X + radius; x++)
                {
                    var cell = new GridPos(x, y);
                    if (map.Contains(cell) && Octagonal.Distance(center, cell) <= radius)
                    {
                        cells.Add(cell);
                    }
                }
            }
        }

        return cells.OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
    }
}
