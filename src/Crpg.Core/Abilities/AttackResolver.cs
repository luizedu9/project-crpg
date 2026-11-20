using Crpg.Core.Dice;

namespace Crpg.Core.Abilities;

/// <summary>D&amp;D-style attack resolution and preview numbers (spec §3.7).</summary>
public static class AttackResolver
{
    /// <summary>Rolls to hit against <paramref name="targetArmorClass"/> and, on a hit, rolls damage.</summary>
    public static AttackOutcome Resolve(AbilityDefinition ability, int targetArmorClass, IDiceRoller dice, RulesConfig rules)
    {
        ArgumentNullException.ThrowIfNull(ability);
        ArgumentNullException.ThrowIfNull(dice);
        ArgumentNullException.ThrowIfNull(rules);

        var natural = dice.Roll(rules.AttackDieSides);
        var total = natural + ability.AttackBonus;
        var critical = natural == rules.CriticalRoll;
        var hit = natural != rules.AutomaticMissRoll && (critical || total >= targetArmorClass);
        if (!hit)
        {
            return new AttackOutcome(natural, total, Hit: false, Critical: false, Damage: 0);
        }

        var multiplier = critical ? rules.CriticalDiceMultiplier : 1;
        var damage = Math.Max(rules.MinimumDamageOnHit, ability.Damage.Roll(dice, multiplier));
        return new AttackOutcome(natural, total, Hit: true, critical, damage);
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

    /// <summary>Highest damage of a non-critical hit.</summary>
    public static int MaxDamage(DiceExpression damage, RulesConfig rules) =>
        Math.Max(rules.MinimumDamageOnHit, damage.Max);
}
