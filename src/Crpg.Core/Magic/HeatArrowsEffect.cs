namespace Crpg.Core.Magic;

/// <summary>
/// Heat Arrows (MAGIC_SPEC §7.15): before a physical projectile's d20 (the caster's or an ally's in range and sight),
/// the shot carries heat: on a hit the target gets <paramref name="TargetHeat"/>. The caster's consequence (the
/// spell's <c>CasterThermal</c>) is paid when it reacts, hit or miss.
/// </summary>
public sealed record HeatArrowsEffect(int TargetHeat) : ReactionEffect;
