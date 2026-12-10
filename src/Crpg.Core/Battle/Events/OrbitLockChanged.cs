using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Orbit Lock (Rulebook §11): <paramref name="First"/> and <paramref name="Second"/> were linked
/// (<paramref name="Locked"/>) or their link ended — they met, the link ran out, or one of them left the fight.
/// </summary>
public sealed record OrbitLockChanged(UnitId First, UnitId Second, bool Locked) : IBattleEvent;
