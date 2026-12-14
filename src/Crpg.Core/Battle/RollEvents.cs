using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Rolls that also record a <see cref="DiceRolled"/> event (same dice order as the plain rolls).</summary>
internal static class RollEvents
{
    /// <summary>
    /// The d20 against <paramref name="armor"/> (current Defense) with <paramref name="bonus"/> (the ability's attack
    /// attribute, + Accelerated); records the roll (the caller records <see cref="AttackRolled"/>). With
    /// <paramref name="shared"/> (an area, Rulebook §4.7) the d20 is the area's one die.
    /// </summary>
    internal static AttackRoll Attack(
        Unit attacker,
        Unit target,
        int bonus,
        int armor,
        IDiceRoller dice,
        RulesConfig rules,
        List<IBattleEvent> events,
        SharedRolls? shared = null)
    {
        var repeat = shared?.HasAttackDie == true;
        var roll = shared is null
            ? AttackResolver.RollToHit(bonus, armor, dice, rules)
            : AttackResolver.WithDie(shared.AttackDie(dice, rules), bonus, armor, rules);
        events.Add(new DiceRolled(
            attacker.Id,
            target.Id,
            RollPurpose.Attack,
            [new DieResult(rules.AttackDieSides, roll.NaturalRoll)],
            bonus,
            roll.Total,
            new RollCheck(armor, roll.Outcome),
            Shared: shared is not null,
            Repeat: repeat));
        return roll;
    }

    /// <summary>
    /// Damage (<see cref="AttackResolver.RollDamage"/>) by <paramref name="roller"/>'s Might for an attack with
    /// <paramref name="outcome"/>: doubled dice on a Critical, halved on a Graze (Rulebook §2.2, §2.3).
    /// </summary>
    internal static int Damage(
        Unit roller,
        Unit target,
        RollPurpose purpose,
        DiceExpression damage,
        RollOutcome outcome,
        DiceExpression? extraDice,
        DamageType type,
        IDiceRoller dice,
        RulesConfig rules,
        List<IBattleEvent> events) =>
        Damage(roller, target, purpose, damage, outcome, extraDice is { } e ? [e] : [], 0, type, dice, rules, events);

    /// <summary>
    /// Hit damage with several <paramref name="extraDice"/> (ammunition, Accelerated) and a
    /// <paramref name="flatBonus"/> added to the roller's Might (Momentum Strike; never doubled). With
    /// <paramref name="shared"/> (an area, Rulebook §4.7) the dice come from the cast's one roll.
    /// </summary>
    internal static int Damage(
        Unit roller,
        Unit target,
        RollPurpose purpose,
        DiceExpression damage,
        RollOutcome outcome,
        IReadOnlyList<DiceExpression> extraDice,
        int flatBonus,
        DamageType type,
        IDiceRoller dice,
        RulesConfig rules,
        List<IBattleEvent> events,
        SharedRolls? shared = null)
    {
        if (shared is { AttackOnly: true })
        {
            shared = null; // a chain shares its d20, not its damage (Rulebook §2.4)
        }

        var faces = new List<DieResult>();
        var bonus = roller.DamageBonus + flatBonus;
        var critical = outcome == RollOutcome.Critical;
        var repeat = false;
        var total = shared is null
            ? AttackResolver.RollDamage(damage, bonus, critical, dice, rules, extraDice, faces)
            : SharedDamage(shared, type, [damage, .. extraDice], bonus, critical ? rules.CriticalDiceMultiplier : 1, dice,
                rules, faces, out repeat);
        var modifier = damage.Bonus + extraDice.Sum(e => e.Bonus) + bonus;
        events.Add(new DiceRolled(
            roller.Id, target.Id, purpose, faces, modifier, total, DamageType: type, Shared: shared is not null,
            Repeat: repeat));
        return AttackResolver.Graze(total, outcome);
    }

    /// <summary>
    /// <see cref="AttackResolver.RollDamage(DiceExpression, int, bool, IDiceRoller, RulesConfig, IReadOnlyList{DiceExpression}, ICollection{DieResult})"/>
    /// with the area's shared faces (Rulebook §4.7).
    /// </summary>
    private static int SharedDamage(
        SharedRolls shared,
        DamageType type,
        IReadOnlyList<DiceExpression> expressions,
        int bonus,
        int multiplier,
        IDiceRoller dice,
        RulesConfig rules,
        List<DieResult> faces,
        out bool repeat)
    {
        var seen = new Dictionary<DiceExpression, int>();
        var rolled = 0;
        repeat = true; // every expression already rolled for an earlier unit: the same faces again
        foreach (var expression in expressions)
        {
            var occurrence = seen.GetValueOrDefault(expression);
            seen[expression] = occurrence + 1;
            repeat &= shared.Has(type, expression, occurrence);
            rolled += shared.Roll(type, expression, occurrence, multiplier, dice, faces);
        }

        return Math.Max(rules.MinimumDamageOnHit, rolled + bonus);
    }

    /// <summary>A plain roll of <paramref name="expression"/> (healing, mana, overload damage).</summary>
    internal static int Roll(
        UnitId roller,
        RollPurpose purpose,
        DiceExpression expression,
        IDiceRoller dice,
        List<IBattleEvent> events,
        DamageType? type = null,
        bool shared = false)
    {
        var faces = new List<DieResult>();
        var total = expression.Roll(dice, faces: faces);
        events.Add(new DiceRolled(roller, null, purpose, faces, expression.Bonus, total, DamageType: type, Shared: shared));
        return total;
    }
}
