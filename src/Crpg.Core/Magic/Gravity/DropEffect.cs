using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Drop (Rulebook §11), cast on oneself: each chosen unit holding <paramref name="Condition"/> (Levitated) within
/// <paramref name="Reach"/> that the caster sees (<see cref="SpellDefinition.ChoosesUnits"/>; none chosen: every such
/// enemy) is hit without a roll: it loses that condition and falls for <paramref name="Damage"/> + Might, or
/// <paramref name="HeavyDamage"/> + Might while it holds <paramref name="HeavyCondition"/>. Then each living enemy of the
/// caster (not an object) within <paramref name="Radius"/> of that landing cell is rolled against for
/// <paramref name="Shockwave"/> (no Might).
/// </summary>
public sealed record DropEffect(
    DiceExpression Damage, DiceExpression HeavyDamage, DiceExpression Shockwave, string HeavyCondition = "heavy",
    int Radius = 1, string Condition = "levitated", int Reach = 8) : SpellEffect;
