namespace Crpg.Core.Conditions;

/// <summary>
/// The bearer's next physical projectile carries <paramref name="Heat"/> to its target on a Hit (half on a Graze), and
/// the condition ends when that shot is fired, whatever it rolls (Thermal Tip, Rulebook §7, §12.1).
/// </summary>
public sealed record ProjectileHeat(int Heat) : ConditionEffect;
