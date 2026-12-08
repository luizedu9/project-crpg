using Crpg.Core.Abilities;
using Crpg.Core.Dice;

namespace Crpg.Core.Battle;

/// <summary>
/// An area's damage, rolled once per cast (Rulebook §4.7): each dice expression is rolled the first time a unit of the
/// area needs it, and every later unit gets the same faces. Each unit still rolls its own attack, so a Critical doubles
/// those faces for it and a Graze halves its total. Rolls are kept apart by damage type (Quicklime's Chemical and Fire
/// <c>1d6</c> are two rolls), and the same expression needed twice by one unit (Fission's <c>1d6</c> per state) is two
/// rolls, each shared in turn.
/// </summary>
internal sealed class SharedRolls
{
    private readonly Dictionary<(DamageType Type, DiceExpression Expression, int Occurrence), List<DieResult>> _faces = [];

    /// <summary>
    /// <paramref name="expression"/>'s total for one unit: the shared faces of its <paramref name="occurrence"/>-th use
    /// for <paramref name="type"/>,
    /// counted <paramref name="multiplier"/> times (a Critical: 2), plus its flat bonus once; the faces are appended to
    /// <paramref name="faces"/>.
    /// </summary>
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
