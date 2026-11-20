using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Unit"/> reached 0 HP: out of the turn order, its cell is free (§3.8).</summary>
public sealed record UnitDefeated(UnitId Unit) : IBattleEvent;
