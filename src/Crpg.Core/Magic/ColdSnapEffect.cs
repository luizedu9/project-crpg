namespace Crpg.Core.Magic;

/// <summary>
/// Cold Snap (MAGIC_SPEC §7.20): after an enemy hits the caster in melee, the attacker's thermal shifts by
/// <paramref name="AttackerDelta"/> (it can overload); the caster pays the spell's <c>CasterThermal</c>.
/// </summary>
public sealed record ColdSnapEffect(int AttackerDelta) : ReactionEffect;
