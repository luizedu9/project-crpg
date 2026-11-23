using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// An ambient object reached its melt thermal and melts (MAGIC_SPEC §7.5); <see cref="UnitDefeated"/> follows and
/// frees its cells.
/// </summary>
public sealed record ObjectMelted(UnitId Unit) : IBattleEvent;
