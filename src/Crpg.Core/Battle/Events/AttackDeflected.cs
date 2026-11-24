using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Deflect (MAGIC_SPEC §7.10): <paramref name="Reactor"/> raised <paramref name="Target"/>'s AC by
/// <paramref name="ArmorBonus"/> against <paramref name="Attacker"/>'s projectile; the <see cref="AttackRolled"/> that
/// follows is a miss.
/// </summary>
public sealed record AttackDeflected(UnitId Reactor, UnitId Attacker, UnitId Target, int ArmorBonus) : IBattleEvent;
