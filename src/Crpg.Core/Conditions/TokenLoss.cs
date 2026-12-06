namespace Crpg.Core.Conditions;

/// <summary>
/// Stunned (Rulebook §7): the bearer starts its next turn with <paramref name="Tokens"/> fewer action tokens; the condition
/// ends as that turn starts (<c>Battle/CommandExecutor</c>, before <c>StateOps.EndAtTurnStart</c>).
/// </summary>
public sealed record TokenLoss(int Tokens) : ConditionEffect;
