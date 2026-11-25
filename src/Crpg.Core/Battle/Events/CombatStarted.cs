using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Spotter"/> saw <paramref name="Seen"/> (EXPLORATION_SPEC §1.4); <paramref name="Combatants"/> fight, in
/// placement order. The initiative rolls and <see cref="BattleStarted"/> follow.
/// </summary>
public sealed record CombatStarted(UnitId Spotter, UnitId Seen, IReadOnlyList<UnitId> Combatants) : IBattleEvent;
