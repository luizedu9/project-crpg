using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>Haste (MAGIC_SPEC §7.7): <paramref name="Unit"/> gains <paramref name="Points"/> movement points this turn.</summary>
public sealed record MovePointsGained(UnitId Unit, int Points, int MovePointsAfter) : IBattleEvent;
