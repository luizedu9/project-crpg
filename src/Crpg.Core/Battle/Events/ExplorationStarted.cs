namespace Crpg.Core.Battle.Events;

/// <summary>The party explores (EXPLORATION_SPEC §1.1): at the start of an exploration encounter and after each won combat.</summary>
public sealed record ExplorationStarted : IBattleEvent;
