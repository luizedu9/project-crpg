using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Unit"/>'s turn ended.</summary>
public sealed record TurnEnded(UnitId Unit) : IBattleEvent;
