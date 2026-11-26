using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>A patrolling enemy turned to look <paramref name="Facing"/> (Rulebook §18); its vision cone turns with it.</summary>
public sealed record UnitTurned(UnitId Unit, Facing Facing) : IBattleEvent;
