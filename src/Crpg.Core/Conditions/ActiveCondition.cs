namespace Crpg.Core.Conditions;

/// <summary>A condition on a unit right now.</summary>
/// <param name="Definition">What it is and does.</param>
/// <param name="TurnsLeft">Own turns still to come in which it is active.</param>
/// <param name="AppliedThisTurn">
/// True when it was applied during the unit's own turn: that turn's end doesn't count, only future turns do.
/// </param>
public sealed record ActiveCondition(ConditionDefinition Definition, int TurnsLeft, bool AppliedThisTurn);
