namespace Crpg.Core.Conditions;

/// <summary>
/// Lightning conducts through the holder as if it had the spell's conductor (Wet, Rulebook §4.9): chain jumps reach
/// it, and Ball Lightning and Grid Collapse strike it. Lightning grounds only its conductor, so this condition stays.
/// </summary>
public sealed record ConductsLightning : ConditionEffect;
