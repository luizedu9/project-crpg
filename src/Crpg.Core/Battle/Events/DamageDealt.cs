using Crpg.Core.Abilities;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Target"/> took <paramref name="Amount"/> damage and now has <paramref name="HpAfter"/> HP (floor 0).
/// <paramref name="Adjusted"/> is what its Resistance (negative) or Vulnerability (positive) changed the incoming damage
/// by (Rulebook §2.3); 0 when neither applied.
/// </summary>
public sealed record DamageDealt(UnitId Target, int Amount, DamageType Type, int HpAfter, int Adjusted = 0) : IBattleEvent;
