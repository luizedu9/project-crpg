namespace Crpg.Core.Conditions;

/// <summary>
/// The holder can't use ranged abilities — weapon shots, throws or ranged spells (Blind, MAGIC_SPEC §7.29); melee and
/// touch still work. Reactions aren't commands and aren't affected.
/// </summary>
public sealed record NoRangedAttacks : ConditionEffect;
