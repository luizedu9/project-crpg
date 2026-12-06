namespace Crpg.Core.Magic;

/// <summary>The schools of magic (PROJECT_SPEC §4.5).</summary>
public enum SpellSchool
{
    /// <summary>Motion and force; spends kinetic energy.</summary>
    Kinetic,

    /// <summary>Heat and cold: heating and chilling effects; fire spends Heat, cold gains it (Rulebook §9.5, §12).</summary>
    Thermal,

    /// <summary>Electricity and magnetism; marks units Charged and sends lightning through them (Rulebook §14).</summary>
    Electric,

    /// <summary>Weather, advanced Thermal: water, ice, steam, wind and weather zones; uses Heat (Rulebook §13).</summary>
    Atmosphere,

    /// <summary>Mass and weight; spends Kinetic to make units Heavy, Buoyant or Levitated and to pull them (Rulebook §11).</summary>
    Gravity,

    /// <summary>
    /// Waves, advanced Electric: light, darkness, sound and silence; spends Charged units (also inside its own area), and
    /// its darkness and silence charge the caster (Rulebook §15).
    /// </summary>
    Waves,

    /// <summary>Mix and apply: acid, poison, oil, remedies; spends Catalyst, Solvent and Precipitate (Rulebook §9.8, §16).</summary>
    Chemistry,

    /// <summary>
    /// Advanced Chemistry: converts terrain, exchanges conditions and places, recycles and releases chemical states; the
    /// same components (Rulebook §17). Every spell needs an input that already exists.
    /// </summary>
    Transmutation,
}
