using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Juggernaut (Rulebook §10): each enemy passed slides <paramref name="Cells"/> cell aside (<see cref="SpellMoves.Aside"/>);
/// in an area the direction is from the caster toward the unit, snapped to the 8 directions. Stopped early, it takes
/// <paramref name="CollisionDamage"/> (+ the caster's Might when <paramref name="AddsMight"/>), split in half with a
/// unit it hits, like Push. An area spell slides its units farthest first.
/// </summary>
public sealed record SlideEffect(int Cells, DiceExpression CollisionDamage, bool AddsMight) : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { CollisionDamage = CollisionDamage.Stepped(steps, sidesPerStep) };
}
