using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Orbit Lock (Rulebook §11), a two-target spell: each target is rolled against; if both are Hit (not Grazed) they are
/// linked for <paramref name="Rounds"/> round ends and slide <paramref name="CastCells"/> cells toward each other now, then
/// <paramref name="RoundCells"/> at each round end (<c>Orbit</c>). When they meet, each takes <paramref name="Damage"/> +
/// the caster's Might (one roll) and gains <paramref name="Condition"/> (Pinned); the link ends.
/// </summary>
public sealed record OrbitLockEffect(
    DiceExpression Damage, int CastCells = 2, int RoundCells = 1, int Rounds = 2, string Condition = "pinned")
    : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Damage = Damage.Stepped(steps, sidesPerStep) };
}
