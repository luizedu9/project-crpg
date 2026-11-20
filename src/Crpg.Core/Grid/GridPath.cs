namespace Crpg.Core.Grid;

/// <summary>
/// A walkable path: <see cref="Cells"/> runs from the start cell to the destination (both included),
/// each consecutive pair one step apart.
/// </summary>
/// <param name="Cells">Start, every intermediate cell, destination.</param>
/// <param name="Cost">Total movement points spent.</param>
/// <param name="EndParity">Diagonal parity (0 or 1) after walking the path; feeds the next move this turn.</param>
public sealed record GridPath(IReadOnlyList<GridPos> Cells, int Cost, int EndParity)
{
    /// <summary>The cell the path starts on.</summary>
    public GridPos Start => Cells[0];

    /// <summary>The cell the path ends on.</summary>
    public GridPos Destination => Cells[^1];

    /// <summary>Number of steps (cells entered).</summary>
    public int StepCount => Cells.Count - 1;
}
