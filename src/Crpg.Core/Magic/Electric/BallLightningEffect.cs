using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Ball Lightning (Rulebook §5.4, §14): an orb on the clicked empty cell that can't be targeted. At each of the next
/// <paramref name="Strikes"/> round ends it strikes every Charged or Wet enemy within <paramref name="Radius"/> of
/// its cell — one roll for all, <paramref name="Damage"/> + Might Electric, lightning (<see cref="Electricity.StrikeOrbs"/>).
/// </summary>
public sealed record BallLightningEffect(int Strikes, int Radius, DiceExpression Damage) : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Damage = Damage.Stepped(steps, sidesPerStep) };
}
