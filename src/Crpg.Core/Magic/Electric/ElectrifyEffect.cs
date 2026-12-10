using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Electrify (Rulebook §4.9, §14): a board effect, no roll — the area's cells, and every wet cell connected to a wet one
/// among them, are electrified until the end of the next round (<see cref="Electricity.Electrify"/>). A unit that enters
/// or starts its turn there takes <paramref name="Damage"/> Electric (no roll, no Might) and becomes Charged, at most once
/// from the same Electrify.
/// </summary>
public sealed record ElectrifyEffect(DiceExpression Damage) : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Damage = Damage.Stepped(steps, sidesPerStep) };
}
