using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Water on the ground and Wet (Flow, MAGIC_SPEC §7.29): units that step onto a wet cell — walking or pushed — start
/// their turn on one, or have water land under them become Wet (terrain has no causer, so no Intellect bonus); fire dries Wet units and boils
/// water into steam; cold bites a Wet unit deeper; Ice Walls freeze water and melt into it.
/// </summary>
internal static class Water
{
    /// <summary>
    /// After <paramref name="unit"/> moved along <paramref name="path"/> (start cell first), voluntarily or not: Wet once
    /// if any cell it stepped onto is wet.
    /// </summary>
    internal static void AfterMove(BattleState state, Unit unit, IReadOnlyList<GridPos> path, List<IBattleEvent> events)
    {
        if (unit.IsAlive && !unit.IsObject && path.Skip(1).Any(state.IsWet))
        {
            Soak(state, unit, 0, events);
        }

        UpdateBlind(state, events); // stepped into or out of the steam
    }

    /// <summary>Start of <paramref name="unit"/>'s turn: Wet if it stands on a wet cell.</summary>
    internal static void StartOfTurn(BattleState state, Unit unit, List<IBattleEvent> events)
    {
        if (!unit.IsObject && state.IsWet(unit.Position))
        {
            Soak(state, unit, 0, events);
        }

        if (!unit.IsObject && state.Steam.Contains(unit.Position))
        {
            StateOps.ApplyCondition(state, unit, state.Rules.Conditions.Blind, 0, events); // refreshed while in steam
        }
    }

    /// <summary>Makes <paramref name="unit"/> Wet (refreshing it), lasting <paramref name="extraTurns"/> longer.</summary>
    internal static void Soak(BattleState state, Unit unit, int extraTurns, List<IBattleEvent> events)
    {
        if (!unit.IsObject)
        {
            StateOps.ApplyCondition(state, unit, state.Rules.Conditions.Wet, extraTurns, events);
        }
    }

    /// <summary>
    /// A thermal effect on <paramref name="target"/> (spells, ammunition, Heat Arrows, Cold Snap — not consequences or
    /// ambient chill): cooling a Wet unit gives <see cref="MagicRules.WetColdBonus"/> extra cold; then
    /// <see cref="ThermalShock.Shift"/>; heating dries the unit and boils off the water on its cell (MAGIC_SPEC §7.29).
    /// </summary>
    internal static void ThermalHit(
        BattleState state,
        Unit target,
        int delta,
        ResourceChangeCause cause,
        Unit? causer,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        var wet = state.Rules.Conditions.Wet;
        if (delta < 0 && target.HasCondition(wet.Id))
        {
            delta -= state.Rules.Magic.WetColdBonus;
        }

        ThermalShock.Shift(state, target, delta, cause, causer, dice, events);
        if (delta <= 0 || target.IsObject)
        {
            return;
        }

        if (target.IsAlive && target.HasCondition(wet.Id))
        {
            target.RemoveCondition(wet.Id);
            events.Add(new ConditionRemoved(target.Id, wet.Id, wet.Name));
        }

        Evaporate(state, [target.Position], events);
    }

    /// <summary>
    /// The wet cells among <paramref name="cells"/> boil off (MAGIC_SPEC §7.29): only those cells dry
    /// (<c>WaterChanged(Evaporate)</c>); the steam expands over each one and its 8 neighbours — walkable cells only,
    /// wet or dry (<see cref="SteamChanged"/>) — and everyone in it is Blind.
    /// </summary>
    internal static void Evaporate(BattleState state, IEnumerable<GridPos> cells, List<IBattleEvent> events)
    {
        var boiled = Sorted(cells.Distinct().Where(state.RemoveWater));
        if (boiled.Count == 0)
        {
            return;
        }

        events.Add(new WaterChanged([], boiled, WaterChangeCause.Evaporate));
        var cloud = boiled.SelectMany(c => new[] { c }.Concat(Neighbours(c)))
            .Where(c => state.Map.Contains(c) && state.Map.IsWalkable(c))
            .Distinct()
            .ToList();
        var risen = Sorted(cloud.Where(state.AddSteam));
        if (risen.Count > 0)
        {
            events.Add(new SteamChanged(risen, []));
        }

        UpdateBlind(state, events);
    }

