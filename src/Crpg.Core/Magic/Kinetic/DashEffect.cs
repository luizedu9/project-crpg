using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Dash Strike (Rulebook §10): the caster dashes up to <paramref name="Cells"/> cells in a straight line to the cell
/// before its target (<see cref="SpellMoves.DashPath"/>), with no Opportunity Attacks and no kinetic, then strikes it with
/// its melee weapon; having moved <paramref name="BonusFrom"/> cells or more, the blow adds <paramref name="Bonus"/>.
/// </summary>
public sealed record DashEffect(int Cells, DiceExpression Bonus, int BonusFrom) : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Bonus = Bonus.Stepped(steps, sidesPerStep) };
}
