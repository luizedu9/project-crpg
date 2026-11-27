namespace Crpg.Core.Conditions;

/// <summary>
/// No effect by itself: each stack multiplies the HP a unit pays to cast with HP (Corruption, Rulebook §9.3) —
/// <see cref="ConditionRules.Corruption"/>.
/// </summary>
public sealed record HpCastingMultiplier : ConditionEffect;
