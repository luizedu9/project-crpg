using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// The hero <paramref name="Unit"/> reached <paramref name="Level"/> (Rulebook §3.4); one event per level gained.
/// Levelling up has no effect yet.
/// </summary>
public sealed record LevelReached(UnitId Unit, int Level) : IBattleEvent;
