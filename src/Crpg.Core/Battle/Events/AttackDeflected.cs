using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Deflect (Rulebook §10): <paramref name="Reactor"/> raised <paramref name="Target"/>'s Defense by
/// <paramref name="DefenseBonus"/> against <paramref name="Attacker"/>'s projectile; the <see cref="AttackRolled"/> that
/// follows is a miss.
/// </summary>
public sealed record AttackDeflected(UnitId Reactor, UnitId Attacker, UnitId Target, int DefenseBonus) : IBattleEvent;
