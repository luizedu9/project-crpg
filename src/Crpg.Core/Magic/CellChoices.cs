using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// The cells a caster may pick for one cast of a spell with an <see cref="ICellChoice"/> effect (validator, previews, UI and
/// AI share it): Flashpoint's wet cells of its area, Wind's cloud cells within its reach (a picked cloud disperses;
/// Rulebook §13); a Draw's Charged units (Rulebook §9.7, §15: the cells of the units that pay; unpicked, the suggested
/// ones); Matter's cells (Rulebook §17: Transpose's destinations, Solidify's further cells), which may
/// depend on the cast's option.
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

        if (Matter.Choices(state, caster, ability, spell, target, option) is { } transmuted)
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

        return spell.Effects.Any(e => e is ChosenBoilEffect) && spell.Area is { } area
            ? area.Cells(state.AreaMapFor(ability), caster.Position, target).Where(state.IsWet)
                .Distinct().OrderBy(c => c.Y).ThenBy(c => c.X).ToList()
            : [];
    }

    /// <summary>
    /// Most cells the caster may pick now: the effects' <see cref="ICellChoice.MaxCells"/>; a Draw: its Charged units.
    /// </summary>
    public static int Max(IReadOnlyBattleState state, Unit caster, SpellDefinition spell)
    {
        ArgumentNullException.ThrowIfNull(spell);
        if (spell.Cost is ChargeCost charge)
        {
            return charge.All || charge.Nearest ? 0 : charge.Draw; // the caster picks which Charged units pay (Rulebook §9.7); Capacitor takes all, Waves the nearest
        }

        return spell.Effects.OfType<ICellChoice>().Sum(c => c.MaxCells);
    }
}
