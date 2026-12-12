using Crpg.Core.Dice;
using Crpg.Core.Abilities;

namespace Crpg.Core.Magic;

/// <summary>
/// Fusion (Rulebook §17): the target must hold <paramref name="WetCondition"/> or stand on water (the fuel). After the
/// spell's damage and condition land, the water is used up (its Wet and its cells' water), and every other unit within
/// <paramref name="Radius"/> takes <paramref name="Flash"/> of <paramref name="FlashType"/> (no Might; half on a
/// Graze), each checked with the target's d20 against its own Defense.
/// </summary>
public sealed record FusionEffect(
    DiceExpression Flash, int Radius = 2, DamageType FlashType = DamageType.Luminous, string WetCondition = "wet")
    : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Flash = Flash.Stepped(steps, sidesPerStep) };
}
