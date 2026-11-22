using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Thermal changes that may pass the limits (MAGIC_SPEC §3.3): past the maximum the unit is Overheated, past the minimum
/// it gets Frostbite. Its thermal resets to 0, it gains the condition and takes the overload damage.
/// </summary>
internal static class ThermalShock
{
    /// <summary>
    /// Shifts <paramref name="unit"/>'s thermal by <paramref name="delta"/>, overloading if it would pass a limit; the
    /// condition lasts longer by <paramref name="causer"/>'s Intellect bonus (none when the unit overloads itself:
    /// <paramref name="causer"/> null).
    /// </summary>
    internal static void Shift(
        BattleState state,
        Unit unit,
        int delta,
        ResourceChangeCause cause,
        Unit? causer,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        var thermal = unit.Thermal;
        if (thermal.CanAdd(delta))
        {
            StateOps.ChangePool(unit, PoolKind.Thermal, delta, cause, events);
            return;
        }

        var rules = state.Rules;
        StateOps.SetPool(unit, PoolKind.Thermal, thermal.WithValue(0), ResourceChangeCause.Overload, events);
        var condition = delta > 0 ? rules.Conditions.Overheated : rules.Conditions.Frostbite;
        StateOps.ApplyCondition(state, unit, condition, causer?.ConditionTurnBonus ?? 0, events);
        StateOps.Damage(unit, rules.Magic.ThermalOverloadDamage.Roll(dice), DamageType.Untyped, events);
    }
}
