namespace Crpg.Core.Grid;

/// <summary>Terrain properties of one cell (Rulebook §4.2).</summary>
[Flags]
public enum CellFlags
{
    /// <summary>Not walkable and does not block sight (e.g. a chasm).</summary>
    None = 0,

    /// <summary>Units may stand on and move through the cell.</summary>
    Walkable = 1,

    /// <summary>The cell blocks line of sight (e.g. a wall).</summary>
    BlocksSight = 2,


    /// <summary>Oil (Rulebook §4.9): a walk that enters it stops there. Set on the battle's derived map.</summary>
    Slippery = 8,

    /// <summary>Heavy ground — Press (Rulebook §11), Cyclone (§13): entering costs double movement for every unit, Buoyant ones too.</summary>
    HeavyGround = 16,
}
