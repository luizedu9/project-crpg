namespace Crpg.Core.Battle;

/// <summary>
/// Answers reactions without pausing the battle: true = react, false = decline, null = ask (the command stops with a
/// <see cref="PendingReaction"/>). The game answers for AI-controlled units and asks the player for the rest.
/// </summary>
public delegate bool? ReactionPolicy(PendingReaction reaction);
