using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Mirage (Rulebook §15): <paramref name="Reactor"/> (the target) lowered <paramref name="Attacker"/>'s attack one tier;
/// the <see cref="AttackRolled"/> that follows shows the lowered outcome.
/// </summary>
public sealed record AttackMiraged(UnitId Reactor, UnitId Attacker, UnitId Target) : IBattleEvent;
