using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// How ground states and area effects act on units and on each other (Rulebook §4.9, §5.4, §18): soaking and burning
/// units that enter or start their turn on them, heat igniting oil, thawing ice and boiling water, fire spreading
/// through connected oil, aging at round ends, objects replacing and leaving ground, and what clears after a combat.
/// Units that ignore ground states (Levitated) are neither soaked nor burnt by cells.
/// </summary>
internal static class TerrainEffects
{
    /// <summary>After a walk along <paramref name="path"/> (start first): Wet if it stepped onto water; Blind follows steam.</summary>
    internal static void AfterWalk(BattleState state, Unit unit, IReadOnlyList<GridPos> path, List<IBattleEvent> events)
    {
        if (unit.IsAlive && !unit.IgnoresGroundStates && path.Skip(1).Any(state.IsWet))
        {
            Water.Soak(state, unit, null, events);
        }

        if (unit.IsAlive && path.Skip(1).Any(c => state.AreaEffects.Has(c, AreaEffect.ToxicCloud)))
        {
            Poison(state, unit, events); // entering a Toxic Cloud (Rulebook §4.9)
        }

        Water.UpdateBlind(state, events);
    }

    /// <summary>
    /// After a shove, pull, slide or teleport along <paramref name="path"/>: like <see cref="AfterWalk"/>, then every cell
    /// it entered burns, shocks or heats it (<see cref="Enter"/>), in order, while it stands.
    /// </summary>
    internal static void AfterSlide(
        BattleState state, Unit unit, IReadOnlyList<GridPos> path, IDiceRoller dice, List<IBattleEvent> events)
    {
        AfterWalk(state, unit, path, events);
        for (var i = 1; i < path.Count; i++)
        {
            if (!unit.IsAlive || state.Phase == BattlePhase.Ended)
            {
                return;
            }

            Enter(state, unit, path[i], dice, events, path[i - 1]);
        }
    }

    /// <summary>
    /// Whether stepping onto <paramref name="cell"/> from <paramref name="from"/> hurts <paramref name="unit"/>: it
    /// burns, it shocks, or it enters a Cyclone, Heat Wave or Tempest (Rulebook §13).
    /// </summary>
    internal static bool Hurts(BattleState state, Unit unit, GridPos cell, GridPos? from = null) =>
        Burns(state, unit, cell) || Magic.Electricity.Shocks(state, unit, cell)
        || (from is { } previous && Magic.Weather.Entered(state, unit, cell, previous).Any());

    /// <summary>
    /// <paramref name="unit"/> enters <paramref name="cell"/> from <paramref name="from"/>, or starts its turn there
    /// (<paramref name="from"/> null; Rulebook §4.9, §13, §14): a burning cell burns it, an electrified cell shocks it,
    /// then each weather zone it enters (not at its turn start) acts on it, while it stands.
    /// </summary>
    internal static void Enter(
        BattleState state, Unit unit, GridPos cell, IDiceRoller dice, List<IBattleEvent> events, GridPos? from = null)
    {
        if (Burns(state, unit, cell))
        {
            Burn(state, unit, cell, dice, events);
        }

        if (unit.IsAlive && state.Phase != BattlePhase.Ended && Magic.Electricity.Shocks(state, unit, cell))
        {
            Magic.Electricity.Shock(state, unit, cell, dice, events);
        }

        foreach (var zone in from is { } previous ? Magic.Weather.Entered(state, unit, cell, previous).ToList() : [])
        {
            if (unit.IsAlive && state.Phase != BattlePhase.Ended)
            {
                Magic.Weather.Affect(state, unit, zone, dice, events);
            }
        }
    }

    /// <summary>
    /// Whether <paramref name="cell"/> burns <paramref name="unit"/> when it enters or starts its turn there: not once its
    /// Flame Line has burnt it as often as it may (<see cref="BattleState.FireLines"/>, Rulebook §12).
    /// </summary>
    internal static bool Burns(BattleState state, Unit unit, GridPos cell) =>
        !unit.IsObject && !unit.IgnoresGroundStates && state.Ground.Has(cell, GroundState.Burning)
        && (!state.FireLines.TryGetValue(cell, out var line)
            || state.LineBurns.GetValueOrDefault((line.Line, unit.Id)) < line.MaxBurns);

