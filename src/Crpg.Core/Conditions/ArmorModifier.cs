using Crpg.Core.Abilities;

namespace Crpg.Core.Conditions;

/// <summary>Adds <paramref name="Bonus"/> to the unit's AC against attacks of <paramref name="Delivery"/> (Ice Armor: melee +2).</summary>
public sealed record ArmorModifier(Delivery Delivery, int Bonus) : ConditionEffect;
