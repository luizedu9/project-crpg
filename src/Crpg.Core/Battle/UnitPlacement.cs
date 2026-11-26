using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// One unit entering a battle: its id, content, side, starting cell, facing (Rulebook §18) and patrol radius
/// (Rulebook §18; 0 = stands still, only enemies patrol).
/// </summary>
public sealed record UnitPlacement(
    UnitId Id,
    UnitDefinition Definition,
    Faction Faction,
    GridPos Position,
    Facing Facing = Facing.East,
    int PatrolRadius = 0);
