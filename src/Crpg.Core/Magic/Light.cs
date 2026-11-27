using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Light and darkness (Rulebook §15, §4.9): Veiled ending, Flare's and Eclipse's effects on the board, Shroud's darkness.
/// Darkness lit by a Luminous Aura or a burning cell isn't removed; it just isn't dark (<c>BattleState.IsDark</c>).
/// </summary>
internal static class Light
{
    /// <summary>
    /// Luminous Aura (Rulebook §15): every living unit holding a <see cref="Veil"/> within a <see cref="LightAura"/>'s
    /// radius of its bearer loses it. Run after walks, slides and casts.
    /// </summary>
    internal static void Update(BattleState state, List<IBattleEvent> events)
    {
        var lights = state.Units
            .Where(u => u.IsAlive)
            .SelectMany(u => ConditionRules.LightAuras(u.Conditions).Select(a => (u.Position, a.Radius)))
            .ToList();
        if (lights.Count == 0)
        {
            return;
        }

        foreach (var unit in state.Units.Where(u => u.IsAlive && ConditionRules.VeilReach(u.Conditions) is not null)
                     .OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X).ToList())
        {
            if (lights.Any(l => Octagonal.Distance(l.Position, unit.Position) <= l.Radius))
            {
                Unveil(unit, events);
            }
        }
    }

    /// <summary>Ends every condition with a <see cref="Veil"/> on <paramref name="unit"/> (<see cref="ConditionRemoved"/>).</summary>
    internal static void Unveil(Unit unit, List<IBattleEvent> events)
    {
        foreach (var veil in unit.Conditions.Where(c => c.Definition.Effects.OfType<Veil>().Any()).ToList())
        {
            unit.RemoveCondition(veil.Definition.Id);
            events.Add(new ConditionRemoved(unit.Id, veil.Definition.Id, veil.Definition.Name));
        }
    }

    /// <summary>
    /// Veiled ends early (Rulebook §15) when its holder <paramref name="user"/> attacks (a weapon, unarmed, natural or
    /// opportunity attack), casts a damaging spell, or casts a Utility spell that rolls against an enemy —
    /// <paramref name="targets"/> are the units the spell will affect (its target, second target or area units).
    /// </summary>
    internal static void BreakVeil(
        Unit user, AbilityDefinition ability, IEnumerable<Unit> targets, List<IBattleEvent> events)
    {
        if (ConditionRules.VeilReach(user.Conditions) is null)
        {
            return;
        }

        var inArea = ability.Spell?.Area is not null;
        var hostile = ability.IsAttack || ability.DealsDamage
            || targets.Any(t => t.Faction != user.Faction && SpellExecutor.Rolls(user, t, ability, inArea));
        if (hostile)
        {
            Unveil(user, events);
        }
    }

    /// <summary>
    /// Flare (Rulebook §15), before its rolls: the darkness within <see cref="FlareEffect.Radius"/> of
    /// <paramref name="center"/> clears (<see cref="AreaEffectChanged"/>) and every unit of <paramref name="caught"/>
    /// loses Veiled.
    /// </summary>
    internal static void Flare(
        BattleState state, GridPos center, FlareEffect flare, IEnumerable<Unit> caught, List<IBattleEvent> events)
    {
        var lit = state.AreaEffects.CellsWith(AreaEffect.Darkness)
            .Where(c => Octagonal.Distance(c, center) <= flare.Radius)
            .OrderBy(c => c.Y).ThenBy(c => c.X)
            .ToList();
        foreach (var cell in lit)
        {
            state.AreaEffects.Remove(cell, AreaEffect.Darkness);
        }

        if (lit.Count > 0)
        {
            events.Add(new AreaEffectChanged(AreaEffect.Darkness, [], lit));
        }

        foreach (var unit in caught)
        {
            Unveil(unit, events);
        }
    }

    /// <summary>
    /// Eclipse (Rulebook §15) on <paramref name="cells"/>: every living unit there loses the effect's conditions, every
    /// burning cell there is put out (<see cref="GroundChangeCause.Eclipse"/>); if anything ended, the caster gains
    /// <see cref="EclipseEffect.CasterCondition"/>.
    /// </summary>
    internal static void Eclipse(
        BattleState state, Unit caster, IReadOnlyList<GridPos> cells, EclipseEffect eclipse, List<IBattleEvent> events)
    {
        var absorbed = false;
        foreach (var unit in cells.Select(state.UnitAt).OfType<Unit>().Distinct().ToList())
        {
            foreach (var id in eclipse.Conditions)
            {
                if (unit.Conditions.FirstOrDefault(c => c.Definition.Id == id) is { } held)
                {
                    unit.RemoveCondition(id);
                    events.Add(new ConditionRemoved(unit.Id, held.Definition.Id, held.Definition.Name));
                    absorbed = true;
                }
            }
        }

        var fires = cells.Where(c => state.Ground.Remove(c, GroundState.Burning))
            .OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
        if (fires.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Burning, [], fires, GroundChangeCause.Eclipse));
            absorbed = true;
        }

        if (absorbed && caster.IsAlive)
        {
            StateOps.ApplyCondition(state, caster, state.Rules.Conditions.Get(eclipse.CasterCondition), caster, events);
        }
    }
}
