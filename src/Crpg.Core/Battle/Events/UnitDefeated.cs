using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Unit"/> reached 0 HP: out of the turn order, its cell is free (Rulebook §3.3).</summary>
public sealed record UnitDefeated(UnitId Unit) : IBattleEvent;
