using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>Surge (Rulebook §10): <paramref name="Unit"/> gains <paramref name="Points"/> movement points this turn.</summary>
public sealed record MovePointsGained(UnitId Unit, int Points, int MovePointsAfter) : IBattleEvent;
