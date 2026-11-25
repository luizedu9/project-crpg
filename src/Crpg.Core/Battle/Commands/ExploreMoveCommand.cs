using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// Outside combat (EXPLORATION_SPEC §1.2): <paramref name="Unit"/> leads the party to <paramref name="Destination"/>; the
/// other party members follow. No movement points; an enemy seeing the party stops the walk and starts a combat.
/// </summary>
public sealed record ExploreMoveCommand(UnitId Unit, GridPos Destination) : ICommand;
