namespace Crpg.Core.Magic;

/// <summary>
/// Sweep, Knockback (Rulebook §10): a blow with the caster's melee weapon — its dice + Might, its damage type — against each unit
/// the spell reaches, one roll each. Each blow is a melee hit (Braced, Cryo Snap) and gives no kinetic.
/// </summary>
public sealed record WeaponStrikeEffect : SpellEffect;
