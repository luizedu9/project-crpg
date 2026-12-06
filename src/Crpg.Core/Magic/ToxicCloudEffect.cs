namespace Crpg.Core.Magic;

/// <summary>
/// Toxic Cloud (Rulebook §16, §4.9): a board effect — a Toxic Cloud fills the spell's area for
/// <c>TerrainRules.ToxicCloudRounds</c> round ends; no unit is rolled against (they are Poisoned when they enter it or
/// start a turn there).
/// </summary>
public sealed record ToxicCloudEffect : SpellEffect;
