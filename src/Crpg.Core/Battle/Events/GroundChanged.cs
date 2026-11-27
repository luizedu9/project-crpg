using Crpg.Core.Grid;
using Crpg.Core.Terrain;

namespace Crpg.Core.Battle.Events;

/// <summary>Why a ground state changed (Rulebook §4.9).</summary>
public enum GroundChangeCause
{
    /// <summary>A water spell took it from its source cells.</summary>
    Cost,

    /// <summary>A spell's water (or other ground) landed.</summary>
    Spell,

    /// <summary>An object was destroyed or melted and left its terrain (Cryo Barrier → water).</summary>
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

    /// <summary>Freeze turned water into ice.</summary>
    Freeze,

    /// <summary>A timed ground state ran out (a fire burnt out) or the combat ended.</summary>
    Expire,

    /// <summary>A Matter spell took stone from the cells, leaving rubble (Rulebook §16).</summary>
    Stone,

    /// <summary>Ground Slide smoothed rubble back to plain ground (Rulebook §16).</summary>
    Smoothed,

    /// <summary>Eclipse put out a fire (Rulebook §15).</summary>
    Eclipse,

    /// <summary>Refine harvested rubble back to plain ground (Rulebook §17).</summary>
    Refined,

    /// <summary>Quicklime dried a wet cell without steam (Rulebook §17).</summary>
    Dried,

    /// <summary>Oil Slick oiled the cells (Rulebook §17).</summary>
    Oiled,
}

/// <summary>
/// <paramref name="State"/> appeared on <paramref name="Added"/> or left <paramref name="Removed"/>, row by row
/// (Rulebook §4.9).
/// </summary>
public sealed record GroundChanged(
    GroundState State, IReadOnlyList<GridPos> Added, IReadOnlyList<GridPos> Removed, GroundChangeCause Cause)
    : IBattleEvent;
