namespace Crpg.Core.Conditions;

/// <summary>
/// The bearer's next physical projectile gives its target <paramref name="ConditionId"/> on a Hit (never on a Graze), and
/// the condition ends when that shot is fired, whatever it rolls (Static Bolt, Rulebook §7, §14).
/// </summary>
public sealed record ProjectileCharge(string ConditionId) : ConditionEffect;
