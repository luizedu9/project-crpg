namespace Crpg.Core.Magic;

/// <summary>
/// Momentum Strike (MAGIC_SPEC §7.8): a weapon attack with the caster's melee attack whose hit deals +1 damage per
/// <paramref name="KineticPerDamage"/> kinetic the cast spent (an odd point left over is lost). The hit gives no kinetic.
/// </summary>
public sealed record MomentumStrikeEffect(int KineticPerDamage) : SpellEffect;
