namespace Crpg.Core.Conditions;

/// <summary>
/// The bearer's next basic attack — weapon, unarmed, natural or opportunity, melee or projectile — gives its target
/// <paramref name="ConditionId"/> on a Hit (never on a Graze or an object), and the condition ends when that attack is
/// made, whatever it rolls (Venom Coating, Rulebook §7, §17). Spells (Fling, Momentum Strike) don't use it.
/// </summary>
public sealed record WeaponPoison(string ConditionId) : ConditionEffect;
