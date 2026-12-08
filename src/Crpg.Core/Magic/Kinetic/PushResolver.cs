using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Forced movement (Rulebook §4.4): Push, Swing, slides (Juggernaut's shove aside) and pulls move a unit cell by cell without
/// Striding; Heavy halves it, Buoyant doubles it, Pinned prevents it; entering oil or ice it slides farther (Lubrication);
/// burning cells entered burn. Stopped early by a wall, the map edge, a blocked corner, an object or a unit, the unit takes
/// the collision damage.
/// </summary>
internal static class PushResolver
{
    /// <summary>
    /// Applies the push of <paramref name="target"/> by <paramref name="caster"/> (the roll, if any, already landed): the
    /// target slides away from the caster (a graze: half, at least 1), then on a graze the caster slides back
    /// <see cref="PushEffect.GrazeRecoil"/> cells. Against an object the object holds and the caster is bounced back the
    /// same distance instead (Rulebook §10). The caster's own slide never deals collision damage.
    /// </summary>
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
        if (outcome == RollOutcome.Graze && !push.GrazeShoves)
        {
            yield break; // Wind (Rulebook §13): a Graze moves no one
        }

        var cells = Math.Max(1, AttackResolver.Reduce(push.Cells, outcome)); // a graze: half as far, at least 1
        if (target.IsObject)
        {
            Slide(state, caster, -dx, -dy, cells, dice, events);
            yield break;
        }

        foreach (var pending in reactions.OfferAnchor(
            caster, target, target.ForcedMovement(cells), events))
        {
            yield return pending; // Anchor (Rulebook §11): no shove, no collision; the Graze recoil still happens
        }

        var slide = reactions.AnchoredLast ? null : Slide(state, target, dx, dy, cells, dice, events);
        if (slide is { StoppedEarly: true } && target.IsAlive && state.Phase != BattlePhase.Ended)
        {
            var damage = RollEvents.Damage(
                caster, target, RollPurpose.CollisionDamage, push.CollisionDamage, outcome, [], 0, ability.DamageType,
                dice, state.Rules, events, doubleDice: HeavyCollision(state, target, slide.BlockedBy));
            foreach (var pending in Collide(state, reactions, caster, target, slide.BlockedBy, damage, events))
            {
                yield return pending;
            }
        }

        if (outcome == RollOutcome.Graze && push.GrazeRecoil > 0 && caster.IsAlive && state.Phase != BattlePhase.Ended)
        {
            Slide(state, caster, -dx, -dy, push.GrazeRecoil, dice, events); // the recoil: no collision damage
        }
    }

    /// <summary>
    /// A <see cref="SlideEffect"/> (Juggernaut's shove aside; Rulebook §10): <paramref name="target"/> slides along
    /// <paramref name="direction"/>; stopped early it takes the collision roll (+ the caster's Might only when the effect
    /// adds it), split with a unit it hits like Push.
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

        var cells = Math.Max(1, AttackResolver.Reduce(slide.Cells, outcome));
        foreach (var pending in reactions.OfferAnchor(
            caster, target, target.ForcedMovement(cells), events))
        {
            yield return pending;
        }

        if (reactions.AnchoredLast)
        {
            yield break; // Anchor (Rulebook §11)
        }

        var moved = Slide(state, target, direction.Dx, direction.Dy, cells, dice, events);
        if (!moved.StoppedEarly || !target.IsAlive || state.Phase == BattlePhase.Ended)
        {
            yield break;
        }

        var damage = RollEvents.Damage(
            caster, target, RollPurpose.CollisionDamage, slide.CollisionDamage, outcome, [],
            slide.AddsMight ? 0 : -caster.DamageBonus, ability.DamageType, dice, state.Rules, events,
            doubleDice: HeavyCollision(state, target, moved.BlockedBy));
        foreach (var pending in Collide(state, reactions, caster, target, moved.BlockedBy, damage, events))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Gravitic Pull (Rulebook §11): <paramref name="target"/> is pulled toward the caster, <see cref="PullEffect.Cells"/>
    /// (<see cref="PullEffect.GrazeCells"/> on a Graze) — after Anchor — stopping beside the caster without a collision;
    /// stopped early by anything else it takes the collision dice + Might, split like Push. Objects don't move.
    /// </summary>
    internal static IEnumerable<PendingReaction> Pull(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit target,
        AbilityDefinition ability,
        PullEffect pull,
        RollOutcome outcome,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        if (target.IsObject || target.Id == caster.Id)
        {
            yield break;
        }

        var cells = outcome == RollOutcome.Graze ? pull.GrazeCells : pull.Cells;
        foreach (var pending in reactions.OfferAnchor(
            caster, target, target.ForcedMovement(cells), events))
        {
            yield return pending;
        }

        if (reactions.AnchoredLast)
        {
            yield break;
        }

        var (dx, dy) = GridDirection.Snap(target.Position, caster.Position);
        var moved = Slide(state, target, dx, dy, cells, dice, events, toward: caster.Position);
        if (!moved.StoppedEarly || !target.IsAlive || state.Phase == BattlePhase.Ended)
        {
            yield break;
        }

        var damage = RollEvents.Damage(
            caster, target, RollPurpose.CollisionDamage, pull.CollisionDamage, outcome, [], 0, ability.DamageType,
            dice, state.Rules, events, doubleDice: HeavyCollision(state, target, moved.BlockedBy));
        foreach (var pending in Collide(state, reactions, caster, target, moved.BlockedBy, damage, events))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Slides <paramref name="unit"/> up to <paramref name="cells"/> along (dx, dy) (Push, slides, pulls): the
    /// distance after its conditions (Heavy, Buoyant, Pinned); it stops before anything in the way (stopped early: a
    /// collision). The first oiled or icy cell it enters adds <see cref="MagicRules.LubricationCells"/> to the distance
    /// (Lubrication, Rulebook §4.4; once per movement, none when <paramref name="lubricated"/> — the movement already slid
    /// — or for a unit that ignores ground states). With <paramref name="toward"/> (a pull, a Gravity Well) it also stops,
    /// without a collision, when the next step wouldn't bring it nearer that cell, at that cell, or before a unit standing
    /// on it. Records <see cref="UnitPushed"/> (also with zero cells moved), then the cells it entered soak or burn it.
    /// </summary>
    internal static UnitPushed Slide(
        BattleState state,
        Unit unit,
        int dx,
        int dy,
        int cells,
        IDiceRoller dice,
        List<IBattleEvent> events,
        GridPos? toward = null,
        bool lubricated = false)
    {
        cells = unit.ForcedMovement(cells);
        var path = new List<GridPos> { unit.Position };
        Unit? blocker = null;
        var blocked = false;
        var current = unit.Position;
        while (path.Count - 1 < cells)
        {
            var next = current.Offset(dx, dy);
            if (toward is { } goal && (current == goal
                || Octagonal.Distance(next, goal) >= Octagonal.Distance(current, goal)
                || (next == goal && state.UnitAt(next) is { } there && there.Id != unit.Id)))
            {
                break; // reached the point it is drawn to (or the unit on it): no collision
            }

            if (!GridDirection.CanStep(state.Map, current, dx, dy))
            {
                blocked = true;
                break;
            }

            if (state.UnitAt(next) is { } other && other.Id != unit.Id)
            {
                blocker = other;
                blocked = true;
                break;
            }

            current = next;
            path.Add(current);
            if (!lubricated && !unit.IgnoresGroundStates && IsSlick(state, current))
            {
                lubricated = true;
                cells += state.Rules.Magic.LubricationCells; // Lubrication (Rulebook §4.4): it slides on
            }
        }

        unit.Position = current;
        var pushed = new UnitPushed(unit.Id, path, blocked, blocker?.Id);
        events.Add(pushed);
        TerrainEffects.AfterSlide(state, unit, path, dice, events); // Wet from water, fire from burning cells
        return pushed;
    }

    /// <summary>
    /// Swing (Rulebook §10), after its roll landed (or on a willing target): unless the target is an object, Downed or
    /// Pinned, Anchor is offered; then it moves along <see cref="SpellMoves.SwingArc"/> to
    /// <see cref="SpellMoves.SwingLanding"/> for <paramref name="chosen"/> (a Graze or a Heavy target: a cell also adjacent
    /// to where it stood) — <see cref="UnitPushed"/>, and the landing cell soaks or burns it. Landing on oil or ice it then
    /// slides <see cref="MagicRules.LubricationCells"/> directly away from the caster; stopped early, it takes the
    /// collision dice + Might, split like Push.
    /// </summary>
    internal static IEnumerable<PendingReaction> Swing(
        BattleState state,
        Reactions reactions,
        Unit caster,
        Unit target,
        AbilityDefinition ability,
        SwingEffect swing,
        GridPos chosen,
        RollOutcome outcome,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        if (target.IsObject || target.Id == caster.Id || !target.IsAlive || target.ForcedMovement(2) == 0)
        {
            yield break; // Pinned (or Downed): it doesn't move
        }

        foreach (var pending in reactions.OfferAnchor(caster, target, 1, events))
        {
            yield return pending;
        }

        var heavy = target.HasCondition(state.Rules.Conditions.Heavy.Id);
        if (reactions.AnchoredLast || !target.IsAlive || state.Phase == BattlePhase.Ended
            || SpellMoves.SwingLanding(state, caster, target, chosen, outcome == RollOutcome.Graze || heavy) is not { } to)
        {
            yield break;
        }

        var from = target.Position;
        target.Position = to;
        events.Add(new UnitPushed(target.Id, SpellMoves.SwingArc(caster.Position, from, to), StoppedEarly: false, BlockedBy: null));
        TerrainEffects.AfterSlide(state, target, [from, to], dice, events);
        if (!target.IsAlive || state.Phase == BattlePhase.Ended || target.IgnoresGroundStates || !IsSlick(state, to))
        {
            yield break;
        }

        var (dx, dy) = GridDirection.Snap(caster.Position, to);
        var slid = Slide(state, target, dx, dy, state.Rules.Magic.LubricationCells, dice, events, lubricated: true);
        if (!slid.StoppedEarly || !target.IsAlive || state.Phase == BattlePhase.Ended)
        {
            yield break;
        }

        var damage = RollEvents.Damage(
            caster, target, RollPurpose.CollisionDamage, swing.CollisionDamage, outcome, [], 0, ability.DamageType,
            dice, state.Rules, events, doubleDice: HeavyCollision(state, target, slid.BlockedBy));
        foreach (var pending in Collide(state, reactions, caster, target, slid.BlockedBy, damage, events))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Launch (Rulebook §10): <paramref name="target"/> flies straight to <see cref="SpellMoves.LaunchLanding"/> in the
    /// direction of <paramref name="chosen"/> (<see cref="UnitPushed"/>); only the landing cell's ground state applies.
    /// Landing adjacent to a living enemy, it gains <see cref="LaunchEffect.ConditionId"/> (the caster's spell aimed at it).
    /// </summary>
    internal static void Launch(
        BattleState state, Unit caster, Unit target, LaunchEffect launch, GridPos chosen, IDiceRoller dice, List<IBattleEvent> events)
    {
        if (target.IsObject || !target.IsAlive || chosen == target.Position)
        {
            return;
        }

        var (dx, dy) = GridDirection.Snap(target.Position, chosen);
        var from = target.Position;
        var to = SpellMoves.LaunchLanding(state, target, dx, dy, launch.Cells);
        if (to == from)
        {
            return;
        }

        var steps = Octagonal.Distance(from, to);
        target.Position = to;
        events.Add(new UnitPushed(
            target.Id, Enumerable.Range(0, steps + 1).Select(i => from.Offset(dx * i, dy * i)).ToList(), false, null));
        TerrainEffects.AfterSlide(state, target, [from, to], dice, events);
        if (target.IsAlive && state.Phase != BattlePhase.Ended
            && state.Units.Any(u => u.IsAlive && !u.IsObject && u.Faction != target.Faction
                && Octagonal.Distance(u.Position, to) == 1))
        {
            StateOps.ApplyCondition(state, target, state.Rules.Conditions.Get(launch.ConditionId), caster, events, aimed: true);
        }
    }

    /// <summary>Whether forced movement slides on <paramref name="cell"/>: oil or ice (Lubrication, Rulebook §4.4).</summary>
    internal static bool IsSlick(Battle.IReadOnlyBattleState state, GridPos cell) =>
        state.Ground.Has(cell, GroundState.Oil) || state.Ground.Has(cell, GroundState.Ice);

    /// <summary>Whether a Heavy unit takes part in the collision (Rulebook §4.4): its dice are doubled before splitting.</summary>
    private static bool HeavyCollision(BattleState state, Unit moved, UnitId? blockedBy) =>
        ConditionRules.DoublesCollisionDice(moved.Conditions)
        || (blockedBy is { } other && ConditionRules.DoublesCollisionDice(state.GetUnit(other).Conditions));

    /// <summary>
    /// Applies one collision roll (already including the caster's Might): full to the target against an obstacle, half
    /// (rounded up) to it and to the unit it hit. A Braced unit absorbs some of its share (target, then the other unit).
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
