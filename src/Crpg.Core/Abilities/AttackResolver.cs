using Crpg.Core.Dice;

namespace Crpg.Core.Abilities;

/// <summary>D&amp;D-style attack resolution and preview numbers (spec §3.7). Critical hits roll the damage dice twice.</summary>
public static class AttackResolver
{
    /// <summary>Rolls to hit against <paramref name="targetArmorClass"/> and, on a hit, the damage.</summary>
    public static AttackOutcome Resolve(AbilityDefinition ability, int targetArmorClass, IDiceRoller dice, RulesConfig rules)
    {
        ArgumentNullException.ThrowIfNull(ability);
        var roll = RollToHit(ability.AttackBonus, targetArmorClass, dice, rules);
        var damage = roll.Hit ? RollDamage(ability.Damage, roll.Critical, dice, rules) : 0;
        return new AttackOutcome(roll.NaturalRoll, roll.Total, roll.Hit, roll.Critical, damage);
    }

    /// <summary>
    /// Rolls <c>d20 + attackBonus</c>: natural 1 always misses, natural 20 always hits and is critical, otherwise hit
    /// when the total reaches <paramref name="targetArmorClass"/>.
    /// </summary>
    public static AttackRoll RollToHit(int attackBonus, int targetArmorClass, IDiceRoller dice, RulesConfig rules)
    {
        ArgumentNullException.ThrowIfNull(dice);
        ArgumentNullException.ThrowIfNull(rules);
        var natural = dice.Roll(rules.AttackDieSides);
        var total = natural + attackBonus;
        var critical = natural == rules.CriticalRoll;
        var hit = natural != rules.AutomaticMissRoll && (critical || total >= targetArmorClass);
        return new AttackRoll(natural, total, hit, hit && critical);
    }

    /// <summary>
    /// Damage of a hit: a roll of <paramref name="damage"/>; on a critical its dice are rolled
    /// <c>CriticalDiceMultiplier</c> times as often and the bonus is added once. At least the minimum damage on hit.
    /// </summary>
    public static int RollDamage(DiceExpression damage, bool critical, IDiceRoller dice, RulesConfig rules)
    {
        ArgumentNullException.ThrowIfNull(dice);
        ArgumentNullException.ThrowIfNull(rules);
        var multiplier = critical ? rules.CriticalDiceMultiplier : 1;
        return Math.Max(rules.MinimumDamageOnHit, damage.Roll(dice, multiplier));
    }

    /// <summary>Previewed hit chance: <c>clamp((sides + 1 - (AC - bonus)) / sides, min, max)</c>.</summary>
    public static double HitChance(int attackBonus, int targetArmorClass, RulesConfig rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var sides = rules.AttackDieSides;
        var raw = (double)(sides + 1 - (targetArmorClass - attackBonus)) / sides;
        return Math.Clamp(raw, rules.MinHitChance, rules.MaxHitChance);
    }

    /// <summary>Lowest damage of a non-critical hit (dice minimum, raised to the minimum damage on hit).</summary>
    public static int MinDamage(DiceExpression damage, RulesConfig rules) =>
        Math.Max(rules.MinimumDamageOnHit, damage.Min);

    /// <summary>Highest damage of a non-critical hit (dice maximum, raised to the minimum damage on hit).</summary>
    public static int MaxDamage(DiceExpression damage, RulesConfig rules) =>
        Math.Max(rules.MinimumDamageOnHit, damage.Max);
}
