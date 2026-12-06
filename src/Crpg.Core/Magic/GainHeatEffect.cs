namespace Crpg.Core.Magic;

/// <summary>
/// The caster gains Heat (Rulebook §9.5): <paramref name="Hit"/> on a Hit (or with no roll), <paramref name="Graze"/> on a
/// Graze, nothing on a Miss. In an area each unit (not object) reached adds its share, at most <paramref name="Max"/> in all
/// (0 = no cap; Endothermic Cone: 1 per unit Hit, at most 4). A gain stops at the maximum; without the Heat pool, nothing.
/// </summary>
public sealed record GainHeatEffect(int Hit, int Graze = 0, int Max = 0) : SpellEffect;
