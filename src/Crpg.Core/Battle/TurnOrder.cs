using Crpg.Core.Abilities;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Initiative rolling and ordering (spec §3.9).</summary>
public static class TurnOrder
{
    /// <summary>
    /// Rolls <c>d20 + InitiativeBonus</c> for each unit (in list order) and sorts descending.
    /// Ties: higher bonus first, then Player faction, then list order.
    /// </summary>
    public static IReadOnlyList<UnitId> Roll(IReadOnlyList<Unit> units, IDiceRoller dice, RulesConfig rules)
    {
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(dice);
        ArgumentNullException.ThrowIfNull(rules);

        var rolled = units
            .Select((unit, index) => (
                Unit: unit,
                Index: index,
                Total: dice.Roll(rules.InitiativeDieSides) + unit.Definition.InitiativeBonus))
            .ToList();

        return rolled
            .OrderByDescending(r => r.Total)
            .ThenByDescending(r => r.Unit.Definition.InitiativeBonus)
            .ThenBy(r => r.Unit.Faction)
            .ThenBy(r => r.Index)
            .Select(r => r.Unit.Id)
            .ToList();
    }
}
