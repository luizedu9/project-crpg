namespace Crpg.Core.Battle.Validation;

/// <summary>Why a command is invalid; the UI translates it to text (spec §6.3).</summary>
public enum ValidationReason
{
    /// <summary>The command is valid.</summary>
    None,

    /// <summary><c>Start()</c> has not been called.</summary>
    BattleNotStarted,

    /// <summary>The battle has a winner.</summary>
    BattleOver,

    /// <summary>No unit with that id.</summary>
    UnknownUnit,

    /// <summary>The unit is defeated.</summary>
    UnitDefeated,

    /// <summary>It is another unit's turn.</summary>
    NotYourTurn,

    /// <summary>The cell is outside the map.</summary>
    OutsideMap,

    /// <summary>Move destination is the unit's own cell.</summary>
    AlreadyThere,

    /// <summary>Move destination is not walkable terrain.</summary>
    NotWalkable,

    /// <summary>Move destination holds another unit.</summary>
    Occupied,

    /// <summary>No movement points remain.</summary>
    NoMovementLeft,

    /// <summary>No path within the remaining movement points.</summary>
    Unreachable,

    /// <summary>The unit does not have that ability.</summary>
    UnknownAbility,

    /// <summary>The ability's resource is spent.</summary>
    NoActionLeft,

    /// <summary>The bonus action is spent (equip, unequip, consumables, bonus-action abilities).</summary>
    NoBonusActionLeft,

    /// <summary>Target is outside the ability's range.</summary>
    OutOfRange,

    /// <summary>Target does not satisfy the ability's target rule.</summary>
    InvalidTarget,

    /// <summary>A sight-blocking cell is in the way.</summary>
    NoLineOfSight,

    /// <summary>The item is not in the unit's bag.</summary>
    ItemNotCarried,

    /// <summary>The item is already equipped.</summary>
    AlreadyEquipped,

    /// <summary>The item doesn't fit that slot (or fits no slot).</summary>
    WrongSlot,

    /// <summary>The left hand is blocked by a two-handed weapon.</summary>
    HandBlocked,

    /// <summary>Nothing is equipped in that slot.</summary>
    SlotEmpty,

    /// <summary>The ability needs ammunition the Ammunition slot doesn't hold.</summary>
    NoAmmunition,

    /// <summary>A spell's energy cost can't be paid (kinetic or mana short).</summary>
    NotEnoughResources,

    /// <summary>The unit is Blind (in steam) and the ability is ranged (MAGIC_SPEC §7.29).</summary>
    Blinded,

    /// <summary>Too few wet cells near the caster for a Flow water cost (MAGIC_SPEC §7.29).</summary>
    NotEnoughWater,

    /// <summary>The caster hasn't the cold a spell's thermal cost asks (Ice Wall pays 4 cold: needs thermal ≤ −4).</summary>
    TooWarm,

    /// <summary>The item can't be used (it is not a consumable).</summary>
    NotUsable,

    /// <summary>Using the item would change nothing (a Mana Crystal at full mana).</summary>
    NoEffect,

    /// <summary>A reaction is pending: only its <c>ReactCommand</c> is accepted (spec §3.9).</summary>
    ReactionPending,

    /// <summary>A <c>ReactCommand</c> with no reaction pending.</summary>
    NoReactionPending,

    /// <summary>A <c>ReactCommand</c> from a unit that is not the pending reactor.</summary>
    NotYourReaction,

    /// <summary>A reaction spell can't be cast with a command; it is offered when its trigger happens.</summary>
    ReactionOnly,

    /// <summary>The spell strikes with a melee weapon or innate attack the unit doesn't have (Momentum Strike).</summary>
    NoMeleeAttack,

    /// <summary>The caster hasn't the heat a spell's thermal cost asks (Cauterize pays 2 heat: needs thermal ≥ +2).</summary>
    TooCold,

    /// <summary>The target lacks the condition the spell needs (Detonate: Overheated; Shatter: Frostbite).</summary>
    TargetLacksCondition,

    /// <summary>Thermal Transfer at thermal 0: no heat or cold to move.</summary>
    NoThermalToMove,

    /// <summary>A spell that takes two targets (Arc, Lodestone) was given only the first.</summary>
    SecondTargetMissing,

    /// <summary>A two-target spell's targets can't see each other (a wall between them).</summary>
    TargetsOutOfSight,

    /// <summary>
    /// A grouped reaction answer that takes an offer not in the group, two for one reactor, or one spell twice (spec §3.9).
    /// </summary>
    InvalidReactionChoice,

    /// <summary>Outside combat (EXPLORATION_SPEC §1.2): turns, abilities, consumables and reactions wait for a combat.</summary>
    NotInCombat,

    /// <summary>An exploration move during a combat.</summary>
    InCombat,

    /// <summary>Only a living party member can lead or use the inventory outside combat.</summary>
    NotInParty,
}
