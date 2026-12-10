using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Drop (Rulebook §11), on one unit holding <paramref name="Condition"/> (Levitated; the spell's target condition) is
/// a hit without a roll: it loses that condition and falls for <paramref name="Damage"/> + Might, or
/// <paramref name="SlowDamage"/> + Might while it holds <paramref name="SlowCondition"/>. Then each living enemy of the
/// caster (not an object) within <paramref name="Radius"/> of that landing cell is rolled against for
/// <paramref name="Shockwave"/> (no Might).
/// </summary>
public sealed record DropEffect(
    DiceExpression Damage, DiceExpression SlowDamage, DiceExpression Shockwave, string SlowCondition = "slow",
    int Radius = 1, string Condition = "levitated") : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with
        {
            Damage = Damage.Stepped(steps, sidesPerStep),
            SlowDamage = SlowDamage.Stepped(steps, sidesPerStep),
            Shockwave = Shockwave.Stepped(steps, sidesPerStep),
        };
}
