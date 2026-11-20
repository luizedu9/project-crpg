using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>One unit entering a battle: its id, content, side and starting cell.</summary>
public sealed record UnitPlacement(UnitId Id, UnitDefinition Definition, Faction Faction, GridPos Position);
