namespace Crpg.Core.Conditions;

/// <summary>
/// Scales the unit's movement points at the start of its turn by <paramref name="Numerator"/>/<paramref name="Denominator"/>,
/// rounded down (Arrested: Stride × ½, so 6 → 3 and 5 → 2).
/// </summary>
public sealed record StrideModifier(int Numerator, int Denominator) : ConditionEffect
{
    /// <summary><paramref name="stride"/> scaled and rounded down.</summary>
    public int Apply(int stride) => stride * Numerator / Denominator;
}
