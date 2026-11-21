namespace Crpg.Core.Magic;

/// <summary>What a spell cost asks the caster to give (MAGIC_SPEC §4, §4.1).</summary>
public enum EnergyKind
{
    /// <summary>Kinetic energy: drains the Kinetic pool.</summary>
    Kinetic,

    /// <summary>Body heat: lowers the caster's Thermal (heat-giving spells).</summary>
    Heat,

    /// <summary>Body cold: raises the caster's Thermal (cold-giving spells).</summary>
    Cold,
}
