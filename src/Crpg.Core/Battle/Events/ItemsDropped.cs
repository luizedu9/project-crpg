using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// The defeated <paramref name="Unit"/> dropped everything it carried on <paramref name="Cell"/> (Rulebook §8.6): its
/// equipment, then its bag. Follows its <see cref="UnitDefeated"/>.
/// </summary>
public sealed record ItemsDropped(UnitId Unit, GridPos Cell, IReadOnlyList<Drop> Drops) : IBattleEvent;
