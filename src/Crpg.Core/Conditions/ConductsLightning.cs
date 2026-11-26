namespace Crpg.Core.Conditions;

/// <summary>
/// Lightning conducts through the holder as if it had the spell's conductor (Wet, Rulebook §4.9): chain jumps reach
/// it and Conduit Line accepts it as an end. Lightning grounds only its conductor, so this condition stays.
/// </summary>
public sealed record ConductsLightning : ConditionEffect;
