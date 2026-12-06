using Crpg.Core.Dice;

namespace Crpg.Core.Conditions;

/// <summary>
/// The bearer's next melee attack — a weapon, unarmed, natural or opportunity attack, or a melee spell aimed at one
/// target that deals damage — adds <paramref name="Damage"/> to its damage roll; the condition ends when that attack is
/// made, whatever it rolls (Launched, Rulebook §7, §10) — <c>Battle/Reactions.RollAttack</c>.
/// </summary>
public sealed record MeleeBonusDamage(DiceExpression Damage) : ConditionEffect;
