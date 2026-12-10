using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// One Orbit Lock link (Rulebook §11): <see cref="First"/> and <see cref="Second"/>, linked by <see cref="Caster"/>, draw
/// together <see cref="RoundCells"/> each round end for <see cref="RoundsLeft"/> more round ends; meeting deals
/// <see cref="Damage"/> + the caster's Might to each and gives them <see cref="Condition"/>.
/// </summary>
internal sealed record OrbitLink(
    UnitId First, UnitId Second, UnitId Caster, DiceExpression Damage, int RoundCells, string Condition, int RoundsLeft)
{
    public bool Holds(UnitId unit) => First == unit || Second == unit;
}

/// <summary>Orbit Lock's links (Rulebook §11), kept in <see cref="BattleState.Orbits"/>.</summary>
internal static class Orbit
{
    /// <summary>
    /// Links <paramref name="first"/> and <paramref name="second"/> (an older link of either ends first), marks both with
    /// Orbit Lock's condition, and draws them <see cref="OrbitLockEffect.CastCells"/> cells together — the units in
    /// <paramref name="held"/> (Anchored) don't move.
    /// </summary>
    internal static void Lock(
        BattleState state,
        Unit caster,
        Unit first,
        Unit second,
        OrbitLockEffect effect,
        IReadOnlySet<UnitId> held,
        IDiceRoller dice,
        List<IBattleEvent> events)
    {
        foreach (var old in state.Orbits.Where(l => l.Holds(first.Id) || l.Holds(second.Id)).ToList())
        {
            End(state, old, events);
        }

        var link = new OrbitLink(
            first.Id, second.Id, caster.Id, effect.Damage, effect.RoundCells, effect.Condition, effect.Rounds);
        state.Orbits.Add(link);
        foreach (var unit in new[] { first, second })
        {
            StateOps.ApplyCondition(state, unit, state.Rules.Conditions.OrbitLocked, caster, events);
        }

        events.Add(new OrbitLockChanged(first.Id, second.Id, Locked: true));
        Draw(state, link, effect.CastCells, held, dice, events);
    }

    /// <summary>
    /// The end of a round (Rulebook §5.4), after the Gravity Wells: each link draws its pair 1 cell together (no roll, no
    /// Anchor; Pinned holds a unit), then counts down — run out, it ends. A link whose unit left the fight ends.
    /// </summary>
    internal static void DrawLinks(BattleState state, IDiceRoller dice, List<IBattleEvent> events)
    {
        foreach (var link in state.Orbits.ToList())
        {
            if (state.Phase == BattlePhase.Ended)
            {
                return;
            }

            if (!state.Orbits.Contains(link))
            {
                continue;
            }

            if (!Linked(state, link, out _, out _))
            {
                End(state, link, events);
                continue;
            }

            Draw(state, link, link.RoundCells, new HashSet<UnitId>(), dice, events);
            var index = state.Orbits.IndexOf(link);
            if (index < 0)
            {
                continue; // they met
            }

            if (link.RoundsLeft <= 1)
            {
                End(state, link, events);
            }
            else
            {
                state.Orbits[index] = link with { RoundsLeft = link.RoundsLeft - 1 };
            }
        }
    }

    /// <summary>A combat ended (Rulebook §18): every link ends.</summary>
    internal static void Clear(BattleState state, List<IBattleEvent> events)
    {
        foreach (var link in state.Orbits.ToList())
        {
            End(state, link, events);
        }
    }

    /// <summary>
    /// Draws the pair together, a cell at a time — the first slides 1 toward the second, then the second toward the first
    /// — up to <paramref name="cells"/> each, stopping before anything in the way (no collision); when they stand
    /// within 1 of each other (at the start too) they meet (<see cref="Meet"/>).
    /// </summary>
    private static void Draw(
        BattleState state, OrbitLink link, int cells, IReadOnlySet<UnitId> held, IDiceRoller dice,
        List<IBattleEvent> events)
    {
        for (var step = 0; step <= cells; step++)
        {
            if (state.Phase == BattlePhase.Ended || !Linked(state, link, out var first, out var second))
            {
                return;
            }

            if (Octagonal.Distance(first.Position, second.Position) <= 1)
            {
                Meet(state, link, first, second, dice, events);
                return;
            }

            if (step == cells)
            {
                return;
            }

            foreach (var (mover, partner) in new[] { (first, second), (second, first) })
            {
                if (held.Contains(mover.Id) || !mover.IsAlive || !partner.IsAlive || state.Phase == BattlePhase.Ended
                    || Octagonal.Distance(mover.Position, partner.Position) <= 1)
                {
                    continue;
                }

                var (dx, dy) = GridDirection.Snap(mover.Position, partner.Position);
                PushResolver.Slide(state, mover, dx, dy, 1, dice, events, toward: partner.Position);
            }
        }
    }

    /// <summary>
    /// They met: one roll of the link's damage + the caster's Might, Physical, to each; each still standing gains the
    /// link's condition (Pinned); the link ends; defeats resolve.
    /// </summary>
    private static void Meet(
        BattleState state, OrbitLink link, Unit first, Unit second, IDiceRoller dice, List<IBattleEvent> events)
    {
        End(state, link, events);
        var caster = state.FindUnit(link.Caster) ?? first;
        var shared = new SharedRolls();
        foreach (var unit in new[] { first, second })
        {
            var dealt = RollEvents.Damage(
                caster, unit, RollPurpose.Damage, link.Damage, RollOutcome.Hit, [], 0, DamageType.Physical, dice,
                state.Rules, events, shared);
            StateOps.Damage(unit, dealt, DamageType.Physical, events);
        }

        var pinned = state.Rules.Conditions.Get(link.Condition);
        foreach (var unit in new[] { first, second }.Where(u => u.IsAlive))
        {
            StateOps.ApplyCondition(state, unit, pinned, caster, events);
        }

        StateOps.ResolveDefeats(state, [first, second], events);
    }

    /// <summary>Ends <paramref name="link"/>: both lose Orbit Lock's condition; <see cref="OrbitLockChanged"/>.</summary>
    private static void End(BattleState state, OrbitLink link, List<IBattleEvent> events)
    {
        if (!state.Orbits.Remove(link))
        {
            return;
        }

        var locked = state.Rules.Conditions.OrbitLocked;
        foreach (var id in new[] { link.First, link.Second })
        {
            if (state.FindUnit(id) is { } unit && unit.HasCondition(locked.Id))
            {
                unit.RemoveCondition(locked.Id);
                events.Add(new ConditionRemoved(unit.Id, locked.Id, locked.Name));
            }
        }

        events.Add(new OrbitLockChanged(link.First, link.Second, Locked: false));
    }

    private static bool Linked(BattleState state, OrbitLink link, out Unit first, out Unit second)
    {
        first = state.GetUnit(link.First);
        second = state.GetUnit(link.Second);
        return first.IsAlive && second.IsAlive && first.IsPresent && second.IsPresent;
    }
}
