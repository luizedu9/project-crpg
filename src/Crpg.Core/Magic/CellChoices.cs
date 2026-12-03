using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// The cells a caster may pick for one cast of a spell with an <see cref="ICellChoice"/> effect (validator, previews, UI and
/// AI share it): Flashpoint's wet cells of its area, Condense's dry cells next to its target, Draw Water's dry cells next
/// to its target when the cost takes 2 water; a Matter spell's stone cells (Rulebook §16: plain ground within 1, the
/// caster's cell first, then row by row — the cells it doesn't pick are taken in that order); a Light spell's Charged
/// unit (Rulebook §15: the cell of the unit that pays; unpicked, the suggested one); Refine's rubble cells (Rulebook §17,
/// like stone).
/// </summary>
public static class CellChoices
{
    /// <summary>
    /// The cells <paramref name="caster"/> may pick for <paramref name="ability"/> at <paramref name="target"/>, row then
    /// column (stone: the suggested order); empty for a spell without a choice.
    /// </summary>
    public static IReadOnlyList<GridPos> Cells(
        IReadOnlyBattleState state, Unit caster, AbilityDefinition ability, GridPos target)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(ability);
        if (ability.Spell is not { } spell || Max(state, caster, spell) == 0)
        {
            return [];
        }

        if (spell.Cost is StoneAndManaCost)
        {
            return StoneAndManaCost.Sources(state, caster.Position); // Matter: suggested order, own cell first
        }

        if (spell.Cost is RubbleAndManaCost)
        {
            return RubbleAndManaCost.Sources(state, caster.Position); // Refine: its rubble, own cell first (Rulebook §17)
        }

        if (spell.Cost is ChargedAndManaCost charge)
        {
            // Light: the Charged units that could pay, suggested order (Rulebook §15)
            return charge.Sources(state, caster).Select(u => u.Position).ToList();
        }

        IEnumerable<GridPos> cells = spell.Effects.Any(e => e is ChosenBoilEffect) && spell.Area is { } area
            ? area.Cells(state.MapFor(ability.Delivery), caster.Position, target).Where(state.IsWet)
            : TerrainEffects.Neighbours(target).Where(c => Water.IsDry(state, c));
        return cells.Distinct().OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
    }

    /// <summary>
    /// Most cells the caster may pick now: the effects' <see cref="ICellChoice.MaxCells"/>; Draw Water's pick needs a second
    /// water, so it is capped by the water its cost would take minus one; a stone cost: its stone.
    /// </summary>
    public static int Max(IReadOnlyBattleState state, Unit caster, SpellDefinition spell)
    {
        ArgumentNullException.ThrowIfNull(spell);
        if (spell.Cost is StoneAndManaCost stone)
        {
            return stone.StoneFor(caster); // the caster picks the stone cells (Rulebook §16), after its gear's discount
        }

        if (spell.Cost is RubbleAndManaCost rubble)
        {
            return rubble.Rubble; // Refine: the caster picks the rubble cells (Rulebook §17)
        }

        if (spell.Cost is ChargedAndManaCost)
        {
            return 1; // the caster picks which Charged unit pays (Rulebook §15)
        }

        var max = spell.Effects.OfType<ICellChoice>().Sum(c => c.MaxCells);
        if (max > 0 && spell.Effects.Any(e => e is DrawWaterEffect))
        {
            max = Math.Min(max, Math.Max(0, spell.Cost.Plan(caster, state).WaterCells.Count - 1));
        }

        return max;
    }
}
