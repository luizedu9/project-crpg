namespace Crpg.Core.Conditions;

/// <summary>
/// Adds <paramref name="Bonus"/> to the unit's Defense against every attack (Stoneskin +2; Corroded −2). Bonuses don't
/// stack, penalties do (Rulebook §2.2).
/// </summary>
public sealed record DefenseModifier(int Bonus) : ConditionEffect;
