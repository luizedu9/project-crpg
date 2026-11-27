namespace Crpg.Core.Conditions;

/// <summary>Adds <paramref name="Bonus"/> to the unit's attack rolls (Dazzled: −2).</summary>
public sealed record AttackRollModifier(int Bonus) : ConditionEffect;
