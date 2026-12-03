using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// A hero entered (<paramref name="Sneaking"/> true) or left stealth by choice (Rulebook §18). Joining a combat also ends
/// stealth, without this event (<see cref="CombatStarted"/>, <see cref="CombatJoined"/>).
/// </summary>
public sealed record SneakChanged(UnitId Unit, bool Sneaking) : IBattleEvent;
