using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Units walked outside combat on one world tick (PROJECT_SPEC §4.7, Rulebook §18): the party's step and the patrols' steps,
/// all at the same time. Each path is its start cell and the cell it ended on.
/// </summary>
public sealed record UnitsWalked(IReadOnlyList<UnitPath> Paths) : IBattleEvent;

/// <summary>One unit's cells in a <see cref="UnitsWalked"/>, start cell first.</summary>
public sealed record UnitPath(UnitId Unit, IReadOnlyList<GridPos> Cells);
