using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>Resolves a <see cref="PushEffect"/> (Rulebook §10): mass rule, cell-by-cell slides, collision damage.</summary>
internal static class PushResolver
{
    /// <summary>Applies the push of <paramref name="target"/> by <paramref name="caster"/> (the roll, if any, already hit).</summary>
    internal static IEnumerable<PendingReaction> Apply(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit target,
        AbilityDefinition ability,
        PushEffect push,
        RollOutcome outcome,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        var (dx, dy) = GridDirection.Snap(caster.Position, target.Position);
        var cells = Math.Max(1, AttackResolver.Reduce(push.Cells, outcome)); // a graze: half as far, at least 1 (Rulebook §2.2)
        int targetCells, casterCells;
        if (caster.Mass > target.Mass)
        {
            (targetCells, casterCells) = (cells, 0);
        }
        else if (caster.Mass == target.Mass)
        {
            targetCells = cells / 2;
            casterCells = cells - targetCells;
        }
        else
        {
            (targetCells, casterCells) = (0, cells);
        }

        if (targetCells > 0)
        {
            var slide = Slide(state, target, dx, dy, targetCells, events);
            if (slide.StoppedEarly)
            {
                var damage = SpellExecutor.Dealt(state, caster, ability, RollEvents.Damage(
                    caster, target, RollPurpose.CollisionDamage, push.CollisionDamage, outcome, extraDice: null,
                    ability.DamageType, dice, state.Rules, events));
                foreach (var pending in Collide(state, reactions, caster, target, slide.BlockedBy, damage, events))
                {
                    yield return pending;
                }
            }
        }

        if (casterCells > 0 && state.Phase != BattlePhase.Ended && caster.IsAlive)
        {
            Slide(state, caster, -dx, -dy, casterCells, events);
        }
    }

    /// <summary>
    /// A <see cref="SlideEffect"/> (Gust, Tidal Wave; Rulebook §13): <paramref name="target"/> slides along
    /// <paramref name="direction"/> whatever its mass; stopped early it takes the collision roll (+ the caster's Might only
    /// when the effect adds it), split with a unit it hits like Push.
    /// </summary>
    internal static IEnumerable<PendingReaction> SlideAndCollide(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit target,
        AbilityDefinition ability,
        (int Dx, int Dy) direction,
        SlideEffect slide,
        RollOutcome outcome,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        if (target.IsObject || (direction.Dx == 0 && direction.Dy == 0))
        {
            yield break; // walls don't slide; a spell cast on the caster's own cell has no direction
        }

        var moved = Slide(state, target, direction.Dx, direction.Dy, Math.Max(1, AttackResolver.Reduce(slide.Cells, outcome)), events);
        if (!moved.StoppedEarly || !target.IsAlive)
        {
            yield break;
        }

        var damage = SpellExecutor.Dealt(state, caster, ability, RollEvents.Damage(
            caster, target, RollPurpose.CollisionDamage, slide.CollisionDamage, outcome, [],
            slide.AddsMight ? 0 : -caster.DamageBonus, ability.DamageType, dice, state.Rules, events));
        foreach (var pending in Collide(state, reactions, caster, target, moved.BlockedBy, damage, events))
        {
            yield return pending;
        }
    }

    /// <summary>Slides <paramref name="unit"/> up to <paramref name="cells"/> along (dx, dy), stopping before anything in the way (Push, Lodestone).</summary>
    internal static UnitPushed Slide(BattleState state, Unit unit, int dx, int dy, int cells, List<IBattleEvent> events)
    {
        var path = new List<GridPos> { unit.Position };
        Unit? blocker = null;
        var current = unit.Position;
        while (path.Count - 1 < cells)
        {
            var next = current.Offset(dx, dy);
            if (!GridDirection.CanStep(state.Map, current, dx, dy))
            {
                break;
            }

            if (state.UnitAt(next) is { } other && other.Id != unit.Id)
            {
                blocker = other;
                break;
            }

            current = next;
            path.Add(current);
        }

        unit.Position = current;
        var pushed = new UnitPushed(unit.Id, path, path.Count - 1 < cells, blocker?.Id);
        events.Add(pushed);
        Water.AfterMove(state, unit, path, events); // pushed into water: Wet (Rulebook §4.9)
        return pushed;
    }

    /// <summary>
    /// Applies one collision roll (already including the caster's Might): full to the target against an obstacle, half
    /// (rounded up) to it and to the unit it hit. Each may Absorb Impact first (target, then the other unit).
    /// </summary>
    private static IEnumerable<PendingReaction> Collide(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit target,
        UnitId? blockedBy,
        int damage,
        List<IBattleEvent> events)
    {
        if (blockedBy is not { } otherId)
        {
            foreach (var pending in reactions.TakeDamage(caster, target, damage, DamageType.Physical, true, events))
            {
                yield return pending;
            }

            StateOps.ResolveDefeats(state, [target], events);
            yield break;
        }

        var other = state.GetUnit(otherId);
        var half = (damage + 1) / 2;
        foreach (var pending in reactions.TakeDamage(caster, target, half, DamageType.Physical, true, events))
        {
            yield return pending;
        }

        foreach (var pending in reactions.TakeDamage(caster, other, half, DamageType.Physical, true, events))
        {
            yield return pending;
        }

        StateOps.ResolveDefeats(state, [target, other], events);
    }
}
