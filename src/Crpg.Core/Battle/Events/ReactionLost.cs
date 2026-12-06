using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>Resonant Pulse (Rulebook §15): <paramref name="Unit"/> loses its available reaction until its next turn.</summary>
public sealed record ReactionLost(UnitId Unit) : IBattleEvent;
