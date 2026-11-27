namespace Crpg.Core.Battle.Events;

/// <summary>What a <see cref="DiceRolled"/> was for (the presentation labels and may hide rolls by purpose).</summary>
public enum RollPurpose
{
    /// <summary>Initiative at battle start: d20 + Finesse.</summary>
    Initiative,

    /// <summary>An attack against the target's Defense: d20 + Finesse.</summary>
    Attack,

    /// <summary>Damage of a weapon or spell hit.</summary>
    Damage,

    /// <summary>Damage of a pushed unit hitting an obstacle or another unit.</summary>
    CollisionDamage,

    /// <summary>Damage of a thermal overload.</summary>
    OverloadDamage,

    /// <summary>Fire from a burning cell (Rulebook §4.9).</summary>
    BurnDamage,

    /// <summary>HP regained from a consumable.</summary>
    Healing,

    /// <summary>Mana regained from a consumable.</summary>
    ManaRestore,

    /// <summary>Damage prevented by Absorb Impact (Rulebook §10).</summary>
    Absorb,

    /// <summary>Chemical damage from Poisoned at the start of the unit's turn (Rulebook §7).</summary>
    PoisonDamage,

    /// <summary>Refine's 1d4 picking a random Reagent (Rulebook §17).</summary>
    ReagentRoll,
}
