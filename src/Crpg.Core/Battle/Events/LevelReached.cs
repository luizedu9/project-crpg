using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// The hero <paramref name="Unit"/> reached <paramref name="Level"/> (Rulebook §3.4); one event per level gained. Each
/// level raises its max HP and Mana: <paramref name="HpAfter"/> and <paramref name="MaxHp"/> are its HP and max HP
/// at that level, <paramref name="MaxMana"/> its max Mana.
/// </summary>
public sealed record LevelReached(UnitId Unit, int Level, int HpAfter, int MaxHp, int MaxMana) : IBattleEvent;
