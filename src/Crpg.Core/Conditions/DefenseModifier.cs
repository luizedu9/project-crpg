using Crpg.Core.Abilities;

namespace Crpg.Core.Conditions;

/// <summary>Adds <paramref name="Bonus"/> to the unit's Defense against attacks of <paramref name="Delivery"/> (Cryo Shell: melee +2).</summary>
public sealed record DefenseModifier(Delivery Delivery, int Bonus) : ConditionEffect;
