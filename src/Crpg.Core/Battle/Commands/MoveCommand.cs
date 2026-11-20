using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>Walk the cheapest path to <paramref name="Destination"/>, spending movement points (§3.4).</summary>
public sealed record MoveCommand(UnitId Unit, GridPos Destination) : ICommand;
