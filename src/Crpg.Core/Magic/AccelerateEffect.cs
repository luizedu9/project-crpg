using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Accelerate Shot (MAGIC_SPEC §7.9): before the d20 of a physical projectile attack by the caster or an ally in range,
/// the attack gets <paramref name="AttackBonus"/> to hit and <paramref name="BonusDamage"/> in its damage roll.
/// </summary>
public sealed record AccelerateEffect(int AttackBonus, DiceExpression BonusDamage) : ReactionEffect;
