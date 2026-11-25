using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// The party's walk when players are AI (demo / headless runs, EXPLORATION_SPEC §2): the first living party member leads
/// toward the nearest living enemy, so a combat starts sooner or later.
/// </summary>
public static class ExplorationBrain
{
    /// <summary>
    /// An <see cref="ExploreMoveCommand"/> to the free reachable cell nearest the nearest enemy (then cheapest, then row by
    /// row); null when not exploring or when no cell gets closer than the leader is.
    /// </summary>
    public static ExploreMoveCommand? ChooseNext(BattleEngine engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        var state = engine.State;
        if (state.Phase != BattlePhase.Exploring
            || state.Units.FirstOrDefault(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player) is not { } leader)
        {
            return null;
        }

        var target = state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Enemy)
            .OrderBy(u => Octagonal.Distance(u.Position, leader.Position))
            .FirstOrDefault();
        if (target is null)
        {
            return null;
        }

        var area = engine.GetExploreReachable(leader.Id);
        var best = area.Cells
            .Where(c => state.UnitAt(c) is null)
            .OrderBy(c => Octagonal.Distance(c, target.Position))
            .ThenBy(area.CostTo)
            .ThenBy(c => c.Y)
            .ThenBy(c => c.X)
            .Cast<GridPos?>()
            .FirstOrDefault();
        return best is { } cell
            && Octagonal.Distance(cell, target.Position) < Octagonal.Distance(leader.Position, target.Position)
                ? new ExploreMoveCommand(leader.Id, cell)
                : null;
    }
}
