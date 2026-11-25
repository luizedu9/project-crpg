using Crpg.Core.Exploration;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Rule steps of exploration (EXPLORATION_SPEC §1.2–§1.4) on the state; the executor records the events.</summary>
internal static class ExplorationSteps
{
    /// <summary>The party in walking order: <paramref name="leader"/>, then the other living player units in placement order.</summary>
    internal static IReadOnlyList<Unit> Party(BattleState state, Unit leader) =>
        [leader, .. state.Units.Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player && u.Id != leader.Id)];

    /// <summary>Enemies outside the combat (all of them while exploring), living, in placement order.</summary>
    internal static IEnumerable<Unit> Bystanders(BattleState state) =>
        state.Units.Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Enemy && !state.IsCombatant(u.Id));

    /// <summary>The first player unit (placement order) that <paramref name="eye"/> sees now, or null.</summary>
    internal static Unit? SeenBy(BattleState state, Unit eye) =>
        state.Units.FirstOrDefault(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player
            && VisionCone.Sees(state.Map, eye.Position, eye.Facing, u.Position, state.Rules.Exploration));

    /// <summary>The first bystander (placement order) that sees a living player unit, with that unit; null when none does.</summary>
    internal static (Unit Spotter, Unit Seen)? FindSpotter(BattleState state)
    {
        foreach (var enemy in Bystanders(state))
        {
            if (SeenBy(state, enemy) is { } seen)
            {
                return (enemy, seen);
            }
        }

        return null;
    }

    /// <summary>
    /// Who fights when <paramref name="spotter"/> sees the party: every living player unit, the spotter and each
    /// bystander within <see cref="ExplorationRules.JoinRadius"/> of it — in placement order.
    /// </summary>
    internal static IReadOnlyList<Unit> Combatants(BattleState state, Unit spotter)
    {
        var radius = state.Rules.Exploration.JoinRadius;
        var near = Bystanders(state)
            .Where(u => u.Id == spotter.Id || Octagonal.Distance(u.Position, spotter.Position) <= radius)
            .Select(u => u.Id)
            .ToHashSet();
        return state.Units
            .Where(u => u.IsAlive && !u.IsObject && (u.Faction == Faction.Player || near.Contains(u.Id)))
            .ToList();
    }

    /// <summary>Bystanders that join the running combat now: they see a player unit or lost HP since they were left out.</summary>
    internal static IReadOnlyList<Unit> Joiners(BattleState state) => Bystanders(state)
        .Where(u => SeenBy(state, u) is not null
            || (state.BystanderHp.TryGetValue(u.Id, out var hp) && u.Hp < hp))
        .ToList();

    /// <summary>
    /// The leader's exploration area: every cell it can walk to, with no movement limit; only units outside the party
    /// block (party members swap places with it).
    /// </summary>
    internal static ReachableArea Reachable(BattleState state, Unit leader) => new Pathfinder(state.Map).FindReachable(
        leader.Position,
        state.Map.Width * state.Map.Height * 2,
        cell => state.UnitAt(cell) is { } other && (other.Faction != Faction.Player || other.IsObject));

    /// <summary>
    /// One lockstep tick (EXPLORATION_SPEC §1.2), a snake: the leader steps to <paramref name="leaderNext"/> (null = it
    /// stopped; a party member there swaps into the leader's cell); then each follower whose unit ahead moved steps into
    /// the exact cell that unit left — so the line walks the leader's cells. A follower out of line (not one legal step
    /// from that cell, e.g. after a combat) walks the shortest free path toward it instead. When the unit ahead stood
    /// still, a follower walks to its slot on <paramref name="trail"/> (the leader's cells, oldest first: follower i's slot
    /// is i cells behind the leader), or closes up to the unit ahead when the trail is too short. Returns whether anyone
    /// moved; <paramref name="trail"/> gets the leader's new cell.
    /// </summary>
    internal static bool Tick(BattleState state, IReadOnlyList<Unit> party, GridPos? leaderNext, List<GridPos> trail)
    {
        var before = party.ToDictionary(u => u.Id, u => u.Position);
        var moved = new HashSet<UnitId>();
        if (leaderNext is { } next)
        {
            var leader = party[0];
            if (state.UnitAt(next) is { } swapped && swapped.Id != leader.Id)
            {
                swapped.Position = leader.Position;
                moved.Add(swapped.Id);
            }

            leader.Position = next;
            moved.Add(leader.Id);
            trail.Add(next);
        }

        for (var i = 1; i < party.Count; i++)
        {
            var follower = party[i];
            var ahead = party[i - 1];
            if (moved.Contains(follower.Id))
            {
                continue;
            }

            GridPos? step;
            if (ahead.Position != before[ahead.Id])
            {
                var left = before[ahead.Id]; // the cell the unit ahead just left: the trail
                step = IsStep(state, follower.Position, left) ? left : StepToward(state, follower, left);
            }
            else if (trail.Count - 1 - i >= 0 && trail[trail.Count - 1 - i] is var slot && slot != follower.Position)
            {
                step = IsStep(state, follower.Position, slot) ? slot : StepToward(state, follower, slot);
            }
            else
            {
                step = Chebyshev(follower.Position, ahead.Position) > 1 && trail.Count - 1 - i < 0
                    ? StepToward(state, follower, ahead.Position)
                    : null;
            }

            if (step is { } cell && state.UnitAt(cell) is null)
            {
                follower.Position = cell;
                moved.Add(follower.Id);
            }
        }

        return moved.Count > 0;
    }

    /// <summary>Whether <paramref name="to"/> is one legal walking step from <paramref name="from"/> (spec §3.3).</summary>
    private static bool IsStep(BattleState state, GridPos from, GridPos to) =>
        Chebyshev(from, to) == 1 && GridDirection.CanStep(state.Map, from, to.X - from.X, to.Y - from.Y);

    /// <summary>The first cell of the shortest path toward <paramref name="target"/> (other units block, the target itself doesn't); null = none.</summary>
    private static GridPos? StepToward(BattleState state, Unit unit, GridPos target)
    {
        var path = new Pathfinder(state.Map).FindPath(
            unit.Position,
            target,
            state.Rules.Exploration.FollowerSearchCost,
            cell => cell != target && state.UnitAt(cell) is { } other && other.Id != unit.Id);
        return path is { Cells.Count: >= 2 } ? path.Cells[1] : null;
    }

    private static int Chebyshev(GridPos a, GridPos b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
}
