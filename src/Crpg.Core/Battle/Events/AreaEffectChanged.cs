using Crpg.Core.Grid;
using Crpg.Core.Terrain;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Effect"/> filled <paramref name="Added"/> or cleared from <paramref name="Removed"/> (round end, Wind,
/// end of combat), row by row (Rulebook §4.9).
/// </summary>
public sealed record AreaEffectChanged(AreaEffect Effect, IReadOnlyList<GridPos> Added, IReadOnlyList<GridPos> Removed)
    : IBattleEvent;
