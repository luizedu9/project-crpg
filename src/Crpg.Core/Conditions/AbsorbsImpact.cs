using Crpg.Core.Dice;

namespace Crpg.Core.Conditions;

/// <summary>
/// Each melee or collision damage the bearer takes is reduced by <paramref name="Reduction"/> (rolled each time, to 0 at
/// least), and the bearer gains that much Kinetic after the damage, a gain (Braced, Rulebook §7, §9.4) —
/// <c>Battle/Reactions.TakeDamage</c>.
/// </summary>
public sealed record AbsorbsImpact(DiceExpression Reduction) : ConditionEffect
{
    /// <inheritdoc/>
    public override ConditionEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Reduction = Reduction.Stepped(steps, sidesPerStep) };
}
