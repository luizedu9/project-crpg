namespace Crpg.Core.Abilities;

/// <summary>What an ability does (spec §3.5). Later: Heal, Buff, Area.</summary>
public enum AbilityKind
{
    /// <summary>Weapon attack against an adjacent target.</summary>
    MeleeAttack,

    /// <summary>Weapon attack at range.</summary>
    RangedAttack,
}
