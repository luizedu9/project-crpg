using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>Tremor (Rulebook §16): <paramref name="Unit"/> loses its available reaction until its next turn.</summary>
public sealed record ReactionLost(UnitId Unit) : IBattleEvent;
