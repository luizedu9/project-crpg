using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// An object appeared (a stone wall or pillar, Rulebook §4.8): <paramref name="Unit"/> covers <paramref name="Cells"/>
/// (its position first) with <paramref name="Hp"/>.
/// </summary>
public sealed record ObjectCreated(UnitId Unit, string Name, IReadOnlyList<GridPos> Cells, int Hp) : IBattleEvent;
