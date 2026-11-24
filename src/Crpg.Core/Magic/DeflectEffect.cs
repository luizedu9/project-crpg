namespace Crpg.Core.Magic;

/// <summary>
/// Deflect (MAGIC_SPEC §7.10): after a physical projectile hits the caster or an ally in range (and before damage), the
/// target's AC against it rises by <paramref name="ArmorBonus"/>; offered only when that turns the hit into a miss.
/// </summary>
public sealed record DeflectEffect(int ArmorBonus) : ReactionEffect;
