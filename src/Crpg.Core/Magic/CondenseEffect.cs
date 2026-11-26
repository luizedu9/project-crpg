namespace Crpg.Core.Magic;

/// <summary>
/// Condense (Rulebook §13): the clicked cell — dry, walkable, no object; a unit may stand there — becomes wet.
/// A cell effect: the spell never resolves against the unit on it.
/// </summary>
public sealed record CondenseEffect : SpellEffect;
