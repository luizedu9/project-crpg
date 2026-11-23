using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Initiative rolling and ordering (spec §3.9).</summary>
public static class TurnOrder
{
    /// <summary>
    /// Rolls <c>d20 + Finesse</c> for each unit (in list order) and sorts descending.
    /// Ties: higher Finesse first, then Player faction, then list order. Each roll is recorded in
    /// <paramref name="events"/> (<see cref="DiceRolled"/>, <see cref="RollPurpose.Initiative"/>) when given.
    /// </summary>
    public static IReadOnlyList<UnitId> Roll(
        IReadOnlyList<Unit> units, IDiceRoller dice, RulesConfig rules, ICollection<IBattleEvent>? events = null)
    {
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(dice);
        ArgumentNullException.ThrowIfNull(rules);

        var rolled = new List<(Unit Unit, int Index, int Total)>();
        foreach (var unit in units)
        {
            var natural = dice.Roll(rules.InitiativeDieSides);
            var finesse = unit.Attributes.Finesse;
            events?.Add(new DiceRolled(
                unit.Id, null, RollPurpose.Initiative, [new DieResult(rules.InitiativeDieSides, natural)], finesse,
                natural + finesse));
            rolled.Add((unit, rolled.Count, natural + finesse));
        }

        return rolled
            .OrderByDescending(r => r.Total)
            .ThenByDescending(r => r.Unit.Attributes.Finesse)
            .ThenBy(r => r.Unit.Faction)
            .ThenBy(r => r.Index)
            .Select(r => r.Unit.Id)
            .ToList();
    }
}
