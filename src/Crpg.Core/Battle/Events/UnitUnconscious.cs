using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// The Downed hero <paramref name="Unit"/> ran out of Bleeding and is Unconscious (Rulebook §3.3): out of the turn order,
/// still lying on its cell with its items, never a target; only a Rousing Draught, outside combat, gets it up.
/// </summary>
public sealed record UnitUnconscious(UnitId Unit) : IBattleEvent;
