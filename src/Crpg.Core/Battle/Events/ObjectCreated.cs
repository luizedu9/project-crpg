using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// An ambient object appeared (an Ice Wall, MAGIC_SPEC §7.5): <paramref name="Unit"/> covers <paramref name="Cells"/>
/// (its position first) with <paramref name="Hp"/> and <paramref name="Thermal"/>.
/// </summary>
public sealed record ObjectCreated(
    UnitId Unit, string Name, IReadOnlyList<GridPos> Cells, int Hp, int Thermal) : IBattleEvent;
