namespace Crpg.Core.Magic;

/// <summary>The schools of magic (MAGIC_SPEC §5).</summary>
public enum SpellSchool
{
    /// <summary>Motion and force; spends kinetic energy.</summary>
    Kinetic,

    /// <summary>Body heat and cold; shifts the caster's thermal.</summary>
    Thermal,

    /// <summary>Electricity and magnetism; marks units Charged and sends lightning through them (MAGIC_SPEC §7.23).</summary>
    Electric,

    /// <summary>Water and air; moves what is on the ground (MAGIC_SPEC §7.29).</summary>
    Flow,
}
