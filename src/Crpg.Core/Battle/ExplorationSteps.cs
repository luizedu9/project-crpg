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
    /// spreading until nobody else is in range; placement order. Units farther away keep exploring, and so do heroes in
    /// stealth that no enemy sees (Rulebook §18).
    /// </summary>
    internal static IReadOnlyList<Unit> Combatants(BattleState state, Unit spotter, Unit seen) =>
        InOrder(state, Spread(state, [spotter, seen], Outside(state)
            .Where(u => u.Id != spotter.Id && u.Id != seen.Id && !u.IsSneaking)));

    /// <summary>
    /// Units outside the running combat that join it now (Rulebook §18): each within the combat range of a unit
    /// in it (spreading through the ones joining) — not a hero in stealth — each hero seen by any enemy and each enemy
    /// seeing a hero; placement order.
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
        var joining = Spread(state, [.. fighters, .. seen], outside.Except(seen).Where(u => !u.IsSneaking))
            .Except(fighters).ToList();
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
    /// is i cells behind the leader), or closes up to the unit ahead when the trail is too short. In the
    /// <see cref="PartyFormation.Box"/> formation the party also walks in line; once the leader stands
    /// (<paramref name="leaderNext"/> null) each follower steps toward its box place instead (<see cref="BoxCells"/>), one
    /// cell a tick; one without a usable place stays in line. Returns whether anyone moved; <paramref name="trail"/> gets
    /// the leader's new cell.
    /// </summary>
    internal static bool Tick(
        BattleState state, IReadOnlyList<Unit> party, GridPos? leaderNext, List<GridPos> trail,
        PartyFormation formation = PartyFormation.Line)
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

        var forming = formation == PartyFormation.Box && leaderNext is null; // walking: a line; standing: two abreast
        var box = forming ? BoxCells(state, party, before) : [];
        var waiting = Enumerable.Range(1, party.Count - 1).Where(i => !moved.Contains(party[i].Id)).ToList();
        for (var progress = true; progress && waiting.Count > 0;)
        {
            progress = false; // a follower blocked by another tries again once that one has stepped
            foreach (var i in waiting.ToList())
            {
                var follower = party[i];
                if (FollowTarget(state, party, i, before, trail, box) is not { } goal)
                {
                    waiting.Remove(i);
                    continue;
                }

                if ((IsStep(state, follower.Position, goal) ? goal
                        : box.ContainsKey(follower.Id) ? StepThroughParty(state, follower, goal, party)
                        : StepToward(state, follower, goal)) is { } cell
                    && state.UnitAt(cell) is null)
                {
                    follower.Position = cell;
                    moved.Add(follower.Id);
                    waiting.Remove(i);
                    progress = true;
                }
            }
        }

        return moved.Count > 0;
    }

    /// <summary>
    /// Where follower <paramref name="i"/> heads this tick, or null when it stays: its box place (along the leader's trail
    /// — its slot i cells behind the leader — while the place is more than 3 movement points away); else (the line) the
    /// cell the unit ahead just left, else its trail slot (i cells behind the leader), else — the trail too short — the
    /// unit ahead when more than a step away.
    /// </summary>
    private static GridPos? FollowTarget(
        BattleState state, IReadOnlyList<Unit> party, int i, IReadOnlyDictionary<UnitId, GridPos> before,
        List<GridPos> trail, IReadOnlyDictionary<UnitId, GridPos> box)
    {
        var follower = party[i];
        var ahead = party[i - 1];
        if (box.TryGetValue(follower.Id, out var place))
        {
            if (place == follower.Position)
            {
                return null;
            }

            // a place more than a short walk away (a tree between) is reached along the leader's trail instead
            var near = Chebyshev(follower.Position, place) <= 1
                || new Pathfinder(state.Map, ignoreGround: true).FindPath(
                    follower.Position, place, 3, c => state.UnitAt(c) is { } other && !party.Contains(other)) is not null;
            var trailCell = trail.Count - 1 - i;
            if (near || trailCell < 0 || trail[trailCell] == follower.Position)
            {
                return place;
            }

            return trail[trailCell];
        }

        if (ahead.Position != before[ahead.Id])
        {
            return before[ahead.Id]; // the cell the unit ahead just left: the trail
        }

        var slot = trail.Count - 1 - i;
        return slot >= 0 ? (trail[slot] != follower.Position ? trail[slot] : null)
            : Chebyshev(follower.Position, ahead.Position) > 1 ? ahead.Position
            : null;
    }

    /// <summary>
    /// The box formation's cells (Rulebook §18) for the followers of <paramref name="party"/>: the leader stands front
    /// left; place k (1, 2, …) is k % 2 cells to its right and k / 2 rows behind — front is the way the leader just
    /// stepped (else its facing), a diagonal rounded to the cardinal before it. A place counts when it is a short, nearly
    /// straight walk from the leader (not a tree, not round a tree or wall) and not held by a unit outside the party (a
    /// patrol). Usable places are kept first; an unusable one moves to the best free cell beside it or beside the leader
    /// — no farther from the leader, never ahead of it; nearest the place, then the leader, then farthest behind — or is
    /// dropped. Follower k always takes place k, so nobody trades places mid-walk; a follower left without one walks the
    /// line.
    /// </summary>
    private static Dictionary<UnitId, GridPos> BoxCells(
        BattleState state, IReadOnlyList<Unit> party, IReadOnlyDictionary<UnitId, GridPos> before)
    {
        var leader = party[0];
        var facing = leader.Position != before[leader.Id]
            ? FacingSteps.Toward(before[leader.Id], leader.Position)
            : leader.Facing;
        var front = (Facing)((int)facing / 2 * 2); // a diagonal → the cardinal before it
        var (fx, fy) = front.Step();
        var (rx, ry) = ((Facing)(((int)front + 2) % 8)).Step(); // 90° clockwise: the right hand
        var members = party.Select(u => u.Id).ToHashSet();
        var near = new Pathfinder(state.Map, ignoreGround: true) // a short walk from the leader: not past a wall or tree line
            .FindReachable(leader.Position, Math.Max(4, party.Count), _ => false);
        bool Usable(GridPos c) => c != leader.Position && near.CanReach(c)
            && near.CostTo(c) <= Chebyshev(c, leader.Position) + 1 // nearly straight: not round a tree
            && (state.UnitAt(c) is not { } there || members.Contains(there.Id));
        var given = new Dictionary<UnitId, GridPos>();
        var ideals = Enumerable.Range(0, party.Count)
            .Select(k => leader.Position.Offset((k % 2 * rx) - (k / 2 * fx), (k % 2 * ry) - (k / 2 * fy)))
            .ToList();
        var taken = ideals.Skip(1).Where(Usable).ToHashSet(); // usable ideal places first: an alternate never takes one
        foreach (var k in Enumerable.Range(1, party.Count - 1))
        {
            var ideal = ideals[k];
            var cell = Usable(ideal) ? ideal
                : Enum.GetValues<Facing>()
                    .SelectMany(f => new[]
                    {
                        ideal.Offset(f.Step().Dx, f.Step().Dy), leader.Position.Offset(f.Step().Dx, f.Step().Dy),
                    })
                    .Distinct()
                    .Where(c => Usable(c) && !taken.Contains(c)
                        && Chebyshev(c, leader.Position) <= Math.Max(1, Chebyshev(ideal, leader.Position))
                        && ((c.X - leader.Position.X) * fx) + ((c.Y - leader.Position.Y) * fy) <= 0) // never ahead
                    .OrderBy(c => Octagonal.Distance(c, ideal))
                    .ThenBy(c => ((c.X - leader.Position.X) * (c.X - leader.Position.X))
                        + ((c.Y - leader.Position.Y) * (c.Y - leader.Position.Y))) // close to the leader
                    .ThenBy(c => ((c.X - leader.Position.X) * fx) + ((c.Y - leader.Position.Y) * fy)) // then behind
                    .Cast<GridPos?>()
                    .FirstOrDefault();
            if (cell is { } usable)
            {
                taken.Add(usable);
                given[party[k].Id] = usable; // follower k keeps place k: nobody trades places mid-walk
            }
        }

        return given;
    }

    /// <summary>
    /// One step of a hero walking on its own (an unlinked party, Rulebook §18) toward <paramref name="destination"/>:
    /// along the shortest path around every other unit, else (a party member in the way) the party's path, stepping only
    /// into a free cell. No step when it stands there or the way is shut.
    /// </summary>
    internal static void SoloStep(BattleState state, Unit hero, GridPos destination)
    {
        if (!hero.IsAlive || hero.Position == destination || state.IsCombatant(hero.Id))
        {
            return;
        }

        var around = new Pathfinder(state.Map, ignoreGround: true).FindPath(
            hero.Position,
            destination,
            state.Map.Width * state.Map.Height * 2,
            cell => state.UnitAt(cell) is { } other && other.Id != hero.Id);
        var path = around ?? Reachable(state, hero).TryGetPath(destination);
        if (path is { Cells.Count: >= 2 } && state.UnitAt(path.Cells[1]) is null)
        {
            hero.Position = path.Cells[1];
        }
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

    /// <summary>
    /// The first cell of the way toward <paramref name="target"/> for a follower taking its box place: a free path round
    /// every unit when it is at most 2 points longer than the shortest one through the party's own heroes; otherwise
    /// the path through them (it waits a beat for a hero in its way rather than walk far round). Falls back to
    /// <see cref="StepToward"/> when neither exists.
    /// </summary>
    private static GridPos? StepThroughParty(BattleState state, Unit unit, GridPos target, IReadOnlyList<Unit> party)
    {
        var finder = new Pathfinder(state.Map, ignoreGround: true);
        var budget = state.Rules.Exploration.FollowerSearchCost;
        var through = finder.FindPath(unit.Position, target, budget,
            cell => state.UnitAt(cell) is { } other && other.Id != unit.Id && !party.Contains(other));
        var around = finder.FindPath(unit.Position, target, budget,
            cell => cell != target && state.UnitAt(cell) is { } other && other.Id != unit.Id);
        var path = around is not null && (through is null || around.Cost <= through.Cost + 2) ? around : through;
        return path is { Cells.Count: >= 2 } ? path.Cells[1] : StepToward(state, unit, target);
    }

    /// <summary>Whether <paramref name="to"/> is one legal walking step from <paramref name="from"/> (Rulebook §4.2).</summary>
    private static bool IsStep(BattleState state, GridPos from, GridPos to) =>
        Chebyshev(from, to) == 1 && GridDirection.CanStep(state.Map, from, to.X - from.X, to.Y - from.Y);

    /// <summary>
    /// The first cell of the shortest path toward <paramref name="target"/> (other units block, the target itself
    /// doesn't); searched within <see cref="ExplorationRules.FollowerSearchCost"/> first, then across the whole map (a
    /// hero far away walking back into a linked party); null = none.
    /// </summary>
    private static GridPos? StepToward(BattleState state, Unit unit, GridPos target)
    {
        var finder = new Pathfinder(state.Map, ignoreGround: true);
        bool Blocked(GridPos cell) => cell != target && state.UnitAt(cell) is { } other && other.Id != unit.Id;
        var path = finder.FindPath(unit.Position, target, state.Rules.Exploration.FollowerSearchCost, Blocked)
            ?? (Octagonal.Distance(unit.Position, target) * 2 > state.Rules.Exploration.FollowerSearchCost
                ? finder.FindPath(unit.Position, target, state.Map.Width * state.Map.Height * 2, Blocked)
                : null);
        return path is { Cells.Count: >= 2 } ? path.Cells[1] : null;
    }

    private static int Chebyshev(GridPos a, GridPos b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
}
