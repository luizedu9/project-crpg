using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Helper"/> stabilized the Downed hero <paramref name="Unit"/> (Rulebook §3.3): its Bleeding stops dropping
/// at its turn start.
/// </summary>
public sealed record UnitStabilized(UnitId Helper, UnitId Unit) : IBattleEvent;
