namespace Crpg.Core.Conditions;

/// <summary>
/// Lightning conducts through the holder as if it had the spell's conductor (Wet, MAGIC_SPEC §7.29): chain jumps reach
/// it and Arc accepts it as an end. Lightning grounds only its conductor, so this condition stays.
/// </summary>
public sealed record ConductsLightning : ConditionEffect;
