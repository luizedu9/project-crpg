using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Ricochet (Rulebook §10): after a Hit (not a Graze) on the first target, the shot bounces to another enemy within
/// <paramref name="Range"/> of it that it can see (<see cref="SpellMoves.BounceTarget"/>): a new roll for
/// <paramref name="Damage"/> + Might, without the shot's bonus.
/// </summary>
public sealed record BounceEffect(int Range, DiceExpression Damage) : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Damage = Damage.Stepped(steps, sidesPerStep) };
}
