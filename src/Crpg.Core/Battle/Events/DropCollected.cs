using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Unit"/> collected <paramref name="Drop"/> into its bag after the fight (Rulebook §8.6, §18); it now
/// holds <paramref name="Total"/> of that item.
/// </summary>
public sealed record DropCollected(UnitId Unit, Drop Drop, int Total) : IBattleEvent;
