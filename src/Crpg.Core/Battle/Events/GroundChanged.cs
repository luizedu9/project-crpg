using Crpg.Core.Grid;
using Crpg.Core.Terrain;

namespace Crpg.Core.Battle.Events;

/// <summary>Why a ground state changed (Rulebook §4.9).</summary>
public enum GroundChangeCause
{
    /// <summary>A spell's water (or other ground) landed.</summary>
    Spell,

    /// <summary>An object was destroyed or melted and left its terrain (<c>BattleObject.Leaves</c>).</summary>
    ObjectGone,

    /// <summary>An object was placed on the cells, replacing their ground.</summary>
    ObjectPlaced,

    /// <summary>Heat turned water into steam.</summary>
    Evaporate,

    /// <summary>Condense made water from the air.</summary>
    Condense,

    /// <summary>Heat set oil on fire (and the fire spread through connected oil).</summary>
    Ignite,

    /// <summary>Ice thawed back into water (round end, heat, end of combat).</summary>
    Thaw,

    /// <summary>Rime or the cold turned water into ice (Rulebook §13).</summary>
    Freeze,

    /// <summary>A timed ground state ran out (a fire burnt out) or the combat ended.</summary>
    Expire,

    /// <summary>Siphon Heat drew a cell's fire out (Rulebook §12).</summary>
    Siphoned,

    /// <summary>Quicklime dried a wet cell without steam (Rulebook §16).</summary>
    Dried,

    /// <summary>Oil Slick oiled the cells (Rulebook §16).</summary>
    Oiled,

    /// <summary>A Transmutation spell converted, moved or removed it (Transmute, Transpose, Fixation, Fission; Rulebook §17).</summary>
    Transmuted,

    /// <summary>Downpour's rain wet the cells or put their fire out (Rulebook §13).</summary>
    Rain,
}

/// <summary>
/// <paramref name="State"/> appeared on <paramref name="Added"/> or left <paramref name="Removed"/>, row by row
/// (Rulebook §4.9).
/// </summary>
public sealed record GroundChanged(
    GroundState State, IReadOnlyList<GridPos> Added, IReadOnlyList<GridPos> Removed, GroundChangeCause Cause)
    : IBattleEvent;
