using Crpg.Core.Abilities;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// An attack roll: natural d20, total with the attacker's Finesse, the effective AC it was compared to (base + the
/// target's Might or Finesse bonus for <paramref name="Delivery"/>), and the result.
/// </summary>
public sealed record AttackRolled(
    UnitId Attacker, UnitId Target, int NaturalRoll, int Total, int TargetAc, bool Hit, bool Critical, Delivery Delivery)
    : IBattleEvent;
