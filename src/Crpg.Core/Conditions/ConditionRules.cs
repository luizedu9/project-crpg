using Crpg.Core.Abilities;

namespace Crpg.Core.Conditions;

/// <summary>How active conditions change rule numbers. The only place rules read condition effects.</summary>
public static class ConditionRules
{
    /// <summary>
    /// <paramref name="damage"/> dealt with an ability (weapon or spell) of <paramref name="delivery"/> after every matching
    /// <see cref="DamageDealtModifier"/>, applied in order. Never below <paramref name="minimum"/>.
    /// </summary>
    public static int ModifyDamageDealt(
        IEnumerable<ActiveCondition> conditions, Delivery delivery, int damage, int minimum)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        var result = conditions
            .SelectMany(c => c.Definition.Effects.OfType<DamageDealtModifier>())
            .Where(m => m.Delivery == delivery)
            .Aggregate(damage, (value, modifier) => modifier.Apply(value));
        return Math.Max(minimum, result);
    }

    /// <summary>
    /// <paramref name="speed"/> (movement points at the start of a turn) after every <see cref="SpeedModifier"/>, in
    /// order (Arrested halves it).
    /// </summary>
    public static int ModifySpeed(IEnumerable<ActiveCondition> conditions, int speed)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions
            .SelectMany(c => c.Definition.Effects.OfType<SpeedModifier>())
            .Aggregate(speed, (value, modifier) => modifier.Apply(value));
    }

    /// <summary>The AC bonus against attacks of <paramref name="delivery"/> from every <see cref="ArmorModifier"/> (Ice Armor).</summary>
    public static int ArmorBonus(IEnumerable<ActiveCondition> conditions, Delivery delivery)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions
            .SelectMany(c => c.Definition.Effects.OfType<ArmorModifier>())
            .Where(m => m.Delivery == delivery)
            .Sum(m => m.Bonus);
    }

    /// <summary>False while a condition with <see cref="NoReactions"/> is active (Arrested).</summary>
    public static bool AllowsReactions(IEnumerable<ActiveCondition> conditions)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return !conditions.Any(c => c.Definition.Effects.OfType<NoReactions>().Any());
    }

    /// <summary>Whether a unit with <paramref name="conditions"/> can use ranged abilities (Blind: no).</summary>
    public static bool AllowsRangedAttacks(IEnumerable<ActiveCondition> conditions) =>
        !conditions.Any(c => c.Definition.Effects.OfType<NoRangedAttacks>().Any());

    /// <summary>Whether a unit with <paramref name="conditions"/> provokes opportunity attacks when it moves (Slipstream: no).</summary>
    public static bool ProvokesOpportunityAttacks(IEnumerable<ActiveCondition> conditions) =>
        !conditions.Any(c => c.Definition.Effects.OfType<NoOpportunityAttacks>().Any());

    /// <summary>Whether lightning conducts through a unit with <paramref name="conditions"/> (Wet, MAGIC_SPEC §7.29).</summary>
    public static bool ConductsLightning(IEnumerable<ActiveCondition> conditions) =>
        conditions.Any(c => c.Definition.Effects.OfType<ConductsLightning>().Any());

    /// <summary>The auras the conditions give their holder (Magnetic Aura's <see cref="ChargeAura"/>).</summary>
    public static IEnumerable<ChargeAura> Auras(IEnumerable<ActiveCondition> conditions)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions.SelectMany(c => c.Definition.Effects.OfType<ChargeAura>());
    }
}
