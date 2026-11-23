using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Unit"/> used one consumable <paramref name="ItemId"/> from its bag; <paramref name="Remaining"/> are
/// left (0 = gone). Its effects follow (<see cref="ResourceChanged"/> with cause <c>Item</c>).
/// </summary>
public sealed record ItemUsed(UnitId Unit, string ItemId, int Remaining) : IBattleEvent;
