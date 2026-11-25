using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>A patrolling enemy turned to look <paramref name="Facing"/> (PROJECT_SPEC §3.15.6); its vision cone turns with it.</summary>
public sealed record UnitTurned(UnitId Unit, Facing Facing) : IBattleEvent;
