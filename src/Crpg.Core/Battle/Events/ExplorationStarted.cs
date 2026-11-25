namespace Crpg.Core.Battle.Events;

/// <summary>The party explores (PROJECT_SPEC §3.15.1): at the start of an exploration encounter and after each won combat.</summary>
public sealed record ExplorationStarted : IBattleEvent;
