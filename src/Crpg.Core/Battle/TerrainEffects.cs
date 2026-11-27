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
/// Units that ignore ground states (Buoyant, Levitated) are neither soaked nor burnt by cells.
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

        Water.UpdateBlind(state, events);
        Light.Update(state, events); // a Luminous Aura ends Veiled within its reach (Rulebook §15)
    }

    /// <summary>
    /// After a shove, pull or slide along <paramref name="path"/>: like <see cref="AfterWalk"/>, then every burning cell
    /// it entered burns it, in order, while it stands.
    /// </summary>
    internal static void AfterSlide(
        BattleState state, Unit unit, IReadOnlyList<GridPos> path, IDiceRoller dice, List<IBattleEvent> events)
    {
        AfterWalk(state, unit, path, events);
        foreach (var cell in path.Skip(1))
        {
            if (!unit.IsAlive || state.Phase == BattlePhase.Ended)
            {
                return;
            }

            if (Burns(state, unit, cell))
            {
                Burn(state, unit, dice, events);
            }
        }
    }

    /// <summary>Whether <paramref name="cell"/> burns <paramref name="unit"/> when it enters or starts its turn there.</summary>
    internal static bool Burns(BattleState state, Unit unit, GridPos cell) =>
        !unit.IsObject && !unit.IgnoresGroundStates && state.Ground.Has(cell, GroundState.Burning);

    /// <summary>
    /// A burning cell burns <paramref name="unit"/> (Rulebook §4.9): <see cref="TerrainRules.BurningDamage"/> Fire (no
    /// Might, no roll to hit), then <see cref="TerrainRules.BurningHeat"/> heat (a heating effect: it dries Wet and may
    /// overload); defeats resolved.
    /// </summary>
    internal static void Burn(BattleState state, Unit unit, IDiceRoller dice, List<IBattleEvent> events)
    {
        var rules = state.Rules.Terrain;
        var damage = RollEvents.Roll(
            unit.Id, RollPurpose.BurnDamage, rules.BurningDamage, dice, events, Abilities.DamageType.Fire);
        StateOps.Damage(unit, damage, Abilities.DamageType.Fire, events);
        if (unit.IsAlive)
        {
            Water.ThermalHit(state, unit, rules.BurningHeat, Magic.ResourceChangeCause.Terrain, dice, events);
        }

        StateOps.ResolveDefeats(state, [unit], events);
    }

    /// <summary>Start of <paramref name="unit"/>'s turn: Wet on water, Blind in steam, burnt on a burning cell.</summary>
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

        if (state.Steam.Contains(unit.Position))
        {
            StateOps.ApplyCondition(state, unit, state.Rules.Conditions.Blind, null, events); // refreshed while in steam
        }

        if (Burns(state, unit, unit.Position))
        {
            Burn(state, unit, dice, events);
        }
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
    /// §12.3): oil ignites and ice thaws into water. Returns the thawed cells.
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

    /// <summary>A destroyed or melted object leaves its terrain on its cells (Cryo Barrier → water, stone → rubble).</summary>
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
        BattleState state, IEnumerable<GridPos> cells, AreaEffect effect, List<IBattleEvent> events)
    {
        var added = Sorted(cells.Where(c => state.Map.Contains(c))
            .Where(c => state.AreaEffects.Add(c, effect, RoundsFor(state, effect))));
        if (added.Count > 0)
        {
            events.Add(new AreaEffectChanged(effect, added, []));
            Water.UpdateBlind(state, events);
        }
    }

    /// <summary>
    /// End of a round (Rulebook §5.4): ice, fire, steam, smoke and darkness age by one; ice that runs out thaws into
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
        if (burnt.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Burning, [], burnt, GroundChangeCause.Expire));
        }

        foreach (var cleared in state.AreaEffects.Age().GroupBy(e => e.Kind).OrderBy(g => g.Key))
        {
            events.Add(new AreaEffectChanged(cleared.Key, [], cleared.Select(e => e.Cell).ToList()));
        }

        Water.UpdateBlind(state, events);
    }

    /// <summary>
    /// A combat ended (Rulebook §18): steam, smoke, darkness and fire clear, ice thaws back into water. Water, oil and
    /// rubble stay.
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

    /// <summary>The round ends a new <paramref name="kind"/> lasts; null = until removed (water, rubble, oil).</summary>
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
        AreaEffect.Smoke => state.Rules.Terrain.SmokeRounds,
        _ => state.Rules.Terrain.DarknessRounds,
    };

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
