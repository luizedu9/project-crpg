using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Unit"/> now holds the weapon <paramref name="WeaponId"/>.</summary>
public sealed record WeaponEquipped(UnitId Unit, string WeaponId) : IBattleEvent;
