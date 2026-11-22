namespace Crpg.Core.Abilities;

/// <summary>Where an ability comes from (ATTRIBUTES_SPEC §2).</summary>
public enum AbilitySource
{
    /// <summary>Granted by a weapon; usable while that weapon is in hand.</summary>
    Weapon,

    /// <summary>Belongs to the body (e.g. a bite); always usable.</summary>
    Innate,

    /// <summary>A known spell: energy cost, school and effects (MAGIC_SPEC).</summary>
    Spell,
}
