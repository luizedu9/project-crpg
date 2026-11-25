namespace Crpg.Core.Battle.Events;

/// <summary>
/// Every enemy in the combat is defeated while others remain on the map (EXPLORATION_SPEC §1.5); the clean-up events
/// (pools to 0, conditions removed, steam and Ice Walls gone) and <see cref="ExplorationStarted"/> follow.
/// </summary>
public sealed record CombatEnded : IBattleEvent;
