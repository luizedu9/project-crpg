namespace Crpg.Core.Battle.Events;

/// <summary>
/// A combat was won (Rulebook §18): Field Rest (<see cref="UnitHealed"/> per surviving hero) and Attunement
/// (<see cref="ResourceChanged"/> with cause <c>Attunement</c>) follow, before <see cref="ExplorationStarted"/>.
/// </summary>
public sealed record FieldRest : IBattleEvent;
