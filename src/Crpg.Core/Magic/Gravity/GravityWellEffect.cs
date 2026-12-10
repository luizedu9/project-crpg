using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Gravity Well (Rulebook §11), an area effect: each unit slides up to <paramref name="Cells"/> cells toward the area's
/// center (<paramref name="GrazeCells"/> on a Graze), farthest first (ties by initiative), stopping before blocked or
/// occupied cells and at the center; a unit moved at least 1 cell takes <paramref name="Damage"/> + Might (half on a
/// Graze; null: none — Cyclone's damage is its own, Rulebook §13). No collision damage.
/// </summary>
public sealed record GravityWellEffect(int Cells, int GrazeCells, DiceExpression? Damage) : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Damage = Damage?.Stepped(steps, sidesPerStep) };
}
