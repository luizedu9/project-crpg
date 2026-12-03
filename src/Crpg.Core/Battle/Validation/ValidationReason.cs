namespace Crpg.Core.Battle.Validation;

/// <summary>Why a command is invalid; the UI translates it to text (PROJECT_SPEC §3.3).</summary>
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

    /// <summary>
    /// Not enough action tokens left this turn for the command (Rulebook §5.2): a Stride, an ability, equipping or an
    /// item.
    /// </summary>
    NoTokensLeft,

    /// <summary>No path the unit can walk with its remaining movement points and tokens.</summary>
    Unreachable,

    /// <summary>The unit does not have that ability.</summary>
    UnknownAbility,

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

    /// <summary>The unit is Blind (in steam) and the ability is ranged (Rulebook §4.9).</summary>
    Blinded,

    /// <summary>The target stands in darkness and the user, outside it, is beyond melee reach (Rulebook §4.9).</summary>
    TargetInDarkness,

    /// <summary>Too few wet cells near the caster for a Flow water cost (Rulebook §4.9).</summary>
    NotEnoughWater,

    /// <summary>Too few plain ground cells within 1 of the caster for a Matter stone cost (Rulebook §16).</summary>
    NotEnoughStone,

    /// <summary>No Charged unit — the caster or one within 2 — for a Light cost to spend (Rulebook §15).</summary>
    NoChargeToSpend,

    /// <summary>The target is Veiled and the user, its enemy, is farther than 1 cell (Rulebook §15).</summary>
    TargetVeiled,

    /// <summary>
    /// Ground Slide's destination (Rulebook §16) isn't 1–3 cells in a straight line from its target, or a wall, edge,
    /// blocked corner or unit is in the way.
    /// </summary>
    InvalidDestination,

    /// <summary>The caster hasn't the cold a spell's thermal cost asks (Cryo Barrier pays 4 cold: needs thermal ≤ −4).</summary>
    TooWarm,

    /// <summary>The item can't be used (it is not a consumable).</summary>
    NotUsable,

    /// <summary>Using the item would change nothing (a Mana Shard at full mana).</summary>
    NoEffect,

    /// <summary>A reaction is pending: only its <c>ReactCommand</c> is accepted (Rulebook §6.1).</summary>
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

    /// <summary>A spell that takes two targets (Conduit Line) was given only the first.</summary>
    SecondTargetMissing,

    /// <summary>A two-target spell's targets can't see each other (a wall between them).</summary>
    TargetsOutOfSight,

    /// <summary>A two-target spell's targets are farther apart than its pair range (Shift Mass: 6, Rulebook §11).</summary>
    TargetsTooFar,

    /// <summary>A melee attack by or at a Levitated unit (Rulebook §7).</summary>
    Levitated,

    /// <summary>
    /// Chosen cells the spell can't take: too many, repeated, outside its area, not wet, or a spell that picks none
    /// (Flashpoint, Rulebook §12.3).
    /// </summary>
    InvalidChosenCell,

    /// <summary>
    /// A grouped reaction answer that takes an offer not in the group, two for one reactor, or one spell twice (Rulebook §6.1).
    /// </summary>
    InvalidReactionChoice,

    /// <summary>Outside combat (PROJECT_SPEC §4.7): turns, abilities, consumables and reactions wait for a combat.</summary>
    NotInCombat,

    /// <summary>An exploration move during a combat.</summary>
    InCombat,

    /// <summary>Only a living party member can lead or use the inventory outside combat.</summary>
    NotInParty,

    /// <summary>A Chemistry spell whose Reagents aren't all in the caster's bag (Rulebook §8.5).</summary>
    NotEnoughReagents,

    /// <summary>Refine with fewer rubble cells within 1 of the caster than it takes (Rulebook §17).</summary>
    NotEnoughRubble,

    /// <summary>A collect command for a drop that isn't on the ground (never dropped, or already collected; Rulebook §8.6).</summary>
    NoSuchDrop,

    /// <summary>A buy from a unit that isn't a living vendor (Rulebook §8.7).</summary>
    NotAVendor,

    /// <summary>A buy of an item the vendor doesn't sell.</summary>
    NotForSale,

    /// <summary>A buy of an item the vendor has none of left.</summary>
    SoldOut,

    /// <summary>A buy the buyer can't pay for, or gold given beyond what the giver has (Rulebook §8.7).</summary>
    NotEnoughGold,

    /// <summary>A hand-over to someone who isn't another living hero (Rulebook §8.1).</summary>
    InvalidRecipient,

    /// <summary>A hand-over of a quantity below 1, or more than the bag holds.</summary>
    InvalidAmount,

    /// <summary>An unlinked world tick (solo walks) that also names a party destination, or walks one hero twice.</summary>
    InvalidWalkers,

    /// <summary>Stabilize on a Downed ally that is already stabilized (Rulebook §3.3).</summary>
    AlreadyStabilized,

    /// <summary>Administer with no Vitality Salve in the user's own bag (Rulebook §3.3).</summary>
    NoSalve,
}
