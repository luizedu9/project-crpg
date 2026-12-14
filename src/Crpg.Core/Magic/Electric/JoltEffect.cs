using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Jolt (Rulebook §14): a reaction when an enemy walks into the caster's melee reach. An attack roll: on a Hit the mover
/// takes <paramref name="Damage"/> + the caster's Might Electric (a Graze half) and becomes Charged. It never grounds.
/// </summary>
public sealed record JoltEffect(DiceExpression Damage) : ReactionEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Damage = Damage.Stepped(steps, sidesPerStep) };
}
