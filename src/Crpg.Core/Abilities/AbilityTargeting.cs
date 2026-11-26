using Crpg.Core.Grid;

namespace Crpg.Core.Abilities;

/// <summary>Range checks for abilities, using octagonal distance only (Rulebook §4.2, PROJECT_SPEC §4.2).</summary>
public static class AbilityTargeting
{
    /// <summary>True when the octagonal distance from <paramref name="from"/> to <paramref name="to"/> is within the ability's range.</summary>
    public static bool IsInRange(AbilityDefinition ability, GridPos from, GridPos to)
    {
        ArgumentNullException.ThrowIfNull(ability);
        var distance = Octagonal.Distance(from, to);
        return distance >= ability.MinRange && distance <= ability.MaxRange;
    }

    /// <summary>Every map cell within range of <paramref name="from"/>, row by row; ignores LOS and units.</summary>
    public static IReadOnlyList<GridPos> RangeCells(GridMap map, AbilityDefinition ability, GridPos from)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(ability);
        var cells = new List<GridPos>();
        var reach = ability.MaxRange;
        for (var y = Math.Max(0, from.Y - reach); y <= Math.Min(map.Height - 1, from.Y + reach); y++)
        {
            for (var x = Math.Max(0, from.X - reach); x <= Math.Min(map.Width - 1, from.X + reach); x++)
            {
                var cell = new GridPos(x, y);
                if (IsInRange(ability, from, cell))
                {
                    cells.Add(cell);
                }
            }
        }

        return cells;
    }
}
