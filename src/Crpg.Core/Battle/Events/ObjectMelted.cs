using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// An object reached its melt thermal and melts (Rulebook §12.4); <see cref="UnitDefeated"/> follows and
/// frees its cells.
/// </summary>
public sealed record ObjectMelted(UnitId Unit) : IBattleEvent;
