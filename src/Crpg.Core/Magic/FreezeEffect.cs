namespace Crpg.Core.Magic;

/// <summary>
/// Freeze (Rulebook §13): before its units are resolved, the wet cells of the spell's area become ice
/// (<c>TerrainRules.IceRounds</c> round ends). Only the units standing on a freezing cell are resolved — rolled against
/// for the spell's other effects (Pinned) — and units that ignore ground states (Levitated, Buoyant) are unaffected.
/// </summary>
public sealed record FreezeEffect : SpellEffect;
