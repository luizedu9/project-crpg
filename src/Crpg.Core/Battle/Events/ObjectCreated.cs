using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// An object appeared (a Cryo Barrier, Rulebook §12.4): <paramref name="Unit"/> covers <paramref name="Cells"/>
/// (its position first) with <paramref name="Hp"/> and <paramref name="Thermal"/>.
/// </summary>
public sealed record ObjectCreated(
    UnitId Unit, string Name, IReadOnlyList<GridPos> Cells, int Hp, int Thermal) : IBattleEvent;
