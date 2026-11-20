using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Unit"/>'s turn began with fresh resources.</summary>
public sealed record TurnStarted(UnitId Unit) : IBattleEvent;
