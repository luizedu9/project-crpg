using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Momentum Strike (Rulebook §10): a hit with the caster's melee attack that adds one <paramref name="BonusDie"/> per
/// <paramref name="KineticPerDie"/> kinetic the cast spent (points left over add nothing; a Critical doubles them like
/// every damage die). The hit gives no kinetic.
/// </summary>
public sealed record MomentumStrikeEffect(int KineticPerDie, DiceExpression BonusDie) : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { BonusDie = BonusDie.Stepped(steps, sidesPerStep) };

    /// <summary>The bonus dice for <paramref name="kinetic"/> spent (7 kinetic at 3 per die → <c>2d4</c>); null below one die.</summary>
    public DiceExpression? BonusDice(int kinetic)
    {
        var count = kinetic / Math.Max(1, KineticPerDie) * BonusDie.Count;
        return count > 0 ? new DiceExpression(count, BonusDie.Sides) : null;
    }
}
