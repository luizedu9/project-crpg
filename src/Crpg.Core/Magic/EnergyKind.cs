namespace Crpg.Core.Magic;

/// <summary>A resource a spell cost asks the caster to give besides mana (Rulebook §9.2).</summary>
public enum EnergyKind
{
    /// <summary>Kinetic energy: drains the Kinetic pool (Kinetic and Gravity schools, Rulebook §9.4).</summary>
    Kinetic,

    /// <summary>Heat: drains the Heat pool (Thermal school's fire spells, Rulebook §9.5).</summary>
    Heat,

    /// <summary>Catalyst: a Chemistry component (Rulebook §9.8).</summary>
    Catalyst,

    /// <summary>Solvent: a Chemistry component (Rulebook §9.8).</summary>
    Solvent,

    /// <summary>Precipitate: a Chemistry component (Rulebook §9.8).</summary>
    Precipitate,
}
