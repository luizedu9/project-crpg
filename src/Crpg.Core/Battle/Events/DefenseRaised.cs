using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Bulwark (Rulebook §16): <paramref name="Reactor"/> raised <paramref name="Target"/>'s Defense by
/// <paramref name="DefenseBonus"/> against <paramref name="Attacker"/>'s ranged attack, before its roll.
/// </summary>
public sealed record DefenseRaised(UnitId Reactor, UnitId Attacker, UnitId Target, int DefenseBonus) : IBattleEvent;
