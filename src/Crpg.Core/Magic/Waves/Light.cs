using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Light and darkness (Rulebook §15, §4.9): Veiled ending and Flare's effect on the board. Darkness lit by a burning
/// cell isn't removed; it just isn't dark (<c>BattleState.IsDark</c>).
/// </summary>
internal static class Light
{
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
    /// Flare and Blinding Flash (Rulebook §15), before their rolls: the darkness within <see cref="FlareEffect.Radius"/>
    /// of <paramref name="center"/> clears (<see cref="AreaEffectChanged"/>) and, with <see cref="FlareEffect.Unveils"/>,
    /// every unit of <paramref name="caught"/> loses Veiled.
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

        foreach (var unit in flare.Unveils ? caught : [])
        {
            Unveil(unit, events);
        }
    }
}
