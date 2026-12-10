using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>Heals the target by <paramref name="Amount"/> + the caster's Might, up to its max HP (Tincture).</summary>
public sealed record HealingEffect(DiceExpression Amount) : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Amount = Amount.Stepped(steps, sidesPerStep) };
}
