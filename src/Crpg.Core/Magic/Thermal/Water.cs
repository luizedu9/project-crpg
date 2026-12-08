using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Water on the ground and Wet (Rulebook §4.9): water appearing, freezing and boiling into steam; Wet units
/// (soaking by cells is <see cref="TerrainEffects"/>); Blind follows the steam. What heat and cold do to a Wet unit is
/// <see cref="Temperature"/>.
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
    /// Whether water can land on <paramref name="cell"/> (Rulebook §4.9): inside the map, walkable (no wall, no object),
    /// neither wet nor frozen. A unit standing there doesn't matter.
    /// </summary>
    internal static bool IsDry(IReadOnlyBattleState state, GridPos cell) =>
        state.Map.Contains(cell) && state.Map.IsWalkable(cell) && !state.IsWet(cell)
        && !state.Ground.Has(cell, GroundState.Ice);

    /// <summary>
    /// Rime (Rulebook §4.9, §13): the wet ones of <paramref name="cells"/> turn to ice for
    /// <see cref="TerrainRules.IceRounds"/> round ends (<c>GroundChanged(Water, Freeze)</c> then
    /// <c>GroundChanged(Ice, Freeze)</c>); oil on them stays. Returns the frozen cells, row by row.
    /// </summary>
    internal static IReadOnlyList<GridPos> Freeze(BattleState state, IEnumerable<GridPos> cells, List<IBattleEvent> events)
    {
        var frozen = Sorted(cells.Distinct().Where(state.RemoveWater));
        if (frozen.Count == 0)
        {
            return frozen;
        }

        events.Add(new GroundChanged(GroundState.Water, [], frozen, GroundChangeCause.Freeze));
        foreach (var cell in frozen)
        {
            state.Ground.Add(cell, GroundState.Ice, TerrainEffects.RoundsFor(state, GroundState.Ice));
        }

        events.Add(new GroundChanged(GroundState.Ice, frozen, [], GroundChangeCause.Freeze));
        return frozen;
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
