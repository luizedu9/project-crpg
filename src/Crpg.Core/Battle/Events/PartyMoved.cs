using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// The party walked outside combat (EXPLORATION_SPEC §1.2), in lockstep: every path has the same length, one cell per
/// tick (start cell first); a unit that waited a tick repeats its cell.
/// </summary>
public sealed record PartyMoved(IReadOnlyList<UnitPath> Paths) : IBattleEvent;

/// <summary>One unit's cells in a <see cref="PartyMoved"/>, start cell first.</summary>
public sealed record UnitPath(UnitId Unit, IReadOnlyList<GridPos> Cells);
