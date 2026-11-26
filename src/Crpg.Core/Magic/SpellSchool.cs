namespace Crpg.Core.Magic;

/// <summary>The schools of magic (PROJECT_SPEC §4.5).</summary>
public enum SpellSchool
{
    /// <summary>Motion and force; spends kinetic energy.</summary>
    Kinetic,

    /// <summary>Body heat and cold; shifts the caster's thermal.</summary>
    Thermal,

    /// <summary>Electricity and magnetism; marks units Charged and sends lightning through them (Rulebook §14).</summary>
    Electric,

    /// <summary>Water and air; moves what is on the ground (Rulebook §4.9).</summary>
    Flow,
}
