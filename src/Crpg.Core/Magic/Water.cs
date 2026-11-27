using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Water on the ground and Wet (Flow, Rulebook §4.9): water landing, being taken and boiling into steam; Wet units
/// (soaking by cells is <see cref="TerrainEffects"/>); heat dries Wet units and acts on their cell; cold bites a Wet
/// unit deeper; Blind follows the steam.
/// </summary>
internal static class Water
{
    /// <summary>
    /// Makes <paramref name="unit"/> Wet (refreshing it); <paramref name="source"/> is the spell's caster when a spell
    /// <paramref name="aimed"/> at it does it (its clock, Rulebook §7), null for terrain.
    /// </summary>
    internal static void Soak(
        BattleState state, Unit unit, Unit? source, List<IBattleEvent> events, bool aimed = false)
    {
        if (!unit.IsObject)
        {
            StateOps.ApplyCondition(state, unit, state.Rules.Conditions.Wet, source, events, aimed);
        }
    }

    /// <summary>
    /// A thermal effect on <paramref name="target"/> (spells, ammunition, Thermal Tip, Cryo Snap — not consequences or
    /// ambient chill): cooling a Wet unit gives <see cref="MagicRules.WetColdBonus"/> extra cold; then
    /// <see cref="ThermalShock.Shift"/>; heating dries the unit and boils off the water on its cell (Rulebook §4.9).
    /// </summary>
    internal static void ThermalHit(
        BattleState state,
        Unit target,
        int delta,
        ResourceChangeCause cause,
        IDiceRoller dice,
        List<IBattleEvent> events,
        bool heatsCell = true)
    {
        var wet = state.Rules.Conditions.Wet;
        if (delta < 0 && target.HasCondition(wet.Id))
        {
            delta -= state.Rules.Magic.WetColdBonus;
        }

        ThermalShock.Shift(state, target, delta, cause, dice, events);
        if (delta <= 0 || target.IsObject)
        {
            return;
        }

        if (target.IsAlive && target.HasCondition(wet.Id))
        {
            target.RemoveCondition(wet.Id);
            events.Add(new ConditionRemoved(target.Id, wet.Id, wet.Name));
        }

        if (heatsCell)
        {
            TerrainEffects.Heat(state, [target.Position], events); // oil ignites, ice thaws, water boils
        }
    }

    /// <summary>
    /// The wet cells among <paramref name="cells"/> boil off (Rulebook §4.9): only those cells dry
    /// (<c>GroundChanged(Water, Evaporate)</c>); the steam expands over each one and its 8 neighbours — walkable cells only,
    /// wet or dry (<see cref="AreaEffectChanged"/>) — and everyone in it is Blind.
    /// </summary>
    internal static void Evaporate(BattleState state, IEnumerable<GridPos> cells, List<IBattleEvent> events)
    {
        var boiled = Sorted(cells.Distinct().Where(state.RemoveWater));
        if (boiled.Count == 0)
        {
            return;
        }

        events.Add(new GroundChanged(GroundState.Water, [], boiled, GroundChangeCause.Evaporate));
        var cloud = boiled.SelectMany(c => new[] { c }.Concat(TerrainEffects.Neighbours(c)))
            .Where(c => state.Map.Contains(c) && state.Map.IsWalkable(c))
            .Distinct()
            .ToList();
        var risen = Sorted(cloud.Where(state.AddSteam));
        if (risen.Count > 0)
        {
            events.Add(new AreaEffectChanged(AreaEffect.Steam, risen, []));
        }

        UpdateBlind(state, events);
    }

    /// <summary>
    /// Blind follows the steam (Rulebook §4.9): every living unit (not an object) standing in steam without Blind gets
    /// it; one with Blind that isn't in steam loses it (<c>ConditionRemoved</c>). Row by row.
    /// </summary>
    internal static void UpdateBlind(BattleState state, List<IBattleEvent> events)
    {
        var blind = state.Rules.Conditions.Blind;
        foreach (var unit in state.Units.Where(u => u.IsAlive && !u.IsObject)
                     .OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X).ToList())
        {
            var inSteam = state.Steam.Contains(unit.Position);
            if (inSteam && !unit.HasCondition(blind.Id))
            {
                StateOps.ApplyCondition(state, unit, blind, null, events);
            }
            else if (!inSteam && unit.HasCondition(blind.Id))
            {
                unit.RemoveCondition(blind.Id);
                events.Add(new ConditionRemoved(unit.Id, blind.Id, blind.Name));
            }
        }
    }

    /// <summary>
    /// Makes the dry ones of <paramref name="cells"/> wet: <see cref="GroundChanged"/> with <paramref name="cause"/>; a
    /// unit on one is soaked, and a burning one boils at once.
    /// </summary>
    internal static void Add(
        BattleState state, IEnumerable<GridPos> cells, GroundChangeCause cause, List<IBattleEvent> events)
    {
        var added = Sorted(cells.Distinct().Where(state.AddWater));
        if (added.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Water, added, [], cause));
            SoakUnitsOn(state, added, events);
            TerrainEffects.Settle(state, added, events);
        }
    }

    /// <summary>
    /// <paramref name="amount"/> water lands (Rulebook §4.9): the i-th on <paramref name="targets"/>[i mod count], or —
    /// when that cell is already wet, not walkable or under an object — on the first such dry cell of its 8
    /// neighbours (row, then column); with none, it splashes away. One <c>GroundChanged(Water, Spell)</c>.
    /// </summary>
    internal static void Land(BattleState state, IReadOnlyList<GridPos> targets, int amount, List<IBattleEvent> events)
    {
        var added = new List<GridPos>();
        for (var i = 0; i < amount && targets.Count > 0; i++)
        {
            var start = targets[i % targets.Count];
            var spot = new[] { start }
                .Concat(TerrainEffects.Neighbours(start))
                .FirstOrDefault(c => state.Map.Contains(c) && state.Map.IsWalkable(c) && !state.IsWet(c), start);
            if (state.Map.Contains(spot) && state.Map.IsWalkable(spot) && state.AddWater(spot))
            {
                added.Add(spot);
            }
        }

        if (added.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Water, Sorted(added), [], GroundChangeCause.Spell));
            SoakUnitsOn(state, added, events);
            TerrainEffects.Settle(state, added, events);
        }
    }

    /// <summary>A water cost takes <paramref name="cells"/> (they dry out): <c>GroundChanged(Water, Cost)</c>.</summary>
    internal static void Take(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        var taken = Sorted(cells.Where(state.RemoveWater));
        if (taken.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Water, [], taken, GroundChangeCause.Cost));
        }
    }

    /// <summary>Water that appears under a living unit soaks it at once (row by row), not only at its turn start.</summary>
    private static void SoakUnitsOn(BattleState state, IEnumerable<GridPos> cells, List<IBattleEvent> events)
    {
        foreach (var unit in cells.OrderBy(c => c.Y).ThenBy(c => c.X).Select(state.UnitAt).OfType<Unit>().ToList())
        {
            if (unit.IsAlive && !unit.IgnoresGroundStates)
            {
                Soak(state, unit, null, events);
            }
        }
    }

    private static List<GridPos> Sorted(IEnumerable<GridPos> cells) =>
        cells.ToList().OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
}
