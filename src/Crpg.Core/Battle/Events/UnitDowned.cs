using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// The hero <paramref name="Unit"/> reached 0 HP and is Downed with <paramref name="Bleeding"/> (Rulebook §3.3): it keeps
/// its cell, items and turns, but acts no more until healed.
/// </summary>
public sealed record UnitDowned(UnitId Unit, int Bleeding) : IBattleEvent;
