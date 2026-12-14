namespace Crpg.Core.Conditions;

/// <summary>
/// Boosted (Rulebook §7, §14): the bearer starts its next turn with <paramref name="Tokens"/> more action tokens
/// (<c>Battle/CommandExecutor</c>); the condition lasts until that turn ends.
/// </summary>
public sealed record TokenGain(int Tokens) : ConditionEffect;
