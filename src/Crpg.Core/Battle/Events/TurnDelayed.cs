using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Dilation (Rulebook §11): <paramref name="Unit"/>'s place in the initiative moved to the end; <paramref name="TurnOrder"/>
/// is the new order.
/// </summary>
public sealed record TurnDelayed(UnitId Unit, IReadOnlyList<UnitId> TurnOrder) : IBattleEvent;
