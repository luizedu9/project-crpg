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
    /// Cyclone's weather zone (Rulebook §13): a unit that enters it or ends its turn inside gets Chilled applied; at each
    /// round end, every unit inside slides 1 cell toward its centre (<c>Magic.WeatherCentre</c>).
    /// </summary>
    Cyclone,

    /// <summary>
    /// Heat Wave's weather zone (Rulebook §13): a unit that enters it or ends its turn inside receives a heating effect;
    /// its ice thaws into water, its water boils into steam, its oil ignites.
    /// </summary>
    HeatWave,

    /// <summary>
    /// Tempest's weather zone (Rulebook §13): rains on its cells when cast; a unit that enters it or ends its turn inside
    /// becomes Wet and Charged.
    /// </summary>
    Tempest,

    /// <summary>
    /// Hush (Rulebook §15): a weather zone of silence — units inside can't cast spells, Reaction spells included
    /// (<c>Magic.Waves.IsSilenced</c>).
    /// </summary>
    Hush,

    /// <summary>
    /// Slipstream's tailwind (Rulebook §13): a weather zone of its caster's side (<c>BattleState.Tailwinds</c>). That side's
    /// units inside provoke no Opportunity Attacks when they move and get +2 to each Stride; enemies inside get −2.
    /// </summary>
    Slipstream,
}
