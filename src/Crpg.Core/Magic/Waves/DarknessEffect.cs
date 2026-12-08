namespace Crpg.Core.Magic;

/// <summary>
/// Shroud (Rulebook §15, §4.9): a cell effect on an area — darkness covers the area's cells for
/// <c>TerrainRules.DarknessRounds</c> round ends; no unit is rolled against.
/// </summary>
public sealed record DarknessEffect : SpellEffect;
