using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// The cells a caster may pick for one cast of a spell with an <see cref="ICellChoice"/> effect (validator, previews, UI and
/// AI share it): Flashpoint's wet cells of its area, Wind's cloud cells within its reach (a picked cloud disperses;
/// Rulebook §13); a Draw's Charged units (Rulebook §9.7, §15: the cells of the units that pay; unpicked, the suggested
/// ones); the units a <see cref="SpellDefinition.ChoosesUnits"/> spell affects (Levitate, Drop; Rulebook §11);
/// Transmutation's cells (Rulebook §17: Transpose's destinations, Fixation's states, Exchange's receivers, Solidify's
/// further cells, Permute's allies), which may depend on the cast's option.
/// </summary>
public static class CellChoices
{
    /// <summary>
    /// The cells <paramref name="caster"/> may pick for <paramref name="ability"/> at <paramref name="target"/> with
    /// <paramref name="option"/> (<see cref="SpellOptions"/>; null = the first), row then column (a Draw: the suggested
    /// order); empty for a spell without a choice.
    /// </summary>
    public static IReadOnlyList<GridPos> Cells(
        IReadOnlyBattleState state, Unit caster, AbilityDefinition ability, GridPos target, string? option = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(ability);
        if (ability.Spell is not { } spell || Max(state, caster, spell) == 0)
        {
            return [];
        }

        if (spell.ChoosesUnits)
        {
            return Units(state, caster, ability, target).Select(u => u.Position).ToList();
        }

        if (Transmutation.Choices(state, caster, ability, spell, target, option) is { } transmuted)
        {
            return transmuted; // Rulebook §17
        }

        if (spell.Cost is ChargeCost charge)
        {
            // a Draw: the Charged units that could pay, suggested order (Rulebook §9.7)
            return charge.Sources(state, caster, spell.SpentTarget(state.UnitAt(target)),
                    Waves.AreaUnits(state, ability, caster, target)) // Waves: its own area too (Rulebook §15)
                .Select(u => u.Position).ToList();
        }

        if (spell.Effects.OfType<WindEffect>().FirstOrDefault() is { } wind)
        {
            return Weather.Clouds(state, caster.Position, wind.Reach).SelectMany(c => c.Cells)
                .Distinct().OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
        }

        return spell.Effects.Any(e => e is ChosenBoilEffect) && spell.Area is { } area
            ? area.Cells(state.MapFor(ability), caster.Position, target).Where(state.IsWet)
                .Distinct().OrderBy(c => c.Y).ThenBy(c => c.X).ToList()
            : [];
    }

    /// <summary>
    /// Most cells the caster may pick now: the effects' <see cref="ICellChoice.MaxCells"/>; a Draw: its Charged units.
    /// </summary>
    public static int Max(IReadOnlyBattleState state, Unit caster, SpellDefinition spell)
    {
        ArgumentNullException.ThrowIfNull(spell);
        if (spell.ChoosesUnits)
        {
            return MaxUnits; // Levitate, Drop: any number of the units offered (Rulebook §11)
        }

        if (spell.Cost is ChargeCost charge)
        {
            return charge.Draw; // the caster picks which Charged units pay (Rulebook §9.7)
        }

        return spell.Effects.OfType<ICellChoice>().Sum(c => c.MaxCells);
    }

    /// <summary>
    /// The units a <see cref="SpellDefinition.ChoosesUnits"/> spell may affect, row then column: Drop's living units
    /// holding its condition within its reach that the caster sees (Rulebook §11); otherwise the living units (no object)
    /// in the spell's area at <paramref name="target"/> (Levitate). Empty for other spells.
    /// </summary>
    public static IReadOnlyList<Unit> Units(IReadOnlyBattleState state, Unit caster, AbilityDefinition ability, GridPos target)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(ability);
        if (ability.Spell is not { ChoosesUnits: true } spell)
        {
            return [];
        }

        IEnumerable<Unit> units;
        if (spell.Effects.OfType<DropEffect>().FirstOrDefault() is { } drop)
        {
            units = state.Units.Where(u => u.HasCondition(drop.Condition)
                && Octagonal.Distance(caster.Position, u.Position) <= drop.Reach
                && LineOfSight.HasLineOfSight(state.Map, caster.Position, u.Position));
        }
        else if (spell.Area is { } area)
        {
            var cells = area.Cells(state.MapFor(ability.Delivery), caster.Position, target).ToHashSet();
            units = state.Units.Where(u => cells.Contains(u.Position));
        }
        else
        {
            return [];
        }

        return units.Where(u => u.IsAlive && !u.IsObject)
            .OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X).ToList();
    }

    /// <summary>
    /// The units a <see cref="SpellDefinition.ChoosesUnits"/> spell affects: those of <see cref="Units"/> on the
    /// <paramref name="chosen"/> cells, or — none chosen — every enemy of the caster among them.
    /// </summary>
    public static IReadOnlyList<Unit> ChosenUnits(
        IReadOnlyBattleState state, Unit caster, AbilityDefinition ability, GridPos target, IReadOnlyList<GridPos> chosen)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        var units = Units(state, caster, ability, target);
        return chosen.Count > 0
            ? units.Where(u => chosen.Contains(u.Position)).ToList()
            : units.Where(u => u.Faction != caster.Faction).ToList();
    }

    /// <summary>The most units a <see cref="SpellDefinition.ChoosesUnits"/> spell lets its caster pick (no real limit).</summary>
    private const int MaxUnits = 99;
}
