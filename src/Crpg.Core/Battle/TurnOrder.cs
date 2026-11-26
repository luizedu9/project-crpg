using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Initiative rolling and ordering (Rulebook §5).</summary>
public static class TurnOrder
{
    /// <summary>
    /// Rolls <c>d20 + Finesse</c> for each unit (in list order) and sorts descending.
    /// Ties: higher Finesse first, then Player faction, then list order. When <paramref name="events"/> is given it
    /// records <see cref="InitiativeRolling"/> (the rollers), then each roll (<see cref="DiceRolled"/>,
    /// <see cref="RollPurpose.Initiative"/>).
    /// </summary>
    public static IReadOnlyList<UnitId> Roll(
        IReadOnlyList<Unit> units, IDiceRoller dice, RulesConfig rules, ICollection<IBattleEvent>? events = null) =>
        RollScores(units, dice, rules, events).OrderBy(s => s, InitiativeScore.Order).Select(s => s.Unit).ToList();

    /// <summary>The rolls of <see cref="Roll"/>, unsorted (list order), recorded the same way.</summary>
    internal static IReadOnlyList<InitiativeScore> RollScores(
        IReadOnlyList<Unit> units, IDiceRoller dice, RulesConfig rules, ICollection<IBattleEvent>? events = null)
    {
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(dice);
        ArgumentNullException.ThrowIfNull(rules);

        events?.Add(new InitiativeRolling(units.Select(u => u.Id).ToList()));
        var rolled = new List<InitiativeScore>();
        foreach (var unit in units)
        {
            var natural = dice.Roll(rules.InitiativeDieSides);
            var finesse = unit.Attributes.Finesse;
            events?.Add(new DiceRolled(
                unit.Id, null, RollPurpose.Initiative, [new DieResult(rules.InitiativeDieSides, natural)], finesse,
                natural + finesse));
            rolled.Add(new InitiativeScore(unit.Id, natural + finesse, finesse, unit.Faction, rolled.Count));
        }

        return rolled;
    }
}

/// <summary>One unit's initiative roll (Rulebook §5) and its tie-breaks: Finesse, then the Player faction, then list order.</summary>
internal readonly record struct InitiativeScore(UnitId Unit, int Total, int Finesse, Faction Faction, int Index)
{
    /// <summary>Acting order: higher total first, then higher Finesse, then Player, then list order.</summary>
    internal static IComparer<InitiativeScore> Order { get; } = Comparer<InitiativeScore>.Create((a, b) =>
        a.Total != b.Total ? b.Total.CompareTo(a.Total)
        : a.Finesse != b.Finesse ? b.Finesse.CompareTo(a.Finesse)
        : a.Faction != b.Faction ? a.Faction.CompareTo(b.Faction)
        : a.Index.CompareTo(b.Index));
}