    /// <summary>
    /// A burning cell burns <paramref name="unit"/> (Rulebook §4.9): <see cref="TerrainRules.BurningDamage"/> Fire (no
    /// Might, no roll to hit), then a heating effect (<c>Magic/Temperature.Heat</c>: Scorched, or an overload; it dries
    /// Wet); defeats resolved.
    /// </summary>
    internal static void Burn(BattleState state, Unit unit, GridPos cell, IDiceRoller dice, List<IBattleEvent> events)
    {
        if (state.FireLines.TryGetValue(cell, out var line))
        {
            state.LineBurns[(line.Line, unit.Id)] = state.LineBurns.GetValueOrDefault((line.Line, unit.Id)) + 1;
        }

        var steps = state.Ground.DiceSteps(cell, GroundState.Burning); // its maker's level (Rulebook §3.4)
        var burning = state.Rules.Terrain.BurningDamage.Stepped(steps, state.Rules.Levels.SidesPerDiceStep);
        var damage = RollEvents.Roll(unit.Id, RollPurpose.BurnDamage, burning, dice, events, Abilities.DamageType.Fire);
        StateOps.Damage(unit, damage, Abilities.DamageType.Fire, events);
        if (unit.IsAlive)
        {
            Magic.Temperature.Heat(state, unit, null, dice, events, heatsCell: false, diceSteps: steps);
        }

        StateOps.ResolveDefeats(state, [unit], events);
    }

    /// <summary>
    /// Start of <paramref name="unit"/>'s turn: Wet on water, a chilling effect on ice (Rulebook §4.9), Blind in steam,
    /// Poisoned in a Toxic Cloud, burnt on a burning cell, shocked on an electrified one (§14).
    /// </summary>
    internal static void StartOfTurn(BattleState state, Unit unit, IDiceRoller dice, List<IBattleEvent> events)
    {
        if (unit.IsObject)
        {
            return;
        }

        if (!unit.IgnoresGroundStates && state.IsWet(unit.Position))
        {
            Water.Soak(state, unit, null, events);
        }

        if (!unit.IgnoresGroundStates && state.Ground.Has(unit.Position, GroundState.Ice))
        {
            Magic.Temperature.Chill(
                state, unit, null, dice, events, state.Ground.DiceSteps(unit.Position, GroundState.Ice));
            StateOps.ResolveDefeats(state, [unit], events);
        }

        if (state.Steam.Contains(unit.Position))
        {
            StateOps.ApplyCondition(state, unit, state.Rules.Conditions.Blind, null, events); // refreshed while in steam
        }

        if (state.AreaEffects.Has(unit.Position, AreaEffect.ToxicCloud))
        {
            Poison(state, unit, events);
        }

        Enter(state, unit, unit.Position, dice, events); // a burning cell, then an electrified one
    }

    /// <summary>
    /// A heating effect reaches <paramref name="cells"/> (Rulebook §4.9): oil ignites (the fire spreads through connected
    /// oil), ice thaws into water at once without steam, water boils into steam — and a burning wet cell boils too.
    /// </summary>
    internal static void Heat(BattleState state, IEnumerable<GridPos> cells, List<IBattleEvent> events)
    {
        var list = cells.Distinct().ToList();
        var thawed = HeatWithoutBoiling(state, list, events);
        Water.Evaporate(state, list.Except(thawed).Where(state.IsWet), events);
    }

