using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>Damage the target by <paramref name="Damage"/> (dice rolled twice on a critical, bonus once; at least 1).</summary>
public sealed record DamageEffect(DiceExpression Damage) : SpellEffect;
