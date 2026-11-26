using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// One real-time tick of the world outside combat (PROJECT_SPEC §4.7, Rulebook §18): while exploring the party led by
/// <paramref name="Unit"/> takes one step toward <paramref name="Destination"/> (null = it stands; followers still close
/// up), then every patrolling enemy outside combat gets its turn on the clock, then the detection check. During a combat
/// only the patrols move (no destination). The game sends it on a timer.
/// </summary>
public sealed record WorldTickCommand(UnitId Unit, GridPos? Destination = null) : ICommand;
