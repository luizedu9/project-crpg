namespace Crpg.Core.Magic;

/// <summary>
/// Oil Slick (Rulebook §16, §4.9): a board effect on an area — every walkable cell of it without an object becomes oiled
/// (on water and ice it floats on top); oil landing on a burning cell catches fire at once and spreads through connected
/// oil. No unit is rolled against.
/// </summary>
public sealed record OilEffect : SpellEffect;
