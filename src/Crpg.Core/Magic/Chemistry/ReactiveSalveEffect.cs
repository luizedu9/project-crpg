using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Reactive Salve (Rulebook §16), a Reaction: after an attack or spell has dealt damage to an ally of the reactor (not
/// the reactor) within <paramref name="Reach"/> cells that still stands, the reactor heals it
/// <paramref name="Amount"/> + Might. Offered once per attack or spell.
/// </summary>
public sealed record ReactiveSalveEffect(DiceExpression Amount, int Reach = 3) : ReactionEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Amount = Amount.Stepped(steps, sidesPerStep) };
}
