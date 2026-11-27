using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Unit"/> paid <paramref name="Amount"/> HP to cast with HP (Rulebook §9.3) and now has
/// <paramref name="HpAfter"/>. Not damage: no Resistance, no reactions.
/// </summary>
public sealed record HpSpent(UnitId Unit, int Amount, int HpAfter) : IBattleEvent;
