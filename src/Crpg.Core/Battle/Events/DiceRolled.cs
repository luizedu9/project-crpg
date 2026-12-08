using Crpg.Core.Abilities;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Dice were rolled — emitted for every roll, just before the event it decides (<see cref="AttackRolled"/>,
/// <see cref="DamageDealt"/>, <see cref="UnitHealed"/>, …). <paramref name="Dice"/> are the faces in roll order,
/// <paramref name="Modifier"/> the flat part (expression bonus + attribute), <paramref name="Total"/> the result used
/// (may exceed dice + modifier when the minimum damage on hit applied). <paramref name="Check"/> is set for rolls
/// against a number (attacks vs Defense). <paramref name="Shared"/>: an area's one roll, used by every unit it reaches
/// (Rulebook §4.7); <paramref name="Repeat"/>: that roll again for a later unit (the same faces, already shown).
/// </summary>
public sealed record DiceRolled(
    UnitId Roller,
    UnitId? Target,
    RollPurpose Purpose,
    IReadOnlyList<DieResult> Dice,
    int Modifier,
    int Total,
    RollCheck? Check = null,
    DamageType? DamageType = null,
    bool Shared = false,
    bool Repeat = false) : IBattleEvent;
