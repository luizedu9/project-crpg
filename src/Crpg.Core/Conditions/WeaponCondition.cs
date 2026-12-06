namespace Crpg.Core.Conditions;

/// <summary>
/// The bearer's next basic attack — weapon, unarmed, natural or opportunity, melee or projectile — gives its target
/// <paramref name="ConditionId"/> on a Hit (never on a Graze or an object), and the condition ends when that attack is
/// made, whatever it rolls (Venom Coating: Poisoned, Rulebook §16; Static Charge: Charged, §14). Spells (Fling, Momentum
/// Strike) don't use it.
/// </summary>
public sealed record WeaponCondition(string ConditionId) : ConditionEffect;
