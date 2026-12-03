namespace Crpg.Core.Abilities;

/// <summary>Damage type (Rulebook §2.3); Resistance and Vulnerability are per type.</summary>
public enum DamageType
{
    /// <summary>Weapons, impacts, projectiles, collisions, stone, water, wind, gravity.</summary>
    Physical,

    /// <summary>Heat and fire.</summary>
    Fire,

    /// <summary>Cold and frost.</summary>
    Ice,

    /// <summary>Lightning and charge.</summary>
    Electric,

    /// <summary>Acids, poisons, reactive compounds.</summary>
    Chemical,

    /// <summary>Focused light.</summary>
    Luminous,
}
