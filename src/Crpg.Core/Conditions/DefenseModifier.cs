using Crpg.Core.Abilities;

namespace Crpg.Core.Conditions;

/// <summary>
/// Adds <paramref name="Bonus"/> to the unit's Defense against attacks of <paramref name="Delivery"/>, or against every
/// attack when it is null (Cryo Shell: melee +2; Stoneskin +2; Corroded −2). Bonuses don't stack, penalties do
/// (Rulebook §2.2).
/// </summary>
public sealed record DefenseModifier(Delivery? Delivery, int Bonus) : ConditionEffect;
