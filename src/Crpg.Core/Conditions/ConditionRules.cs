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
}
