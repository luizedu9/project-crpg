namespace Crpg.Core.Magic;

/// <summary>
/// Deflect (Rulebook §10): after a physical projectile hits the caster or an ally in range (and before damage), the
/// target's Defense against it rises by <paramref name="DefenseBonus"/>; offered only when that turns the hit into a miss.
/// </summary>
public sealed record DeflectEffect(int DefenseBonus) : ReactionEffect;
