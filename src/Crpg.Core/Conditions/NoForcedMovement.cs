namespace Crpg.Core.Conditions;

/// <summary>The holder can't be shoved, pulled or slid (Pinned; Rulebook §4.4). The effect's other damage still applies.</summary>
public sealed record NoForcedMovement : ConditionEffect;
