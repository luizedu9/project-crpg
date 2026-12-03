using Crpg.Core.Exploration;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// One real-time tick of the world outside combat (PROJECT_SPEC §4.7, Rulebook §18). Linked (<paramref name="Solo"/>
/// null): the party outside combat led by <paramref name="Unit"/> takes one step toward <paramref name="Destination"/>
/// (null = it stands; followers still close up) in <paramref name="Formation"/>. Unlinked (<paramref name="Solo"/> given,
/// <paramref name="Destination"/> null): only the listed heroes walk, each one step toward its own destination; the
/// others stand. Then every patrolling enemy outside combat gets its turn on the clock, then the detection check. The
/// game sends it on a timer.
/// </summary>
public sealed record WorldTickCommand(
    UnitId Unit,
    GridPos? Destination = null,
    PartyFormation Formation = PartyFormation.Line,
    IReadOnlyList<SoloWalk>? Solo = null) : ICommand;
