namespace Crpg.Core.Grid;

/// <summary>A pathfinding node: a cell plus the diagonal parity on arrival (parity changes future costs).</summary>
internal readonly record struct SearchState(GridPos Pos, int Parity);
