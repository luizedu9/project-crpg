using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Unit"/>'s condition ran out (at the end of its own turn).</summary>
public sealed record ConditionRemoved(UnitId Unit, string ConditionId, string Name) : IBattleEvent;
