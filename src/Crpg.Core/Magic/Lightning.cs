using Crpg.Core.Battle;
using Crpg.Core.Conditions;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>Where lightning goes (Rulebook §14): chain jumps and Conduit Line's line. Pure: execution and previews share it.</summary>
public static class Lightning
{
    /// <summary>
    /// Whether <paramref name="spell"/>'s lightning conducts through <paramref name="unit"/>: it has the conductor
    /// (Charged) or a condition that conducts lightning (Wet, Rulebook §4.9). False for a spell that isn't lightning.
    /// </summary>
    public static bool Conducts(SpellDefinition spell, Unit unit) =>
        spell.Conductor is { } conductor
        && (unit.HasCondition(conductor) || ConditionRules.ConductsLightning(unit.Conditions));

    /// <summary>
    /// Whether <paramref name="unit"/> meets <paramref name="spell"/>'s <see cref="SpellDefinition.TargetCondition"/>
    /// (none = always). For lightning whose required condition is its conductor (Conduit Line), a unit it conducts through counts.
    /// </summary>
    public static bool MeetsTargetCondition(SpellDefinition spell, Unit unit) =>
        spell.TargetCondition is not { } needed
        || unit.HasCondition(needed)
        || (needed == spell.Conductor && Conducts(spell, unit));

    /// <summary>
    /// The jumps of <paramref name="spell"/>'s Arc Discharge after it hits <paramref name="first"/>, in order: while a
    /// living unit (never an object) with the spell's conductor is within <see cref="SpellDefinition.JumpRange"/>
    /// of a unit already reached, the lightning jumps to it — nearest first (ties: the earlier unit reached, then row,
    /// then column). Each unit is reached once; there is no other limit. Empty for a spell that doesn't jump.
    /// </summary>
    public static IReadOnlyList<(Unit From, Unit To)> ChainPath(IReadOnlyBattleState state, SpellDefinition spell, Unit first)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(spell);
        var jumps = new List<(Unit From, Unit To)>();
        if (spell.Conductor is not { } conductor || spell.JumpRange <= 0)
        {
            return jumps;
        }

        var reached = new List<Unit> { first };
        while (true)
        {
            var next = state.Units
                .Where(u => u.IsAlive && !u.IsObject && !reached.Contains(u) && Conducts(spell, u))
                .SelectMany(u => reached.Select((from, order) => (To: u, From: from, Order: order,
                    Distance: Octagonal.Distance(from.Position, u.Position))))
                .Where(j => j.Distance <= spell.JumpRange)
                .OrderBy(j => j.Distance)
                .ThenBy(j => j.Order)
                .ThenBy(j => j.To.Position.Y)
                .ThenBy(j => j.To.Position.X)
                .Select(j => ((Unit From, Unit To)?)(j.From, j.To))
                .FirstOrDefault();
            if (next is not { } jump)
            {
                return jumps;
            }

            jumps.Add(jump);
            reached.Add(jump.To);
        }
    }

    /// <summary>Conduit Line's cells: the line between the two targets' cells, both included, in row order.</summary>
    public static IReadOnlyList<GridPos> ConduitLineCells(GridPos from, GridPos to) =>
        LineOfSight.SupercoverLine(from, to).Distinct().OrderBy(c => c.Y).ThenBy(c => c.X).ToList();

    /// <summary>The living units (no objects) on Conduit Line's line between two cells, in row order.</summary>
    public static IReadOnlyList<Unit> ConduitLineUnits(IReadOnlyBattleState state, GridPos from, GridPos to)
    {
        ArgumentNullException.ThrowIfNull(state);
        return ConduitLineCells(from, to)
            .Select(state.UnitAt)
            .OfType<Unit>()
            .Where(u => u.IsAlive && !u.IsObject)
            .Distinct()
            .ToList();
    }
}
