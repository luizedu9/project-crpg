using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Unit"/> regained <paramref name="Amount"/> HP (after the cap at max HP), now <paramref name="HpAfter"/>.</summary>
public sealed record UnitHealed(UnitId Unit, int Amount, int HpAfter) : IBattleEvent;
