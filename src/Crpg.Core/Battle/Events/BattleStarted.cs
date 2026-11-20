using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>Initiative was rolled; <paramref name="TurnOrder"/> is the resulting order.</summary>
public sealed record BattleStarted(IReadOnlyList<UnitId> TurnOrder) : IBattleEvent;
