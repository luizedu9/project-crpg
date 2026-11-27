using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Thermal changes that may pass the limits (Rulebook §9.5): past the maximum the unit gains Overheated, past the
/// minimum Frostbite; its thermal resets to 0 and it takes the overload damage (Fire or Ice). Reaching a limit exactly is
/// safe. During a spell (<see cref="Open"/> … <see cref="Flush"/>) a unit's overload waits until all the spell's thermal
/// changes are done. Objects (a Cryo Barrier) never overload: their thermal just changes, and they melt when warm enough
/// (Rulebook §12.4).
/// </summary>
internal static class ThermalShock
{
    /// <summary>Shifts <paramref name="unit"/>'s thermal by <paramref name="delta"/>, overloading if it passes a limit.</summary>
    internal static void Shift(
        BattleState state,
        Unit unit,
        int delta,
        ResourceChangeCause cause,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        var thermal = unit.Thermal;
        if (unit.IsObject)
        {
            StateOps.ChangePool(unit, PoolKind.Thermal, delta, cause, events);
            WallRaiser.MeltIfWarm(state, unit, events);
            return;
        }

        if (state.ThermalOverflow is { } overflow)
        {
            // inside a spell: the pool shows the clamped value; what passed the limit waits for Flush
            var value = thermal.Value + overflow.GetValueOrDefault(unit.Id) + delta;
            var after = thermal.WithValue(value);
            StateOps.SetPool(unit, PoolKind.Thermal, after, cause, events);
            overflow[unit.Id] = value - after.Value;
            return;
        }

        if (thermal.CanAdd(delta))
        {
            StateOps.ChangePool(unit, PoolKind.Thermal, delta, cause, events);
            return;
        }

        Overload(state, unit, delta > 0, dice, events);
    }

    /// <summary>Starts collecting overloads for one spell; false when a spell already collects them (nothing to flush).</summary>
    internal static bool Open(BattleState state)
    {
        if (state.ThermalOverflow is not null)
        {
            return false;
        }

        state.ThermalOverflow = [];
        return true;
    }

    /// <summary>
    /// The end of a spell's thermal changes: every unit still past a limit overloads now. Returns the units that did
    /// (for defeats); nothing happens once the battle has ended.
    /// </summary>
    internal static IReadOnlyList<Unit> Flush(BattleState state, IDiceRoller dice, List<IBattleEvent> events)
    {
        var overflow = state.ThermalOverflow ?? [];
        state.ThermalOverflow = null;
        var overloaded = new List<Unit>();
        foreach (var (id, excess) in overflow)
        {
            var unit = state.GetUnit(id);
            if (excess == 0 || !unit.IsAlive || state.Phase == BattlePhase.Ended)
            {
                continue;
            }

            Overload(state, unit, excess > 0, dice, events);
            overloaded.Add(unit);
        }

        return overloaded;
    }

    private static void Overload(BattleState state, Unit unit, bool hot, IDiceRoller dice, List<IBattleEvent> events)
    {
        var rules = state.Rules;
        StateOps.SetPool(unit, PoolKind.Thermal, unit.Thermal.WithValue(0), ResourceChangeCause.Overload, events);
        StateOps.ApplyCondition(state, unit, hot ? rules.Conditions.Overheated : rules.Conditions.Frostbite, null, events);
        var type = hot ? DamageType.Fire : DamageType.Ice;
        var damage = RollEvents.Roll(
            unit.Id, RollPurpose.OverloadDamage, rules.Magic.ThermalOverloadDamage, dice, events, type);
        StateOps.Damage(unit, damage, type, events);
    }
}
