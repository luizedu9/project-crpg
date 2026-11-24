namespace Crpg.Core.Battle;

/// <summary>What a pending reaction answers (spec §3.9, MAGIC_SPEC §7.13).</summary>
public enum ReactionTrigger
{
    /// <summary>A hostile unit is walking out of the reactor's melee reach: an opportunity attack.</summary>
    OpportunityAttack,

    /// <summary>The reactor or an ally is about to roll a physical projectile attack (Accelerate Shot, before the d20).</summary>
    ProjectileAttack,

    /// <summary>A physical projectile hit the reactor or an ally beside it (Deflect, after the roll, before damage).</summary>
    ProjectileHit,

    /// <summary>The reactor is about to take damage from a melee attack or a collision (Absorb Impact).</summary>
    MeleeDamage,

    /// <summary>An enemy hit the reactor in melee and its damage is dealt (Cold Snap).</summary>
    MeleeHit,

    /// <summary>A heating spell effect is about to hit the reactor or an ally in range (Quench, MAGIC_SPEC §7.31).</summary>
    Heat,
}
