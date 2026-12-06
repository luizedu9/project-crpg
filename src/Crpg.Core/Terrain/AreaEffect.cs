namespace Crpg.Core.Terrain;

/// <summary>Effects that fill cells without being ground (Rulebook §4.1, §4.9).</summary>
public enum AreaEffect
{
    /// <summary>Blocks ranged lines passing through; units inside are Blind.</summary>
    Steam,

    /// <summary>
    /// A Toxic Cloud (Rulebook §4.9): a unit that enters it or starts its turn inside becomes Poisoned (no roll); it
    /// doesn't block sight. A chemical state.
    /// </summary>
    ToxicCloud,

    /// <summary>Shroud's darkness: units outside can't target units inside at range.</summary>
    Darkness,

    /// <summary>Electrify's cells (Rulebook §4.9): entering or starting a turn there shocks a unit once per Electrify.</summary>
    Electrified,

    /// <summary>A Ball Lightning orb (Rulebook §14): it strikes at each round end while it lasts; it can't be targeted.</summary>
    BallLightning,

    /// <summary>Lighten's gravity zone (Rulebook §11): every unit inside is Buoyant while it stays there.</summary>
    Lighten,

    /// <summary>
    /// Press's gravity zone (Rulebook §11): entering a cell costs double movement for every unit; units inside
    /// lose Buoyant and Levitated and can't gain them.
    /// </summary>
    Press,

    /// <summary>
    /// A Gravity Well (Rulebook §11): at each round end every unit inside slides 1 cell toward its centre (no roll, no
    /// damage); the centre of each cell is in <c>BattleState.Wells</c>.
    /// </summary>
    GravityWell,

    /// <summary>
    /// Downpour's weather zone (Rulebook §13): when cast and at each round end, its dry cells become wet, its burning cells
    /// go out and every unit inside becomes Wet.
    /// </summary>
    Downpour,

    /// <summary>
    /// Heat Wave's weather zone (Rulebook §13): a unit that enters it or starts its turn inside receives a heating effect;
    /// its water dries without steam, its ice thaws, its oil ignites.
    /// </summary>
    HeatWave,

    /// <summary>
    /// Tempest's weather zone (Rulebook §13): at each round end every unit inside takes <c>1d6</c> Physical (no roll, no
    /// Might) and becomes Wet and Charged.
    /// </summary>
    Tempest,

    /// <summary>
    /// Hush (Rulebook §15): a weather zone of silence — units inside can't cast spells, Reaction spells included
    /// (<c>Magic.Waves.IsSilenced</c>).
    /// </summary>
    Hush,
}
