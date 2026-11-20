namespace Crpg.Core.Battle.Events;

/// <summary>A new round began (first round is 1).</summary>
public sealed record RoundStarted(int Round) : IBattleEvent;
