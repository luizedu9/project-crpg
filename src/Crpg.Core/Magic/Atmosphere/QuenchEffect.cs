namespace Crpg.Core.Magic;

/// <summary>
/// Quench (Rulebook §13): when a heating spell effect would hit the caster or an ally in range, the heat is cancelled
/// (no heating effect, no drying, no steam); the unit becomes Wet and the water the cost took lands on its cell. The
/// damage still applies.
/// </summary>
public sealed record QuenchEffect : ReactionEffect;
