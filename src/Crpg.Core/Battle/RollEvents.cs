using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Rolls that also record a <see cref="DiceRolled"/> event (same dice order as the plain rolls).</summary>
internal static class RollEvents
{
    /// <summary>
    /// The d20 to hit <paramref name="armor"/> with the attacker's Finesse + <paramref name="extraBonus"/> (Accelerate
    /// Shot); records the roll (the caller records <see cref="AttackRolled"/>).
    /// </summary>
    internal static AttackRoll Attack(
        Unit attacker,
        Unit target,
        int armor,
        IDiceRoller dice,
        RulesConfig rules,
        List<IBattleEvent> events,
        int extraBonus = 0)
    {
        var bonus = attacker.AttackBonus + extraBonus;
        var roll = AttackResolver.RollToHit(bonus, armor, dice, rules);
        events.Add(new DiceRolled(
            attacker.Id,
            target.Id,
            RollPurpose.Attack,
            [new DieResult(rules.AttackDieSides, roll.NaturalRoll)],
            bonus,
            roll.Total,
            new RollCheck(armor, roll.Hit, roll.Critical)));
        return roll;
    }

    /// <summary>Hit damage (<see cref="AttackResolver.RollDamage"/>) by <paramref name="roller"/>'s Might.</summary>
    internal static int Damage(
        Unit roller,
        Unit target,
        RollPurpose purpose,
        DiceExpression damage,
        bool critical,
        DiceExpression? extraDice,
        DamageType type,
        IDiceRoller dice,
        RulesConfig rules,
        List<IBattleEvent> events) =>
        Damage(roller, target, purpose, damage, critical, extraDice is { } e ? [e] : [], 0, type, dice, rules, events);

    /// <summary>
    /// Hit damage with several <paramref name="extraDice"/> (ammunition, Accelerate Shot) and a
    /// <paramref name="flatBonus"/> added to the roller's Might (Momentum Strike; never doubled).
    /// </summary>
    internal static int Damage(
        Unit roller,
        Unit target,
        RollPurpose purpose,
        DiceExpression damage,
        bool critical,
        IReadOnlyList<DiceExpression> extraDice,
        int flatBonus,
        DamageType type,
        IDiceRoller dice,
        RulesConfig rules,
        List<IBattleEvent> events)
    {
        var faces = new List<DieResult>();
        var bonus = roller.DamageBonus + flatBonus;
        var total = AttackResolver.RollDamage(damage, bonus, critical, dice, rules, extraDice, faces);
        var modifier = damage.Bonus + extraDice.Sum(e => e.Bonus) + bonus;
        events.Add(new DiceRolled(roller.Id, target.Id, purpose, faces, modifier, total, DamageType: type));
        return total;
    }

    /// <summary>A plain roll of <paramref name="expression"/> (healing, mana, overload damage).</summary>
    internal static int Roll(
        UnitId roller,
        RollPurpose purpose,
        DiceExpression expression,
        IDiceRoller dice,
        List<IBattleEvent> events,
        DamageType? type = null)
    {
        var faces = new List<DieResult>();
        var total = expression.Roll(dice, faces: faces);
        events.Add(new DiceRolled(roller, null, purpose, faces, expression.Bonus, total, DamageType: type));
        return total;
    }
}
