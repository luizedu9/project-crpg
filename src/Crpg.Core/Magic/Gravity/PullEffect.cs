using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Gravitic Pull (Rulebook §11): the target is pulled up to <paramref name="Cells"/> cells straight toward the caster
/// (<paramref name="GrazeCells"/> on a Graze), stopping beside the caster without a collision; stopped early by anything
/// else it takes <paramref name="CollisionDamage"/> + Might (split in half with a unit it hits).
/// </summary>
public sealed record PullEffect(int Cells, int GrazeCells, DiceExpression CollisionDamage) : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { CollisionDamage = CollisionDamage.Stepped(steps, sidesPerStep) };
}
