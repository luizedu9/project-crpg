using Crpg.Core.Abilities;

namespace Crpg.Core.Conditions;

/// <summary>
/// Scales the damage the unit <b>deals</b> with abilities (weapons and spells) of <paramref name="Delivery"/> by
/// <paramref name="Numerator"/>/<paramref name="Denominator"/>, rounded up (half of 5 = 3), e.g. Overheated: melee × 1/2.
/// </summary>
public sealed record DamageDealtModifier(Delivery Delivery, int Numerator, int Denominator) : ConditionEffect
{
    /// <summary><paramref name="damage"/> scaled and rounded up.</summary>
    public int Apply(int damage) => ((damage * Numerator) + Denominator - 1) / Denominator;
}
