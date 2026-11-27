namespace Crpg.Core.Conditions;

/// <summary>
/// The holder can neither make nor receive melee attacks (Levitated, Rulebook §7): no melee weapon, unarmed or natural
/// attack, no opportunity attack, and no melee spell aimed at a unit it would roll against — by the holder or at it.
/// Areas are never melee attacks.
/// </summary>
public sealed record NoMeleeAttacks : ConditionEffect;
