using Crpg.Core.Dice;

namespace Crpg.Core.Conditions;

/// <summary>
/// Searing Weapon (Rulebook §12): while it lasts, each of the bearer's weapon Hits (a Basic Weapon Attack or an
/// opportunity attack, not a spell) deals <paramref name="Damage"/> Fire more, as its own damage, and gives the target a
/// heating effect. A Graze gets neither.
/// </summary>
public sealed record WeaponHeat(DiceExpression Damage) : ConditionEffect
{
    /// <inheritdoc/>
    public override ConditionEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Damage = Damage.Stepped(steps, sidesPerStep) };
}
