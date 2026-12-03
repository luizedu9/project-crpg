using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// A Downed hero's Bleeding dropped to <paramref name="Bleeding"/> (Rulebook §3.3): at its turn start, or because it took
/// damage (<paramref name="FromDamage"/>). At 0 a <see cref="UnitUnconscious"/> follows.
/// </summary>
public sealed record BleedingChanged(UnitId Unit, int Bleeding, bool FromDamage) : IBattleEvent;
