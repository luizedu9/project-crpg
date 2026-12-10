namespace Crpg.Core.Conditions;

/// <summary>
/// Every step the holder walks costs double movement (Slow; Rulebook §4.3, §7) — like heavy ground, and not again on it.
/// Forced movement is unaffected.
/// </summary>
public sealed record DoublesMovementCost : ConditionEffect;
