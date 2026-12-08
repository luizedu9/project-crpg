namespace Crpg.Core.Magic;

/// <summary>
/// The caster gains Heat (Rulebook §9.5): <paramref name="Hit"/> on a Hit, Critical or Graze (or with no roll), nothing
/// on a Miss. In an area each unit (not object) reached adds its share, at most <paramref name="Max"/> in all (0 = no cap;
/// Endothermic Cone: 1 per unit Hit, at most 4), and the cast also gives <paramref name="Fixed"/> once, whatever the rolls
/// (Endothermic Cone 2). A gain stops at the maximum; without the Heat pool, nothing.
/// </summary>
public sealed record GainHeatEffect(int Hit, int Max = 0, int Fixed = 0) : SpellEffect;
