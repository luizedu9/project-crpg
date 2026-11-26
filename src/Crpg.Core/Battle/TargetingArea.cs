using Crpg.Core.Grid;

namespace Crpg.Core.Battle;

/// <summary>Highlight data for ability targeting (PROJECT_SPEC §5), computed with the same rules as execution.</summary>
/// <param name="VisibleCells">In range and visible (or the ability ignores LOS).</param>
/// <param name="BlockedCells">In range but without line of sight (shown dimmed).</param>
/// <param name="ValidTargets">Cells where using the ability now would be accepted (outlined).</param>
public sealed record TargetingArea(
    IReadOnlyList<GridPos> VisibleCells, IReadOnlyList<GridPos> BlockedCells, IReadOnlyList<GridPos> ValidTargets);
