namespace Crpg.Core.Battle;

/// <summary>What a pending reaction answers (Rulebook §6.1).</summary>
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

    /// <summary>An enemy hit the reactor in melee and its damage is dealt (Cryo Snap).</summary>
    MeleeHit,

    /// <summary>A heating spell effect is about to hit the reactor or an ally in range (Quench, Rulebook §13).</summary>
    Heat,

    /// <summary>An enemy is about to roll a melee attack against the reactor (Repel, before the d20, Rulebook §14).</summary>
    MeleeAttack,

    /// <summary>Before the d20 of an enemy's ranged attack or ranged spell aimed at you or an adjacent ally (Bulwark).</summary>
    RangedAttack,

    /// <summary>Another unit's shove, pull or slide is about to move the reactor or an adjacent ally (Anchor, Rulebook §11).</summary>
    ForcedMovement,

    /// <summary>An attack roll against the reactor would Hit, Graze or Critical-hit it (Mirage, Rulebook §15).</summary>
    AttackLanded,

    /// <summary>Acid or poison is about to give the reactor or an ally within 3 Corroded or Poisoned (Neutralize, Rulebook §17).</summary>
    Condition,
}
