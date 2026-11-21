using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Forced move (MAGIC_SPEC §7.1): <paramref name="Unit"/> slid along <paramref name="Path"/> (start cell first; may be just
/// the start when it couldn't move). <paramref name="StoppedEarly"/> when something stopped it before its full distance;
/// <paramref name="BlockedBy"/> is the living unit it ran into, or null for a wall, chasm, corner or map edge.
/// </summary>
public sealed record UnitPushed(
    UnitId Unit, IReadOnlyList<GridPos> Path, bool StoppedEarly, UnitId? BlockedBy) : IBattleEvent
{
    /// <summary>Cells actually moved.</summary>
    public int CellsMoved => Path.Count - 1;
}
