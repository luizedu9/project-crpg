namespace Crpg.Core.Conditions;

/// <summary>
/// Superconductor (Rulebook §7, §14): the bearer counts as Charged for lightning, but its clock's (the caster's) own
/// lightning never damages or grounds it; that caster's Arc Discharge may jump to it (even an ally) and Conduit Line may end
/// on it; each jump that leaves it deals <paramref name="JumpBonus"/> more (<c>Magic/Lightning</c>).
/// </summary>
public sealed record Superconducts(Dice.DiceExpression JumpBonus) : ConditionEffect
{
    /// <inheritdoc/>
    public override ConditionEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { JumpBonus = JumpBonus.Stepped(steps, sidesPerStep) };
}
