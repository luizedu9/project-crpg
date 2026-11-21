namespace Crpg.Core.Abilities;

/// <summary>What an ability does (spec §3.5). Later: Heal, Buff, Area.</summary>
public enum AbilityKind
{
    /// <summary>Weapon attack against an adjacent target.</summary>
    MeleeAttack,

    /// <summary>Weapon attack at range.</summary>
    RangedAttack,

    /// <summary>A spell (MAGIC_SPEC): energy cost + effects; rolls a plain d20 vs AC against enemies.</summary>
    Spell,
}
