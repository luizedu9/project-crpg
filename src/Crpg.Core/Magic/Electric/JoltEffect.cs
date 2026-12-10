using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Jolt (Rulebook §14): a reaction when an enemy is about to roll a melee attack against the caster. Automatic: the attack
/// is lost (its tokens are spent) and the attacker takes <paramref name="Damage"/> + the caster's Might Electric, no roll;
/// if it is still Charged, it is grounded (Charged ends, a heating effect, Rulebook §9.7). Its cost draws one Charged.
/// </summary>
public sealed record JoltEffect(DiceExpression Damage) : ReactionEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Damage = Damage.Stepped(steps, sidesPerStep) };
}
