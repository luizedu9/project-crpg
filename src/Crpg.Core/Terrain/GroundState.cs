namespace Crpg.Core.Terrain;

/// <summary>
/// What lies on a walkable cell (Rulebook §4.1, §4.9). A cell can hold several (wet and oiled); ice replaces water.
/// </summary>
public enum GroundState
{
    /// <summary>A wet cell: soaks units, feeds Flow spells, boils into steam.</summary>
    Water,

    /// <summary>Frozen water: not wet; thaws back to water after its round ends or at once under heat.</summary>
    Ice,

    /// <summary>Broken stone: entering costs double movement; permanent.</summary>
    Rubble,

    /// <summary>Oil: walking onto it ends the Stride; heat ignites it.</summary>
    Oil,

    /// <summary>Burning oil: entering it or starting a turn on it burns; lights the cells around it.</summary>
    Burning,
}
