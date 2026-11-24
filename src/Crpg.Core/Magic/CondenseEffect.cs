namespace Crpg.Core.Magic;

/// <summary>
/// Condense (MAGIC_SPEC §7.30): the clicked cell — dry, walkable, no ambient object; a unit may stand there — becomes wet.
/// A cell effect: the spell never resolves against the unit on it.
/// </summary>
public sealed record CondenseEffect : SpellEffect;
