using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Chain Reaction (Rulebook §17): each enemy in the area takes <paramref name="PerState"/> more damage per chemical state on it
/// before the cast (Poisoned, Corroded, Radiated, oil under it, a Toxic Cloud on its cell), at most
/// <paramref name="MaxBonus"/> of them; after the rolls every chemical state in the area is consumed, allies' included.
/// </summary>
public sealed record ChainReactionEffect(DiceExpression PerState, int MaxBonus = 2) : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { PerState = PerState.Stepped(steps, sidesPerStep) };
}
