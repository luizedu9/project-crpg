using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Exploration;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Rule steps of exploration (PROJECT_SPEC §4.7, Rulebook §18) on the state; the executor records the events.</summary>
internal static class ExplorationSteps
{
    /// <summary>
    /// The exploring party in walking order: <paramref name="leader"/>, then the other living player units outside combat
    /// (all of them while exploring; the heroes left out of a running combat, Rulebook §18) in placement order.
    /// </summary>
    internal static IReadOnlyList<Unit> Party(BattleState state, Unit leader) =>
        [leader, .. OutsideHeroes(state).Where(u => u.Id != leader.Id)];

    /// <summary>Living player units outside the combat (all of them while exploring), in placement order.</summary>
    internal static IEnumerable<Unit> OutsideHeroes(BattleState state) =>
        state.Units.Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player && !state.IsCombatant(u.Id));

    /// <summary>Enemies outside the combat (all of them while exploring), living, in placement order.</summary>
    internal static IEnumerable<Unit> Bystanders(BattleState state) =>
        state.Units.Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Enemy && !state.IsCombatant(u.Id));

    /// <summary>The first player unit (placement order) that <paramref name="eye"/> sees now, or null.</summary>
    internal static Unit? SeenBy(BattleState state, Unit eye) =>
        state.Units.FirstOrDefault(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Player
            && VisionCone.Sees(state.Map, eye.Position, eye.Facing, u.Position, state.Rules.Exploration)
            && (!state.IsDark(u.Position) || state.IsDark(eye.Position))); // darkness hides (Rulebook §18)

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
    /// Who fights when <paramref name="spotter"/> sees <paramref name="seen"/> (Rulebook §18): the two of them, then
    /// every unit — enemy or hero — within <see cref="ExplorationRules.JoinRadius"/> (the combat range) of one already in,
    /// spreading until nobody else is in range; placement order. Units farther away keep exploring (Rulebook §18).
    /// </summary>
    internal static IReadOnlyList<Unit> Combatants(BattleState state, Unit spotter, Unit seen) =>
        InOrder(state, Spread(state, [spotter, seen], Outside(state).Where(u => u.Id != spotter.Id && u.Id != seen.Id)));

    /// <summary>
    /// Units outside the running combat that join it now (Rulebook §18): each within the combat range of a unit
    /// in it (spreading through the ones joining), each hero seen by any enemy and each enemy seeing a hero; placement
    /// order.
    /// </summary>
    internal static IReadOnlyList<Unit> Joiners(BattleState state)
    {
        var rules = state.Rules.Exploration;
        var outside = Outside(state).ToList();
        var enemies = state.Units.Where(u => u.IsAlive && !u.IsObject && u.Faction == Faction.Enemy).ToList();
        var seen = outside.Where(u =>
            (u.Faction == Faction.Player
                && enemies.Any(e => VisionCone.Sees(state.Map, e.Position, e.Facing, u.Position, rules)))
            || (u.Faction == Faction.Enemy && SeenBy(state, u) is not null)).ToList();
        var fighters = state.Units.Where(u => u.IsAlive && !u.IsObject && state.IsCombatant(u.Id));
        var joining = Spread(state, [.. fighters, .. seen], outside.Except(seen)).Except(fighters).ToList();
        return InOrder(state, joining);
    }

    /// <summary>Living heroes and enemies outside the combat (everyone while exploring).</summary>
    private static IEnumerable<Unit> Outside(BattleState state) => state.Units.Where(u =>
        u.IsAlive && !u.IsObject && (u.Faction is Faction.Player or Faction.Enemy) && !state.IsCombatant(u.Id));

    /// <summary>
    /// <paramref name="seeds"/>, plus every one of <paramref name="candidates"/> within the combat range of a unit already
    /// in — repeated until nobody else is in range.
    /// </summary>
    private static List<Unit> Spread(BattleState state, IEnumerable<Unit> seeds, IEnumerable<Unit> candidates)
    {
        var radius = state.Rules.Exploration.JoinRadius;
        var inside = seeds.Distinct().ToList();
        var left = candidates.Except(inside).ToList();
        for (var grew = true; grew;)
        {
            var reached = left.Where(u => inside.Any(f => Octagonal.Distance(f.Position, u.Position) <= radius)).ToList();
            grew = reached.Count > 0;
            inside.AddRange(reached);
            left = left.Except(reached).ToList();
        }

        return inside;
    }

    private static IReadOnlyList<Unit> InOrder(BattleState state, IEnumerable<Unit> units)
    {
        var set = units.ToHashSet();
        return state.Units.Where(set.Contains).ToList();
    }

    /// <summary>
    /// The leader's exploration area: every cell it can walk to, with no movement limit; only units outside the party
    /// block (party members swap places with it).
    /// </summary>
    internal static ReachableArea Reachable(BattleState state, Unit leader) => new Pathfinder(state.Map, ignoreGround: true).FindReachable(
        leader.Position,
        state.Map.Width * state.Map.Height * 2,
        cell => state.UnitAt(cell) is { } other
            && (other.Faction != Faction.Player || other.IsObject || state.IsCombatant(other.Id)));

    /// <summary>
    /// One lockstep tick (PROJECT_SPEC §4.7), a snake: the leader steps to <paramref name="leaderNext"/> (null = it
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

    /// <summary>
    /// The patrols' turn on one world tick (Rulebook §18): every bystander enemy and every neutral character with a
    /// patrol radius (townsfolk wander the same way, Rulebook §18) counts its
    /// ticks down (rolled between <see cref="ExplorationRules.PatrolMinTicks"/> and <see cref="ExplorationRules.PatrolMaxTicks"/>);
    /// at 0 it acts on a d6 — 1–3 walks one legal step to a free cell within its radius of <see cref="Unit.Home"/> (a
    /// die picks among them; none: it turns instead), 4–5 turns to a d8 facing (its own facing: the next one clockwise,
    /// <see cref="UnitTurned"/>), 6 waits — then rolls its next countdown. The caller records the steps.
    /// </summary>
    internal static void Patrol(BattleState state, IDiceRoller dice, List<IBattleEvent> turns)
    {
        var rules = state.Rules.Exploration;
        var wanderers = state.Units.Where(u => u.IsAlive && u.IsNeutralCharacter);
        foreach (var unit in Bystanders(state).Concat(wanderers).Where(u => u.PatrolRadius > 0).ToList())
        {
            if (unit.PatrolCountdown < 0)
            {
                unit.PatrolCountdown = Countdown(dice, rules);
            }

            if (--unit.PatrolCountdown > 0)
            {
                continue;
            }

            var action = dice.Roll(6);
            var steps = action <= 3 ? PatrolSteps(state, unit) : [];
            if (steps.Count > 0)
            {
                unit.Position = steps[dice.Roll(steps.Count) - 1];
            }
            else if (action <= 5)
            {
                var facing = (Facing)(dice.Roll(8) - 1);
                unit.Facing = facing == unit.Facing ? (Facing)(((int)facing + 1) % 8) : facing;
                turns.Add(new UnitTurned(unit.Id, unit.Facing));
            }

            unit.PatrolCountdown = Countdown(dice, rules);
        }
    }

    private static int Countdown(IDiceRoller dice, ExplorationRules rules) =>
        rules.PatrolMinTicks + dice.Roll(Math.Max(1, rules.PatrolMaxTicks - rules.PatrolMinTicks + 1)) - 1;

    /// <summary>
    /// The free cells one legal step away that stay within the unit's patrol radius of its home, N first clockwise; a unit
    /// outside its radius (it fought elsewhere) gets the steps that bring it closer to home instead.
    /// </summary>
    private static List<GridPos> PatrolSteps(BattleState state, Unit unit)
    {
        var away = Octagonal.Distance(unit.Home, unit.Position);
        return Enum.GetValues<Facing>()
            .Select(f => unit.Position.Offset(f.Step().Dx, f.Step().Dy))
            .Where(c => IsStep(state, unit.Position, c) && state.UnitAt(c) is null
                && (away > unit.PatrolRadius
                    ? Octagonal.Distance(unit.Home, c) < away
                    : Octagonal.Distance(unit.Home, c) <= unit.PatrolRadius))
            .ToList();
    }

    /// <summary>Whether <paramref name="to"/> is one legal walking step from <paramref name="from"/> (Rulebook §4.2).</summary>
    private static bool IsStep(BattleState state, GridPos from, GridPos to) =>
        Chebyshev(from, to) == 1 && GridDirection.CanStep(state.Map, from, to.X - from.X, to.Y - from.Y);

    /// <summary>The first cell of the shortest path toward <paramref name="target"/> (other units block, the target itself doesn't); null = none.</summary>
    private static GridPos? StepToward(BattleState state, Unit unit, GridPos target)
    {
        var path = new Pathfinder(state.Map, ignoreGround: true).FindPath(
            unit.Position,
            target,
            state.Rules.Exploration.FollowerSearchCost,
            cell => cell != target && state.UnitAt(cell) is { } other && other.Id != unit.Id);
        return path is { Cells.Count: >= 2 } ? path.Cells[1] : null;
    }

    private static int Chebyshev(GridPos a, GridPos b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
}
