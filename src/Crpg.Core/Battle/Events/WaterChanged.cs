using Crpg.Core.Grid;

namespace Crpg.Core.Battle.Events;

/// <summary>Why the water on the ground changed (MAGIC_SPEC §7.29).</summary>
public enum WaterChangeCause
{
    /// <summary>A water spell took it from its source cells.</summary>
    Cost,

    /// <summary>A water spell's water landed.</summary>
    Spell,

    /// <summary>A melted Ice Wall left its cells wet.</summary>
    Melt,

    /// <summary>An Ice Wall raised on wet cells froze their water into itself.</summary>
    Freeze,

    /// <summary>Fire turned it into steam.</summary>
    Evaporate,

    /// <summary>Condense made it from the air.</summary>
    Condense,
}

/// <summary>Cells became wet (<paramref name="Added"/>) or dry (<paramref name="Removed"/>), row by row (MAGIC_SPEC §7.29).</summary>
public sealed record WaterChanged(
    IReadOnlyList<GridPos> Added, IReadOnlyList<GridPos> Removed, WaterChangeCause Cause) : IBattleEvent;
