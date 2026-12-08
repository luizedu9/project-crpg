using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Conditions;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Waves (Rulebook §15): silence (Silenced, a Hush) and the units of a Waves spell's own area, which may pay its Draw.
/// </summary>
public static class Waves
{
    /// <summary>
    /// Whether <paramref name="unit"/> can't cast spells now, Reaction spells included: it is Silenced (Thunderclap) or
    /// stands inside a Hush (Rulebook §15).
    /// </summary>
    public static bool IsSilenced(IReadOnlyBattleState state, Unit unit)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        return !ConditionRules.AllowsSpells(unit.Conditions) || state.AreaEffects.Has(unit.Position, AreaEffect.Hush);
    }

    /// <summary>
    /// The living units (no objects) in the area of <paramref name="ability"/> cast by <paramref name="caster"/> at
    /// <paramref name="cell"/>, row by row: the units a Waves spell can also Draw from (Rulebook §9.7, §15). Empty when
    /// its cost doesn't draw from its area (<see cref="ChargeCost.FromArea"/>).
    /// </summary>
    public static IReadOnlyList<Unit> AreaUnits(
        IReadOnlyBattleState state, AbilityDefinition ability, Unit caster, GridPos cell)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(ability);
        ArgumentNullException.ThrowIfNull(caster);
        if (ability.Spell is not { Area: { } area, Cost: ChargeCost { FromArea: true } } || !state.Map.Contains(cell))
        {
            return [];
        }

        return area.Cells(state.AreaMapFor(ability), caster.Position, cell)
            .Select(state.UnitAt)
            .OfType<Unit>()
            .Where(u => u.IsAlive && !u.IsObject)
            .Distinct()
            .ToList();
    }
}
