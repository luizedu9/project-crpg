namespace Crpg.Core.Battle;

/// <summary>What a pending reaction answers (Rulebook §6.1).</summary>
public enum ReactionTrigger
{
    /// <summary>A hostile unit is walking out of the reactor's melee reach: an opportunity attack.</summary>
    OpportunityAttack,

    /// <summary>A physical projectile hit the reactor or an ally beside it (Deflect, after the roll, before damage).</summary>
    ProjectileHit,

    /// <summary>An enemy's melee attack Hit or Grazed the reactor and has resolved (Cryo Snap, Rulebook §6.1 window 3).</summary>
    MeleeHit,

    /// <summary>A heating spell effect is about to hit the reactor or an ally in range (Quench, Rulebook §13).</summary>
    Heat,

    /// <summary>An enemy is about to roll a melee attack against the reactor (Jolt, before the d20, Rulebook §14).</summary>
    MeleeAttack,

    /// <summary>Another unit's shove, pull or slide is about to move the reactor or an adjacent ally (Anchor, Rulebook §11).</summary>
    ForcedMovement,

    /// <summary>An attack roll against the reactor would Hit, Graze or Critical-hit it (Mirage, Rulebook §15).</summary>
    AttackLanded,

    /// <summary>An attack or spell has just dealt damage to an ally within 3 of the reactor (Reactive Salve, Rulebook §16).</summary>
    AllyHurt,

    /// <summary>
    /// An enemy's attack or spell Hit the reactor or an ally within 3 and is about to give it a condition, heating or
    /// chilling (Equivalence, Rulebook §17).
    /// </summary>
    Afflicted,
}
