using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary><paramref name="Unit"/>'s weapon <paramref name="WeaponId"/> left its inventory (e.g. thrown); it is now unarmed.</summary>
public sealed record WeaponLost(UnitId Unit, string WeaponId) : IBattleEvent;
