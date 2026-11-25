using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Enemies outside the combat joined it (EXPLORATION_SPEC §1.4: they saw a party member or were hurt), after their
/// initiative rolls; <paramref name="TurnOrder"/> is the whole order now (they act last).
/// </summary>
public sealed record CombatJoined(IReadOnlyList<UnitId> Units, IReadOnlyList<UnitId> TurnOrder) : IBattleEvent;
