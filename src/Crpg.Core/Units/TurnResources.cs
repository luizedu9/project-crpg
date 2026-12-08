using Crpg.Core.Abilities;
using Crpg.Core.Grid;

namespace Crpg.Core.Units;

/// <summary>
/// Per-turn resources (Rulebook §5.2, §4.3): the action tokens left, the movement points left in the current Stride
/// action, the diagonal parity for the 1-2-1-2 rule, how many weapon attacks the unit made and which spells it cast this
/// turn. The reaction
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

    /// <summary>The tokens the turn began with (after Stunned): Haste restores only tokens spent since (Rulebook §10).</summary>
    public int TurnTokens { get; init; }

    /// <summary>
    /// The part of <see cref="Tokens"/> that Haste restored (Rulebook §10): it pays only for Stride actions and weapon
    /// attacks, which spend it first; the Strides and attacks it pays give no kinetic.
    /// </summary>
    public int Restored { get; init; }

    /// <summary>Whether the current Stride action was paid with a restored token (it gives no kinetic).</summary>
    public bool StrideRestored { get; init; }

    /// <summary>Whether the last weapon attack this turn was paid with a restored token (its hit gives no kinetic).</summary>
    public bool AttackRestored { get; init; }

    /// <summary>
    /// The ids of the spells cast this turn, each followed by <c>;</c> (a string keeps the struct's value equality): each
    /// spell at most once per turn (Rulebook §9.2). Null when none.
    /// </summary>
    public string? SpellsCast { get; init; }

    /// <summary>Whether the spell <paramref name="id"/> was cast this turn (Rulebook §9.2).</summary>
    public bool HasCast(AbilityId id) => SpellsCast?.Split(';').Contains(id.Value) == true;

    /// <summary>These resources with the spell <paramref name="id"/> cast this turn.</summary>
    public TurnResources WithCast(AbilityId id) => HasCast(id) ? this : this with { SpellsCast = SpellsCast + id.Value + ";" };

    /// <summary>Tokens left for anything but Strides and weapon attacks: <see cref="Tokens"/> − <see cref="Restored"/>.</summary>
    public int FreeTokens => Tokens - Restored;

    /// <summary>No resources (outside the unit's turn).</summary>
    public static TurnResources None => default;

    /// <summary>Fresh resources at turn start: <paramref name="tokens"/> tokens, no Stride under way, parity 0.</summary>
    public static TurnResources ForTurnStart(int tokens) => new(0, tokens, DiagonalParity: 0) { TurnTokens = tokens };

    /// <summary>
    /// After an action other than walking: the current Stride action ends, so its unused points are lost
    /// (Rulebook §4.3).
    /// </summary>
    public TurnResources EndStride() =>
        this with { MovePoints = 0, SpellMovePoints = 0, StrideGained = false, StrideRestored = false };
}
