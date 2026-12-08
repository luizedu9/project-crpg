using Crpg.Core.Dice;

namespace Crpg.Core.Abilities;

/// <summary>
/// Attack resolution and preview numbers (Rulebook §2.2, §2.3): <c>d20 + attack bonus</c> against Defense gives a
/// Critical (natural 20), a Hit, a Graze (within <c>RulesConfig.GrazeBand</c> below Defense) or a Miss; criticals roll
/// the damage dice twice and add the bonus once, grazes halve the damage.
/// </summary>
public static class AttackResolver
{
    /// <summary>
    /// Rolls against <paramref name="targetDefense"/> and, unless it misses, the damage (with the ammunition's
    /// <paramref name="extraDice"/>, if any; halved on a graze).
    /// </summary>
    public static AttackOutcome Resolve(
        AbilityDefinition ability,
        int attackBonus,
        int damageBonus,
        int targetDefense,
        IDiceRoller dice,
        RulesConfig rules,
        DiceExpression? extraDice = null)
    {
        ArgumentNullException.ThrowIfNull(ability);
        var roll = RollToHit(attackBonus, targetDefense, dice, rules);
        var damage = roll.Landed
            ? Graze(RollDamage(ability.Damage, damageBonus, roll.Critical, dice, rules, extraDice), roll.Outcome)
            : 0;
        return new AttackOutcome(roll.NaturalRoll, roll.Total, roll.Outcome, damage);
    }

    /// <summary>Rolls <c>d20 + attackBonus</c> and judges it (<see cref="Judge"/>).</summary>
    public static AttackRoll RollToHit(int attackBonus, int targetDefense, IDiceRoller dice, RulesConfig rules)
    {
        ArgumentNullException.ThrowIfNull(dice);
        ArgumentNullException.ThrowIfNull(rules);
        return WithDie(dice.Roll(rules.AttackDieSides), attackBonus, targetDefense, rules);
    }

    /// <summary>The attack of a d20 already rolled (<paramref name="natural"/>: an area's one die, Rulebook §4.7).</summary>
    public static AttackRoll WithDie(int natural, int attackBonus, int targetDefense, RulesConfig rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var total = natural + attackBonus;
        return new AttackRoll(natural, total, Judge(natural, total, targetDefense, rules));
    }

    /// <summary>
    /// The outcome of a rolled d20 (Rulebook §2.2): natural 20 → Critical, natural 1 → Miss, otherwise Hit at
    /// <paramref name="defense"/> or more, Graze within <c>GrazeBand</c> below it, else Miss. Also used to recalculate
    /// after a Defense change (Deflect).
    /// </summary>
    public static RollOutcome Judge(int natural, int total, int defense, RulesConfig rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return natural == rules.CriticalRoll ? RollOutcome.Critical
            : natural == rules.AutomaticMissRoll ? RollOutcome.Miss
            : total >= defense ? RollOutcome.Hit
            : total >= defense - rules.GrazeBand ? RollOutcome.Graze
            : RollOutcome.Miss;
    }

    /// <summary>
    /// Damage of a hit: a roll of <paramref name="damage"/> (then <paramref name="extraDice"/>, e.g. a Lead Slug's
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
    /// <paramref name="damage"/> (a Lead Slug's <c>1d4</c>, then Accelerated's <c>1d4</c>), all doubled on a critical.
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

    /// <summary>Damage after the outcome (Rulebook §2.2): halved on a graze, rounded up, at least 1.</summary>
    public static int Graze(int damage, RollOutcome outcome) =>
        outcome == RollOutcome.Graze ? Math.Max(1, (damage + 1) / 2) : damage;

    /// <summary>A reduced effect on a graze (a shove or a slide): half, rounded toward zero.</summary>
    public static int Reduce(int amount, RollOutcome outcome) => outcome == RollOutcome.Graze ? amount / 2 : amount;

    /// <summary>
    /// Previewed chance of a Hit or a Critical: every natural 20, plus the naturals 2–19 whose total reaches
    /// <paramref name="targetDefense"/>; with <paramref name="downgraded"/> (Overheated, Frostbite) every outcome one
    /// tier lower.
    /// </summary>
    public static double HitChance(int attackBonus, int targetDefense, RulesConfig rules, bool downgraded = false) =>
        Chance(attackBonus, targetDefense, rules, downgraded, o => o >= RollOutcome.Hit);

    /// <summary>Previewed chance of a Graze.</summary>
    public static double GrazeChance(int attackBonus, int targetDefense, RulesConfig rules, bool downgraded = false) =>
        Chance(attackBonus, targetDefense, rules, downgraded, o => o == RollOutcome.Graze);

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

    private static double Chance(
        int attackBonus, int targetDefense, RulesConfig rules, bool downgraded, Func<RollOutcome, bool> wanted)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var sides = rules.AttackDieSides;
        var count = Enumerable.Range(1, sides)
            .Select(natural => Judge(natural, natural + attackBonus, targetDefense, rules))
            .Count(o => wanted(downgraded && o > RollOutcome.Miss ? o - 1 : o));
        return (double)count / sides;
    }
}
