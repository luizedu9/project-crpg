using Crpg.Core.Abilities;
using Crpg.Core.Dice;

namespace Crpg.Core.Conditions;

/// <summary>
/// At the start of the bearer's turn it takes <paramref name="Damage"/> of <paramref name="Type"/> — no roll to hit, no
/// Might (Poisoned: <c>1d4</c> Chemical, Rulebook §5.3, §7).
/// </summary>
public sealed record StartOfTurnDamage(DiceExpression Damage, DamageType Type) : ConditionEffect
{
    /// <inheritdoc/>
    public override ConditionEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Damage = Damage.Stepped(steps, sidesPerStep) };
}
