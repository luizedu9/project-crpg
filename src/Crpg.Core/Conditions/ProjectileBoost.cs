using Crpg.Core.Dice;

namespace Crpg.Core.Conditions;

/// <summary>
/// The bearer's next physical projectile gets <paramref name="AttackBonus"/> to its roll and <paramref name="Damage"/> in
/// its damage roll; the condition ends when that shot is fired, whatever it rolls (Accelerated, Rulebook §7, §10) —
/// <c>Battle/Reactions.LoadShot</c>.
/// </summary>
public sealed record ProjectileBoost(int AttackBonus, DiceExpression Damage) : ConditionEffect
{
    /// <inheritdoc/>
    public override ConditionEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Damage = Damage.Stepped(steps, sidesPerStep) };
}
