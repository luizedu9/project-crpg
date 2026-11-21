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

    /// <summary>Target is outside the ability's range.</summary>
    OutOfRange,

    /// <summary>Target does not satisfy the ability's target rule.</summary>
    InvalidTarget,

    /// <summary>A sight-blocking cell is in the way.</summary>
    NoLineOfSight,

    /// <summary>The unit does not carry that weapon.</summary>
    WeaponNotCarried,

    /// <summary>That weapon is already in hand.</summary>
    AlreadyEquipped,

    /// <summary>A spell's energy cost can't be paid (kinetic or mana short).</summary>
    NotEnoughResources,

    /// <summary>A heat cost would take the caster below the thermal minimum.</summary>
    TooColdToGiveHeat,

    /// <summary>A cold cost would take the caster above the thermal maximum.</summary>
    TooHotToGiveCold,
}
