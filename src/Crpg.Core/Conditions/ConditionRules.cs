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
    /// <paramref name="speed"/> (movement points at the start of a turn) after every <see cref="StrideModifier"/>, in
    /// order (Arrested halves it).
    /// </summary>
    public static int ModifyStride(IEnumerable<ActiveCondition> conditions, int speed)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions
            .SelectMany(c => c.Definition.Effects.OfType<StrideModifier>())
            .Aggregate(speed, (value, modifier) => modifier.Apply(value));
    }

    /// <summary>
    /// The Defense bonus against attacks of <paramref name="delivery"/>: the highest positive <see cref="DefenseModifier"/>
    /// (Cryo Shell) — bonuses don't stack (Rulebook §2.2); 0 when none.
    /// </summary>
    public static int DefenseBonus(IEnumerable<ActiveCondition> conditions, Delivery delivery) =>
        Modifiers(conditions, delivery).Where(b => b > 0).DefaultIfEmpty(0).Max();

    /// <summary>The Defense penalties against attacks of <paramref name="delivery"/>, all summed (negative or 0).</summary>
    public static int DefensePenalty(IEnumerable<ActiveCondition> conditions, Delivery delivery) =>
        Modifiers(conditions, delivery).Where(b => b < 0).Sum();

    private static IEnumerable<int> Modifiers(IEnumerable<ActiveCondition> conditions, Delivery delivery)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions
            .SelectMany(c => c.Definition.Effects.OfType<DefenseModifier>())
            .Where(m => m.Delivery == delivery)
            .Select(m => m.Bonus);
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

    /// <summary>Whether lightning conducts through a unit with <paramref name="conditions"/> (Wet, Rulebook §4.9).</summary>
    public static bool ConductsLightning(IEnumerable<ActiveCondition> conditions) =>
        conditions.Any(c => c.Definition.Effects.OfType<ConductsLightning>().Any());

    /// <summary>The auras the conditions give their holder (Magnetic Aura's <see cref="ChargeAura"/>).</summary>
    public static IEnumerable<ChargeAura> Auras(IEnumerable<ActiveCondition> conditions)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        return conditions.SelectMany(c => c.Definition.Effects.OfType<ChargeAura>());
    }
}
