using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// The party's walk when players are AI (demo / headless runs, PROJECT_SPEC §3.15.8): the first living party member leads
/// toward the nearest living enemy, so a combat starts sooner or later.
/// </summary>
public static class ExplorationBrain
{
    /// <summary>
    /// The next <see cref="WorldTickCommand"/>: the first living hero outside combat leads toward the free reachable cell
    /// nearest the nearest enemy — during a combat, the nearest enemy fighting (PROJECT_SPEC §3.15.7) — then cheapest,
    /// then row by row; standing (no destination) when no cell gets closer. During a combat with every hero in it: a
    /// patrol-only tick. Null outside an exploration encounter's play.
    /// </summary>
    public static WorldTickCommand? ChooseNext(BattleEngine engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        var state = engine.State;
        var fighting = state.Phase == BattlePhase.InProgress;
        if (state.Mode != BattleMode.Exploration || (state.Phase != BattlePhase.Exploring && !fighting)
            || state.Units.FirstOrDefault(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player) is not { } hero)
        {
            return null;
        }

        if (state.Units.FirstOrDefault(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player
                && !state.IsCombatant(u.Id)) is not { } leader)
        {
            return new WorldTickCommand(hero.Id); // everyone fights: the clock only moves the patrols
        }

        var target = state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Enemy && (!fighting || state.IsCombatant(u.Id)))
            .OrderBy(u => Octagonal.Distance(u.Position, leader.Position))
            .FirstOrDefault();
        if (target is null)
        {
            return new WorldTickCommand(leader.Id);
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
                ? new WorldTickCommand(leader.Id, cell)
                : new WorldTickCommand(leader.Id);
    }
}
