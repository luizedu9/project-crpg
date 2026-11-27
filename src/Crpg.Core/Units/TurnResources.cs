using Crpg.Core.Grid;

namespace Crpg.Core.Units;

/// <summary>
/// Per-turn resources (Rulebook §5.2, §4.3): the action tokens left, the movement points left in the current Stride
/// action, the diagonal parity for the 1-2-1-2 rule, and how many weapon attacks the unit made this turn. The reaction
/// is not here: it lasts past the unit's turn (<see cref="Unit.HasReaction"/>).
/// </summary>
/// <param name="MovePoints">Points left in the current Stride action; 0 when none is under way.</param>
/// <param name="Tokens">Action tokens left this turn.</param>
/// <param name="DiagonalParity">Diagonal-step parity this turn (0 = the next diagonal costs 1).</param>
public readonly record struct TurnResources(int MovePoints, int Tokens, int DiagonalParity)
{
    /// <summary>
    /// The part of <see cref="MovePoints"/> granted by spells (Surge's bonus). Spent after the unit's own points; steps
    /// paid with them give no kinetic.
    /// </summary>
    public int SpellMovePoints { get; init; }

    /// <summary>Extra movement points each Stride action gets this turn (Surge, Rulebook §10).</summary>
    public int StrideBonus { get; init; }

    /// <summary>Where the current Stride action began (Rulebook §9.4); meaningful while one is under way.</summary>
    public GridPos StrideOrigin { get; init; }

    /// <summary>Whether the current Stride action already earned its kinetic (once per Stride action).</summary>
    public bool StrideGained { get; init; }

    /// <summary>Weapon, unarmed and natural attacks made this turn (the first costs less, Rulebook §5.2).</summary>
    public int WeaponAttacks { get; init; }

    /// <summary>No resources (outside the unit's turn).</summary>
    public static TurnResources None => default;

    /// <summary>Fresh resources at turn start: <paramref name="tokens"/> tokens, no Stride under way, parity 0.</summary>
    public static TurnResources ForTurnStart(int tokens) => new(0, tokens, DiagonalParity: 0);

    /// <summary>
    /// After an action other than walking: the current Stride action ends, so its unused points are lost
    /// (Rulebook §4.3).
    /// </summary>
    public TurnResources EndStride() => this with { MovePoints = 0, SpellMovePoints = 0, StrideGained = false };
}
