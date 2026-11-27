namespace Crpg.Core.Magic;

/// <summary>
/// Smoke Pot (Rulebook §17, §4.9): a board effect on an area — smoke fills its cells for
/// <c>TerrainRules.SmokeRounds</c> round ends; no unit is rolled against.
/// </summary>
public sealed record SmokeEffect : SpellEffect;
