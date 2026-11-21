using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// Ranged brain (spec §3.11): attack if a target is in range with LOS; otherwise move to the reachable cell that gives
/// range + LOS, preferring (1) least movement spent, (2) farthest from enemies; if none this turn, approach the
/// cheapest such cell. No retreat after shooting.
/// </summary>
public sealed class RangedBrain : IAiBrain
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

        return AiTactics.BestAttack(context, self)
            ?? Reposition(context, self)
            ?? Approach(context, self)
            ?? new EndTurnCommand(self.Id);
    }

    private static ICommand? Reposition(AiContext context, Unit self)
    {
        var area = context.Reachable();
        var best = FiringCells(context, self, area).FirstOrDefault();
        return best is { } cell ? new MoveCommand(self.Id, cell) : null;
    }

    private static ICommand? Approach(AiContext context, Unit self)
    {
        var area = context.ReachableIgnoringBudget();
        var best = FiringCells(context, self, area).FirstOrDefault();
        return best is { } cell ? AiTactics.MoveAlong(self, area.PathTo(cell)) : null;
    }

    /// <summary>Cells of <paramref name="area"/> to fire from, best first: cheapest, then farthest from enemies, then by cell.</summary>
    private static IEnumerable<GridPos?> FiringCells(AiContext context, Unit self, ReachableArea area) =>
        area.Cells
            .Where(cell => AiTactics.CanAttackFrom(context, self, cell))
            .OrderBy(area.CostTo)
            .ThenByDescending(cell => AiTactics.DistanceToNearestEnemy(context, self, cell))
            .ThenByCell(cell => cell)
            .Select(cell => (GridPos?)cell);
}
