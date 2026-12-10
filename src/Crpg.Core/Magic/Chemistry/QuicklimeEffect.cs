using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Quicklime (Rulebook §16), an area spell: against a unit holding <paramref name="WetCondition"/>, after the spell's
/// damage, also <paramref name="FireDamage"/> Fire (no Might; halved on a Graze) and, on a Hit, a heating effect (§9.6;
/// Quench may cancel it) — Wet ends and its cell dries without steam. After the rolls every wet cell in the area dries
/// without steam and the oil in it ignites.
/// </summary>
public sealed record QuicklimeEffect(DiceExpression FireDamage, string WetCondition = "wet") : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { FireDamage = FireDamage.Stepped(steps, sidesPerStep) };
}
