using Crpg.Core.Battle;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>Where lightning goes (Rulebook §14): chain jumps and Conduit Line's line. Pure: execution and previews share it.</summary>
public static class Lightning
{
    /// <summary>
    /// Whether <paramref name="spell"/>'s lightning conducts through <paramref name="unit"/>: it has the conductor
    /// (Charged), a condition that conducts lightning (Wet, Rulebook §4.9) or Superconductor (§7). False for a spell that
    /// isn't lightning.
    /// </summary>
    public static bool Conducts(SpellDefinition spell, Unit unit) =>
        spell.Conductor is { } conductor
        && (unit.HasCondition(conductor) || ConditionRules.ConductsLightning(unit.Conditions)
            || unit.Conditions.Any(c => c.Definition.Effects.Any(e => e is Superconducts)));

    /// <summary>
    /// Whether <paramref name="unit"/> holds a Superconductor whose clock is <paramref name="caster"/> (Rulebook §7): that
    /// caster's lightning passes through it — no damage, no grounding — and may jump to it even if it is an ally.
    /// </summary>
    public static bool Shields(Unit caster, Unit unit)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(unit);
        return unit.Conditions.Any(c => c.Clock == caster.Id && c.Definition.Effects.Any(e => e is Superconducts));
    }

    /// <summary>The extra dice of a jump that leaves <paramref name="unit"/> (Superconductor: <c>1d6</c>); null = none.</summary>
    public static DiceExpression? JumpBonus(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return unit.Conditions.SelectMany(c => c.Definition.Effects).OfType<Superconducts>().FirstOrDefault()?.JumpBonus;
    }

    /// <summary>
    /// Whether <paramref name="unit"/> meets <paramref name="spell"/>'s <see cref="SpellDefinition.TargetCondition"/>
    /// (none = always). For lightning whose required condition is its conductor (Conduit Line), a unit it conducts through counts.
    /// </summary>
    public static bool MeetsTargetCondition(SpellDefinition spell, Unit unit) =>
        spell.TargetCondition is not { } needed
        || unit.HasCondition(needed)
        || (needed == spell.Conductor && Conducts(spell, unit));

    /// <summary>
    /// Arc Discharge's next jump from <paramref name="last"/>, the last unit hit (Rulebook §14): a living enemy of
    /// <paramref name="caster"/> (never an object; an ally only through the caster's own Superconductor,
    /// <see cref="Shields"/>) that the lightning conducts through (<see cref="Conducts"/>),
    /// not in <paramref name="reached"/>, within <see cref="JumpRange"/> of <paramref name="last"/> — no
    /// line of sight needed; the nearest to <paramref name="last"/>, ties: nearest the caster, then placement order.
    /// Null when there is none or the spell doesn't jump.
    /// </summary>
    public static Unit? NextJump(
        IReadOnlyBattleState state, SpellDefinition spell, Unit caster, Unit last, IReadOnlyCollection<Unit> reached)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(spell);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(last);
        ArgumentNullException.ThrowIfNull(reached);
        if (spell.Conductor is null || spell.JumpRange <= 0)
        {
            return null;
        }

        var range = JumpRange(spell, caster);
        return state.Units
            .Select((unit, order) => (unit, order))
            .Where(c => c.unit.IsAlive && !c.unit.IsObject
                && (c.unit.Faction != caster.Faction || Shields(caster, c.unit))
                && !reached.Contains(c.unit) && Conducts(spell, c.unit)
                && Octagonal.Distance(last.Position, c.unit.Position) <= range)
            .OrderBy(c => Octagonal.Distance(last.Position, c.unit.Position))
            .ThenBy(c => Octagonal.Distance(caster.Position, c.unit.Position))
            .ThenBy(c => c.order)
            .Select(c => c.unit)
            .FirstOrDefault();
    }

    /// <summary>
    /// How far <paramref name="caster"/>'s lightning jumps (Rulebook §14): the spell's <see cref="SpellDefinition.JumpRange"/>
    /// plus the caster's gear (Conductor's Circlet +1, Rulebook §8.9); 0 for a spell that doesn't jump.
    /// </summary>
    public static int JumpRange(SpellDefinition spell, Unit caster)
    {
        ArgumentNullException.ThrowIfNull(spell);
        ArgumentNullException.ThrowIfNull(caster);
        return spell.JumpRange <= 0 ? 0 : spell.JumpRange + caster.Inventory.Gear.JumpRange;
    }

    /// <summary>
    /// The jumps of <paramref name="caster"/>'s Arc Discharge after it hits <paramref name="first"/>, in order, if every
    /// jump hits (a preview: a Graze or Miss stops the real chain): <see cref="NextJump"/> from the last unit hit, each
    /// unit once, at most <see cref="SpellDefinition.MaxJumps"/>. Empty for a spell that doesn't jump.
    /// </summary>
    public static IReadOnlyList<(Unit From, Unit To)> ChainPath(
        IReadOnlyBattleState state, SpellDefinition spell, Unit caster, Unit first)
    {
        ArgumentNullException.ThrowIfNull(spell);
        var jumps = new List<(Unit From, Unit To)>();
        var reached = new List<Unit> { first };
        var last = first;
        while (jumps.Count < spell.MaxJumps && NextJump(state, spell, caster, last, reached) is { } next)
        {
            jumps.Add((last, next));
            reached.Add(next);
            last = next;
        }

        return jumps;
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
