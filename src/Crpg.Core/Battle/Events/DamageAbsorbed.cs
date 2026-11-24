using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Absorb Impact (MAGIC_SPEC §7.11): of <paramref name="Incoming"/> damage, <paramref name="Unit"/> prevents
/// <paramref name="Prevented"/>; the reduced <see cref="DamageDealt"/> and the kinetic gain follow.
/// </summary>
public sealed record DamageAbsorbed(UnitId Unit, int Incoming, int Prevented) : IBattleEvent;
