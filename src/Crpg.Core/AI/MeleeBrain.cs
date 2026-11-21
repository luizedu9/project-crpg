using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// Melee brain (spec §3.11): attack the lowest-HP enemy in range; otherwise walk the cheapest path toward the best
/// cell adjacent to the nearest enemy — nearest by path cost, not distance — then attack if possible. No retreat.
/// </summary>
public sealed class MeleeBrain : IAiBrain
{
    /// <inheritdoc />
    public ICommand ChooseNext(AiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var self = context.Self;
        if (self.Resources.Actions < 1)
        {
            return new EndTurnCommand(self.Id);
        }

        return AiTactics.BestAttack(context, self) ?? Approach(context, self) ?? new EndTurnCommand(self.Id);
    }

    private static ICommand? Approach(AiContext context, Unit self)
    {
        var area = context.ReachableIgnoringBudget();
        var goals = AiTactics.Enemies(context, self)
            .SelectMany(enemy => Neighbours(context.State.Map, enemy.Position)
                .Where(area.CanReach)
                .Select(cell => (Enemy: enemy, Cell: cell, Cost: area.CostTo(cell))))
            .OrderBy(g => g.Cost)
            .ThenBy(g => g.Enemy.Hp)
            .ThenBy(g => Octagonal.Distance(self.Position, g.Enemy.Position))
            .ThenByCell(g => g.Cell)
            .ToList();
        return goals.Count == 0 ? null : AiTactics.MoveAlong(self, area.PathTo(goals[0].Cell));
    }

    private static IEnumerable<GridPos> Neighbours(GridMap map, GridPos center)
    {
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                var cell = center.Offset(dx, dy);
                if ((dx != 0 || dy != 0) && map.Contains(cell))
                {
                    yield return cell;
                }
            }
        }
    }
}
