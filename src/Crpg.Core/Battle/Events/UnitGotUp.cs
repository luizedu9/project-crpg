using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// The Downed or Unconscious hero <paramref name="Unit"/> stands again on <paramref name="Cell"/> with <paramref name="Hp"/>
/// (Rulebook §3.3): healed in the fight (a <see cref="UnitHealed"/> comes first), at the end of a combat the party won
/// (Downed), or from a Rousing Draught (Unconscious).
/// </summary>
public sealed record UnitGotUp(UnitId Unit, GridPos Cell, int Hp) : IBattleEvent;
