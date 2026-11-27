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

    /// <summary>Water and air; moves what is on the ground and shifts the caster's thermal (Rulebook §4.9, §13).</summary>
    Flow,

    /// <summary>Solids; takes stone from plain ground beside the caster, leaving rubble (Rulebook §16).</summary>
    Matter,

    /// <summary>Mass and weight; spends Kinetic to make units Heavy, Buoyant or Levitated and to pull them (Rulebook §11).</summary>
    Gravity,

    /// <summary>Light and darkness; spends Charged units, and its darkness spells charge the caster (Rulebook §15).</summary>
    Light,

    /// <summary>Reactions; spends Reagents from the caster's bag, and Refine turns rubble into Reagents (Rulebook §17).</summary>
    Chemistry,
}
