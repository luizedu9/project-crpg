namespace Crpg.Core.Conditions;

/// <summary>
/// Stunned (Rulebook §7): the bearer starts its next turn with <paramref name="Tokens"/> fewer action tokens
/// (<c>Battle/CommandExecutor</c>); the condition lasts until that turn ends.
/// </summary>
public sealed record TokenLoss(int Tokens) : ConditionEffect;
