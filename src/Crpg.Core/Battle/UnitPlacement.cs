using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>One unit entering a battle: its id, content, side, starting cell and facing (EXPLORATION_SPEC §1.3).</summary>
public sealed record UnitPlacement(
    UnitId Id, UnitDefinition Definition, Faction Faction, GridPos Position, Facing Facing = Facing.East);
