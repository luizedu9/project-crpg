using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Reactor"/> raised <paramref name="Target"/>'s Defense by <paramref name="DefenseBonus"/> against
/// <paramref name="Attacker"/>'s attack: Bulwark (Rulebook §16, a ranged attack, before its roll) or Cryo Shell
/// (Rulebook §12.3, the reactor's own Defense against a melee attack that would land; the roll is judged again).
/// </summary>
public sealed record DefenseRaised(UnitId Reactor, UnitId Attacker, UnitId Target, int DefenseBonus) : IBattleEvent;
