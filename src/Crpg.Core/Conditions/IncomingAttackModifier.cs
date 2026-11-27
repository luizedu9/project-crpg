using Crpg.Core.Abilities;

namespace Crpg.Core.Conditions;

/// <summary>Attack rolls of <paramref name="Delivery"/> against the holder get <paramref name="Bonus"/> (Levitated: ranged +2).</summary>
public sealed record IncomingAttackModifier(Delivery Delivery, int Bonus) : ConditionEffect;
