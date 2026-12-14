using Crpg.Core.Abilities;
using Crpg.Core.Dice;

namespace Crpg.Core.Battle;

/// <summary>
/// An area's rolls, made once per cast (Rulebook §4.7): its attack d20 (<see cref="AttackDie"/>), checked against each
/// unit's Defense with that unit's own modifiers, and its damage — each dice expression is rolled the first time a unit of
/// the area needs it, and every later unit gets the same faces; a Critical doubles those faces for a unit and a Graze
/// halves its total. Rolls are kept apart by damage type (Quicklime's Chemical and Fire
/// <c>1d6</c> are two rolls), and the same expression needed twice by one unit (Chain Reaction's <c>1d6</c> per state) is two
/// rolls, each shared in turn. An area's healing is rolled once too (<see cref="Healing"/>, Panacea).
/// With <see cref="AttackOnly"/> only the d20 is shared (a chain, a bounce: Rulebook §2.4).
/// </summary>
internal sealed class SharedRolls
{
    /// <summary>Only the attack d20 is shared; each unit's damage and healing are rolled on their own.</summary>
    internal bool AttackOnly { get; init; }

    private int? _attackDie;

    private int? _healing;

    /// <summary>The area's one healing roll: <paramref name="roll"/> for its first unit, the same total for every later one.</summary>
    internal int Healing(Func<int> roll)
    {
        _healing ??= roll();
        return _healing.Value;
    }

    private readonly Dictionary<(DamageType Type, DiceExpression Expression, int Occurrence), List<DieResult>> _faces = [];

    /// <summary>
    /// <paramref name="expression"/>'s total for one unit: the shared faces of its <paramref name="occurrence"/>-th use
    /// for <paramref name="type"/>,
    /// counted <paramref name="multiplier"/> times (a Critical: 2), plus its flat bonus once; the faces are appended to
    /// <paramref name="faces"/>.
    /// </summary>
    /// <summary>The area's one attack d20: rolled for its first unit, the same face for every later one.</summary>
    /// <summary>Whether the area's attack d20 was already rolled (for an earlier unit).</summary>
    internal bool HasAttackDie => _attackDie is not null;

    /// <summary>Whether <paramref name="expression"/>'s <paramref name="occurrence"/>-th use for <paramref name="type"/> was already rolled.</summary>
    internal bool Has(DamageType type, DiceExpression expression, int occurrence) =>
        _faces.ContainsKey((type, expression, occurrence));

    internal int AttackDie(IDiceRoller dice, RulesConfig rules)
    {
        _attackDie ??= dice.Roll(rules.AttackDieSides);
        return _attackDie.Value;
    }

    internal int Roll(
        DamageType type,
        DiceExpression expression,
        int occurrence,
        int multiplier,
        IDiceRoller dice,
        ICollection<DieResult> faces)
    {
        if (!_faces.TryGetValue((type, expression, occurrence), out var rolled))
        {
            rolled = [];
            expression.Roll(dice, 1, rolled);
            _faces[(type, expression, occurrence)] = rolled;
        }

        var total = expression.Bonus;
        for (var i = 0; i < multiplier; i++)
        {
            foreach (var face in rolled)
            {
                faces.Add(face);
                total += face.Value;
            }
        }

        return total;
    }
}
