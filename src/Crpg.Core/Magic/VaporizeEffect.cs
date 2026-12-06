namespace Crpg.Core.Magic;

/// <summary>
/// Vaporize (Rulebook §13), on an area: every wet or icy cell of it boils into steam first (ice thaws and boils, oil
/// there ignites); only the units standing on a boiled cell are resolved — every one, Levitated and Buoyant ones too
/// (the steam scalds them). The spell's other effects (damage, heating) apply to them.
/// </summary>
public sealed record VaporizeEffect : SpellEffect;