    /// <summary>
    /// <see cref="Heat"/> without boiling the water (an area of fire that boils only chosen cells — Flashpoint, Rulebook
    /// §12): oil ignites and ice thaws into water. Returns the thawed cells.
    /// </summary>
    internal static IReadOnlyList<GridPos> HeatWithoutBoiling(
        BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        Ignite(state, cells.Where(c => state.Ground.Has(c, GroundState.Oil)), events);
        var thawed = Sorted(cells.Where(c => state.Ground.Remove(c, GroundState.Ice)));
        if (thawed.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Ice, [], thawed, GroundChangeCause.Thaw));
            Water.Add(state, thawed, GroundChangeCause.Thaw, events);
        }

        return thawed;
    }

    /// <summary>
    /// Sets the oiled <paramref name="seeds"/> on fire for <see cref="TerrainRules.BurningRounds"/> round ends; the fire
    /// spreads at once to every oiled cell connected to them (8 directions). The oil is consumed; burning wet cells boil.
    /// </summary>
    internal static void Ignite(BattleState state, IEnumerable<GridPos> seeds, List<IBattleEvent> events)
    {
        var queue = new Queue<GridPos>(seeds.Where(c => state.Ground.Has(c, GroundState.Oil)));
        var lit = new HashSet<GridPos>();
        while (queue.TryDequeue(out var cell))
        {
            if (!lit.Add(cell))
            {
                continue;
            }

            foreach (var next in Neighbours(cell).Where(n => state.Ground.Has(n, GroundState.Oil) && !lit.Contains(n)))
            {
                queue.Enqueue(next);
            }
        }

        if (lit.Count == 0)
        {
            return;
        }

        var burning = Sorted(lit);
        foreach (var cell in burning)
        {
            state.Ground.Remove(cell, GroundState.Oil);
            state.Ground.Add(cell, GroundState.Burning, state.Rules.Terrain.BurningRounds);
        }

        events.Add(new GroundChanged(GroundState.Oil, [], burning, GroundChangeCause.Ignite));
        events.Add(new GroundChanged(GroundState.Burning, burning, [], GroundChangeCause.Ignite));
        Settle(state, burning, events);
    }

    /// <summary>
    /// A spell sets <paramref name="cells"/> on fire for <paramref name="rounds"/> round ends (Flame Line, Inferno; Rulebook
    /// §12), oil or not — walkable cells only. It is a heating effect on them: oil there ignites first (and spreads), ice
    /// thaws; then they burn and a burning wet cell boils. With <paramref name="maxBurns"/> &gt; 0 they form one line that
    /// burns each unit at most that often (<see cref="BattleState.FireLines"/>). Returns the burning cells.
    /// </summary>
    internal static IReadOnlyList<GridPos> SetOnFire(
        BattleState state, IEnumerable<GridPos> cells, int rounds, int maxBurns, List<IBattleEvent> events)
    {
        var list = Sorted(cells.Distinct().Where(c => state.Map.Contains(c) && state.Map.IsWalkable(c)));
        HeatWithoutBoiling(state, list, events);
        var lit = list.Where(c => !state.Ground.Has(c, GroundState.Burning)).ToList();
        foreach (var cell in list)
        {
            state.Ground.Add(cell, GroundState.Burning, rounds); // a cell already burning starts its time again
        }

        if (lit.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Burning, lit, [], GroundChangeCause.Spell));
        }

        if (maxBurns > 0)
        {
            var line = state.NextFireLine++;
            foreach (var cell in list)
            {
                state.FireLines[cell] = (line, maxBurns);
            }
        }

        Settle(state, list, events);
        return list;
    }

    /// <summary>The fire on <paramref name="cell"/> goes out (Siphon Heat, Rulebook §12): that cell only.</summary>
    internal static void Extinguish(
        BattleState state, GridPos cell, List<IBattleEvent> events, GroundChangeCause cause = GroundChangeCause.Siphoned)
    {
        if (state.Ground.Remove(cell, GroundState.Burning))
        {
            state.FireLines.Remove(cell);
            events.Add(new GroundChanged(GroundState.Burning, [], [cell], cause));
        }
    }

    /// <summary>A burning wet cell boils (Rulebook §4.9): the water leaves as steam; the cell keeps burning.</summary>
    internal static void Settle(BattleState state, IEnumerable<GridPos> cells, List<IBattleEvent> events) =>
        Water.Evaporate(state, cells.Where(c => state.IsWet(c) && state.Ground.Has(c, GroundState.Burning)), events);

    /// <summary>An object is placed on <paramref name="cells"/> (Rulebook §4.8): every ground state there is gone.</summary>
    internal static void Place(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        foreach (var kind in Enum.GetValues<GroundState>())
        {
            var removed = Sorted(cells.Where(c => state.Ground.Remove(c, kind)));
            if (removed.Count > 0)
            {
                events.Add(new GroundChanged(kind, [], removed, GroundChangeCause.ObjectPlaced));
            }
        }
    }

    /// <summary>A destroyed or melted object leaves its terrain on its cells (<c>BattleObject.Leaves</c>; stone leaves none).</summary>
    internal static void LeaveTerrain(BattleState state, Unit unit, List<IBattleEvent> events)
    {
        if (unit.Definition.BattleObject?.Leaves is not { } leaves)
        {
            return;
        }

        if (leaves == GroundState.Water)
        {
            Water.Add(state, unit.Cells, GroundChangeCause.ObjectGone, events);
            return;
        }

        var added = Sorted(unit.Cells.Where(c => state.Ground.Add(c, leaves, RoundsFor(state, leaves))));
        if (added.Count > 0)
        {
            events.Add(new GroundChanged(leaves, added, [], GroundChangeCause.ObjectGone));
        }
    }

    /// <summary>
    /// Puts <paramref name="effect"/> on <paramref name="cells"/> (walkable ones) for its round ends (Rulebook §4.9) and
    /// records <see cref="AreaEffectChanged"/>; Blind follows steam.
    /// </summary>
    internal static void AddEffect(
        BattleState state, IEnumerable<GridPos> cells, AreaEffect effect, List<IBattleEvent> events, int? rounds = null)
    {
        var added = Sorted(cells.Where(c => state.Map.Contains(c))
            .Where(c => state.AreaEffects.Add(c, effect, rounds ?? RoundsFor(state, effect))));
        if (added.Count > 0)
        {
            events.Add(new AreaEffectChanged(effect, added, []));
            Water.UpdateBlind(state, events);
        }
    }

    /// <summary>
    /// End of a round (Rulebook §5.4): ice, fire, steam, Toxic Clouds, darkness, electrified cells, orbs and zones age by one; ice that runs out thaws into
    /// water, fires burn out, the area effects clear. Blind follows steam.
    /// </summary>
    internal static void EndOfRound(BattleState state, List<IBattleEvent> events)
    {
        var ground = state.Ground.Age();
        var thawed = ground.Where(g => g.Kind == GroundState.Ice).Select(g => g.Cell).ToList();
        if (thawed.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Ice, [], thawed, GroundChangeCause.Thaw));
            Water.Add(state, thawed, GroundChangeCause.Thaw, events);
        }

        var burnt = ground.Where(g => g.Kind == GroundState.Burning).Select(g => g.Cell).ToList();
        foreach (var cell in burnt)
        {
            state.FireLines.Remove(cell);
        }

        if (burnt.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Burning, [], burnt, GroundChangeCause.Expire));
        }

        foreach (var cleared in state.AreaEffects.Age().GroupBy(e => e.Kind).OrderBy(g => g.Key))
        {
            events.Add(new AreaEffectChanged(cleared.Key, [], cleared.Select(e => e.Cell).ToList()));
        }

        Magic.Electricity.Forget(state); // electrified cells and orbs that ran out
        Magic.Gravity.Forget(state); // wells and warps that ran out
        Magic.Tailwind.Forget(state); // tailwinds that ran out
        Magic.WeatherCentre.Forget(state); // weather centres that ran out
        Water.UpdateBlind(state, events);
    }

    /// <summary>
    /// A combat ended (Rulebook §18): steam, Toxic Clouds, darkness, electrified cells, orbs and fire clear, ice thaws back into water. Water and oil
    /// stay.
    /// </summary>
    internal static void AfterCombat(BattleState state, List<IBattleEvent> events)
    {
        foreach (var effect in Enum.GetValues<AreaEffect>())
        {
            if (state.AreaEffects.Clear(effect) is { Count: > 0 } cleared)
            {
                events.Add(new AreaEffectChanged(effect, [], cleared));
            }
        }

        state.FireLines.Clear();
        state.LineBurns.Clear();
        Magic.Electricity.Forget(state); // electrified cells and orbs cleared above
        Magic.Gravity.Forget(state); // gravity zones cleared above
        Magic.Orbit.Clear(state, events); // Orbit Lock's links end with the combat
        Magic.Tailwind.Forget(state); // tailwinds cleared above
        Magic.WeatherCentre.Forget(state); // weather centres cleared above
        if (state.Ground.Clear(GroundState.Burning) is { Count: > 0 } fires)
        {
            events.Add(new GroundChanged(GroundState.Burning, [], fires, GroundChangeCause.Expire));
        }

        if (state.Ground.Clear(GroundState.Ice) is { Count: > 0 } ice)
        {
            events.Add(new GroundChanged(GroundState.Ice, [], ice, GroundChangeCause.Thaw));
            Water.Add(state, ice, GroundChangeCause.Thaw, events);
        }
    }

    /// <summary>The round ends a new <paramref name="kind"/> lasts; null = until removed (water, oil).</summary>
    internal static int? RoundsFor(BattleState state, GroundState kind) => kind switch
    {
        GroundState.Ice => state.Rules.Terrain.IceRounds,
        GroundState.Burning => state.Rules.Terrain.BurningRounds,
        _ => null,
    };

    /// <summary>The round ends a new <paramref name="effect"/> lasts.</summary>
    internal static int RoundsFor(BattleState state, AreaEffect effect) => effect switch
    {
        AreaEffect.Steam => state.Rules.Terrain.SteamRounds,
        AreaEffect.ToxicCloud => state.Rules.Terrain.ToxicCloudRounds,
        AreaEffect.Electrified => state.Rules.Terrain.ElectrifiedRounds,
        _ => state.Rules.Terrain.DarknessRounds,
    };

    /// <summary>A Toxic Cloud poisons <paramref name="unit"/> (Rulebook §4.9): Poisoned, no roll; objects never.</summary>
    internal static void Poison(BattleState state, Unit unit, List<IBattleEvent> events)
    {
        if (!unit.IsObject && unit.IsAlive)
        {
            var steps = state.AreaEffects.DiceSteps(unit.Position, AreaEffect.ToxicCloud); // its maker's level
            StateOps.ApplyCondition(state, unit, state.Rules.Conditions.Poisoned, null, events, diceSteps: steps);
        }
    }

    internal static IEnumerable<GridPos> Neighbours(GridPos cell)
    {
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                if (dx != 0 || dy != 0)
                {
                    yield return cell.Offset(dx, dy);
                }
            }
        }
    }

    private static List<GridPos> Sorted(IEnumerable<GridPos> cells) =>
        cells.ToList().OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
}
