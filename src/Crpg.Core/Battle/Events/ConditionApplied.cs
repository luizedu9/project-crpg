using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Unit"/> gained (or refreshed) a condition lasting <paramref name="Turns"/> of its own future turns.</summary>
public sealed record ConditionApplied(UnitId Unit, string ConditionId, string Name, int Turns) : IBattleEvent;
