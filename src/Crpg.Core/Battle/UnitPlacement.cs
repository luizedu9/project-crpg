using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// One unit entering a battle: its id, content, side, starting cell, facing (Rulebook §18), patrol radius
/// (Rulebook §18; 0 = stands still, only enemies patrol) and whether it lies hidden in ambush until it joins a combat
/// (Rulebook §18; enemies of an exploration encounter only).
/// </summary>
public sealed record UnitPlacement(
    UnitId Id,
    UnitDefinition Definition,
    Faction Faction,
    GridPos Position,
    Facing Facing = Facing.East,
    int PatrolRadius = 0,
    bool Hidden = false);
