namespace Crpg.Core.Battle.Events;

/// <summary>
/// Every enemy in the combat is defeated while others remain on the map (Rulebook §18); the clean-up events
/// (pools to 0, conditions removed, steam and passing objects gone) and <see cref="ExplorationStarted"/> follow.
/// </summary>
public sealed record CombatEnded : IBattleEvent;
