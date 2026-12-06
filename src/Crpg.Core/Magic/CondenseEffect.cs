namespace Crpg.Core.Magic;

/// <summary>
/// Condense (Rulebook §13), on an area: a board effect — every dry cell of it (walkable, no object; a unit may stand
/// there) becomes wet, soaking the units on it. No roll; the spell's <see cref="GainHeatEffect"/> goes to the caster.
/// </summary>
public sealed record CondenseEffect : SpellEffect;
