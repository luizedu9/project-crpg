namespace Crpg.Core.Units;

/// <summary>
/// Per-turn resources (spec §3.9): movement pool, actions, diagonal parity for the 1-2-1-2 rule, and bonus actions
/// (equip, unequip, use a consumable — spec §3.12). The reaction is not here: it lasts past the unit's turn
/// (<see cref="Unit.HasReaction"/>).
/// </summary>
public readonly record struct TurnResources(int MovePoints, int Actions, int DiagonalParity, int BonusActions)
{
    /// <summary>
    /// The part of <see cref="MovePoints"/> granted by spells this turn (Haste). Spent after the unit's own points; steps
    /// paid with them give no kinetic (MAGIC_SPEC §3).
    /// </summary>
    public int SpellMovePoints { get; init; }

    /// <summary>No resources (outside the unit's turn).</summary>
    public static TurnResources None => default;

    /// <summary>Fresh resources at turn start: full movement, <paramref name="actions"/> actions and <paramref name="bonusActions"/> bonus actions, parity 0.</summary>
    public static TurnResources ForTurnStart(int speed, int actions, int bonusActions) =>
        new(speed, actions, DiagonalParity: 0, bonusActions);
}
