using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Unit"/> walked <paramref name="Path"/> (start cell first) for <paramref name="CostSpent"/> points.</summary>
public sealed record UnitMoved(UnitId Unit, IReadOnlyList<GridPos> Path, int CostSpent) : IBattleEvent;
