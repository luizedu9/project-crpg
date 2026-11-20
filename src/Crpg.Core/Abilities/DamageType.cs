namespace Crpg.Core.Abilities;

/// <summary>Damage type (spec §3.5). Carried on events; no resistances in v1.</summary>
public enum DamageType
{
    /// <summary>Blades.</summary>
    Slashing,

    /// <summary>Arrows, spears, daggers.</summary>
    Piercing,

    /// <summary>Clubs, fists.</summary>
    Bludgeoning,
}
