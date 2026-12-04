using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Defeating the enemy <paramref name="Defeated"/> gave every hero <paramref name="Amount"/> XP (Rulebook §3.4). Follows
/// its <see cref="UnitDefeated"/> (and drops); a <see cref="LevelReached"/> follows for each hero that levels up.
/// </summary>
public sealed record ExperienceGained(UnitId Defeated, int Amount) : IBattleEvent;
