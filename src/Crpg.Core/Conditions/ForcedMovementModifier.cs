namespace Crpg.Core.Conditions;

/// <summary>
/// Scales the cells of every shove, pull or slide on the holder, rounded down (Rulebook §4.4): Heavy × ½, Buoyant × 2.
/// </summary>
public sealed record ForcedMovementModifier(int Numerator, int Denominator) : ConditionEffect
{
    /// <summary><paramref name="cells"/> scaled and rounded down.</summary>
    public int Apply(int cells) => cells * Numerator / Denominator;
}
