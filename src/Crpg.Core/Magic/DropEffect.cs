using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Drop (Rulebook §11): the target (which must hold the spell's <c>TargetCondition</c>, Levitated) is hit without a
/// roll: it loses that condition and falls for <paramref name="Damage"/> + Might, or <paramref name="HeavyDamage"/> +
/// Might while it holds <paramref name="HeavyCondition"/>. Then each living enemy of the caster (not an object) within
/// <paramref name="Radius"/> of the landing cell is rolled against for <paramref name="Shockwave"/> (no Might).
/// </summary>
public sealed record DropEffect(
    DiceExpression Damage, DiceExpression HeavyDamage, DiceExpression Shockwave, string HeavyCondition = "heavy",
    int Radius = 1) : SpellEffect;
