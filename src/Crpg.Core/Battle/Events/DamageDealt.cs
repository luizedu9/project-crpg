using Crpg.Core.Abilities;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Target"/> took <paramref name="Amount"/> damage and now has <paramref name="HpAfter"/> HP (floor 0).</summary>
public sealed record DamageDealt(UnitId Target, int Amount, DamageType Type, int HpAfter) : IBattleEvent;