    /// <summary>
    /// Blind follows the steam (MAGIC_SPEC §7.29): every living unit (not an object) standing in steam without Blind gets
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
                StateOps.ApplyCondition(state, unit, blind, 0, events);
            }
            else if (!inSteam && unit.HasCondition(blind.Id))
            {
                unit.RemoveCondition(blind.Id);
                events.Add(new ConditionRemoved(unit.Id, blind.Id, blind.Name));
            }
        }
    }

    /// <summary>Makes the dry ones of <paramref name="cells"/> wet: <see cref="WaterChanged"/> with <paramref name="cause"/>.</summary>
    internal static void Add(
        BattleState state, IEnumerable<GridPos> cells, WaterChangeCause cause, List<IBattleEvent> events)
    {
        var added = Sorted(cells.Distinct().Where(state.AddWater));
        if (added.Count > 0)
        {
            events.Add(new WaterChanged(added, [], cause));
            SoakUnitsOn(state, added, events);
        }
    }

    /// <summary>
    /// <paramref name="amount"/> water lands (MAGIC_SPEC §7.29): the i-th on <paramref name="targets"/>[i mod count], or —
    /// when that cell is already wet, not walkable or under an ambient object — on the first such dry cell of its 8
    /// neighbours (row, then column); with none, it splashes away. One <c>WaterChanged(Spell)</c>.
    /// </summary>
    internal static void Land(BattleState state, IReadOnlyList<GridPos> targets, int amount, List<IBattleEvent> events)
    {
        var added = new List<GridPos>();
        for (var i = 0; i < amount && targets.Count > 0; i++)
        {
            var start = targets[i % targets.Count];
            var spot = new[] { start }
                .Concat(Neighbours(start))
                .FirstOrDefault(c => state.Map.Contains(c) && state.Map.IsWalkable(c) && !state.IsWet(c), start);
            if (state.Map.Contains(spot) && state.Map.IsWalkable(spot) && state.AddWater(spot))
            {
                added.Add(spot);
            }
        }

        if (added.Count > 0)
        {
            events.Add(new WaterChanged(Sorted(added), [], WaterChangeCause.Spell));
            SoakUnitsOn(state, added, events);
        }
    }

    /// <summary>A water cost takes <paramref name="cells"/> (they dry out): <c>WaterChanged(Cost)</c>.</summary>
    internal static void Take(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        var taken = Sorted(cells.Where(state.RemoveWater));
        if (taken.Count > 0)
        {
            events.Add(new WaterChanged([], taken, WaterChangeCause.Cost));
        }
    }

    /// <summary>A new Ice Wall freezes the water on its <paramref name="cells"/> into itself: <c>WaterChanged(Freeze)</c>.</summary>
    internal static void Freeze(BattleState state, IEnumerable<GridPos> cells, List<IBattleEvent> events)
    {
        var frozen = Sorted(cells.Distinct().Where(state.RemoveWater));
        if (frozen.Count > 0)
        {
            events.Add(new WaterChanged([], frozen, WaterChangeCause.Freeze));
        }
    }

    /// <summary>
    /// End of a round: steam ages; steam that has lasted <see cref="MagicRules.SteamRounds"/> round ends clears
    /// (<see cref="SteamChanged"/>); that water has left the battle.
    /// </summary>
    internal static void EndOfRound(BattleState state, List<IBattleEvent> events)
    {
        var cleared = Sorted(state.AgeSteam());
        if (cleared.Count > 0)
        {
            events.Add(new SteamChanged([], cleared));
            UpdateBlind(state, events);
        }
    }

    /// <summary>Water that appears under a living unit soaks it at once (row by row), not only at its turn start.</summary>
    private static void SoakUnitsOn(BattleState state, IEnumerable<GridPos> cells, List<IBattleEvent> events)
    {
        foreach (var unit in cells.OrderBy(c => c.Y).ThenBy(c => c.X).Select(state.UnitAt).OfType<Unit>().ToList())
        {
            if (unit.IsAlive)
            {
                Soak(state, unit, 0, events);
            }
        }
    }

    private static IEnumerable<GridPos> Neighbours(GridPos cell)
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
