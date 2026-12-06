using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Unit"/> teleported from <paramref name="From"/> to <paramref name="To"/> (Arc Step, Rulebook §14).</summary>
public sealed record UnitTeleported(UnitId Unit, GridPos From, GridPos To) : IBattleEvent;
