using Crpg.Core.Dice;

namespace Crpg.Core.Abilities;

/// <summary>
/// D&amp;D-style attack resolution and preview numbers (spec §3.7, spec §3.2). The attack bonus is the user's
/// Finesse and the damage bonus its Might; critical hits roll the damage dice twice and add the bonus once.
/// </summary>
public static class AttackResolver
{
    /// <summary>
    /// Rolls to hit against <paramref name="targetArmorClass"/> and, on a hit, the damage (with the ammunition's
    /// <paramref name="extraDice"/>, if any).
    /// </summary>
    public static AttackOutcome Resolve(
        AbilityDefinition ability,
        int attackBonus,
        int damageBonus,
        int targetArmorClass,
        IDiceRoller dice,
        RulesConfig rules,
        DiceExpression? extraDice = null)
    {
        ArgumentNullException.ThrowIfNull(ability);
        var roll = RollToHit(attackBonus, targetArmorClass, dice, rules);
        var damage = roll.Hit ? RollDamage(ability.Damage, damageBonus, roll.Critical, dice, rules, extraDice) : 0;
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
    /// Damage of a hit: a roll of <paramref name="damage"/> (then <paramref name="extraDice"/>, e.g. an Iron Ball's
    /// <c>1d4</c>) plus <paramref name="damageBonus"/>; on a critical the dice are rolled <c>CriticalDiceMultiplier</c>
    /// times as often and the bonuses are added once. At least the minimum damage on hit. Each die is appended to
    /// <paramref name="faces"/> when given.
    /// </summary>
    public static int RollDamage(
        DiceExpression damage,
        int damageBonus,
        bool critical,
        IDiceRoller dice,
        RulesConfig rules,
        DiceExpression? extraDice = null,
        ICollection<DieResult>? faces = null)
    {
        return RollDamage(
            damage, damageBonus, critical, dice, rules, extraDice is { } extra ? [extra] : [], faces);
    }

    /// <summary>
    /// Like the single-extra overload, with any number of <paramref name="extraDice"/> rolled in order after
    /// <paramref name="damage"/> (an Iron Ball's <c>1d4</c>, then Accelerate Shot's <c>1d4</c>), all doubled on a critical.
    /// </summary>
    public static int RollDamage(
        DiceExpression damage,
        int damageBonus,
        bool critical,
        IDiceRoller dice,
        RulesConfig rules,
        IReadOnlyList<DiceExpression> extraDice,
        ICollection<DieResult>? faces = null)
    {
        ArgumentNullException.ThrowIfNull(dice);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(extraDice);
        var multiplier = critical ? rules.CriticalDiceMultiplier : 1;
        var rolled = damage.Roll(dice, multiplier, faces) + extraDice.Sum(e => e.Roll(dice, multiplier, faces));
        return Math.Max(rules.MinimumDamageOnHit, rolled + damageBonus);
    }

    /// <summary>Previewed hit chance: <c>clamp((sides + 1 - (AC - bonus)) / sides, min, max)</c>.</summary>
    public static double HitChance(int attackBonus, int targetArmorClass, RulesConfig rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var sides = rules.AttackDieSides;
        var raw = (double)(sides + 1 - (targetArmorClass - attackBonus)) / sides;
        return Math.Clamp(raw, rules.MinHitChance, rules.MaxHitChance);
    }

    /// <summary>
    /// Lowest damage of a non-critical hit (dice minimum, with <paramref name="extraDice"/>, + bonus, raised to the
    /// minimum damage on hit).
    /// </summary>
    public static int MinDamage(
        DiceExpression damage, int damageBonus, RulesConfig rules, DiceExpression? extraDice = null)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return Math.Max(rules.MinimumDamageOnHit, damage.Min + (extraDice?.Min ?? 0) + damageBonus);
    }

    /// <summary>
    /// Highest damage of a non-critical hit (dice maximum, with <paramref name="extraDice"/>, + bonus, raised to the
    /// minimum damage on hit).
    /// </summary>
    public static int MaxDamage(
        DiceExpression damage, int damageBonus, RulesConfig rules, DiceExpression? extraDice = null)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return Math.Max(rules.MinimumDamageOnHit, damage.Max + (extraDice?.Max ?? 0) + damageBonus);
    }
}
