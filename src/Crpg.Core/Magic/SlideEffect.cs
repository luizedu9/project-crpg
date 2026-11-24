using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Gust, Wave (Flow, MAGIC_SPEC §7.30–§7.31): the unit hit slides <paramref name="Cells"/> cells in the spell's direction
/// (from the caster toward the clicked cell, snapped to the 8 directions; mass doesn't matter). Stopped early, it takes
/// <paramref name="CollisionDamage"/> (+ the caster's Might when <paramref name="AddsMight"/>), split in half with a
/// unit it hits, like Push. An area spell slides its units farthest first.
/// </summary>
public sealed record SlideEffect(int Cells, DiceExpression CollisionDamage, bool AddsMight) : SpellEffect;
