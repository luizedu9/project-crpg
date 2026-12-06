using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Ricochet (Rulebook §10): the shot that hit <paramref name="From"/> bounced to <paramref name="To"/>, another enemy;
/// its own roll follows.
/// </summary>
public sealed record ShotRicocheted(UnitId From, UnitId To) : IBattleEvent;
