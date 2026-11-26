using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Small state changes shared by weapon attacks and spells, each recording its event.</summary>
internal static class StateOps
{
    /// <summary>Adds <paramref name="delta"/> to a pool (clamped); records <see cref="ResourceChanged"/> only if it changed.</summary>
    internal static void ChangePool(
        Unit unit, PoolKind pool, int delta, ResourceChangeCause cause, List<IBattleEvent> events)
    {
        var before = unit.Pool(pool);
        SetPool(unit, pool, before.Add(delta), cause, events);
    }

    /// <summary>
    /// Kinetic gained by play (steps, hits, Absorb Impact; cause <c>Gain</c>). A unit whose kinetic reaches its maximum
    /// with it becomes Charged (<see cref="MagicRules.ChargeAtFullKinetic"/>, Rulebook §3.2), with no Intellect bonus.
    /// </summary>
    internal static void GainKinetic(BattleState state, Unit unit, int delta, List<IBattleEvent> events)
    {
        var before = unit.Kinetic.Value;
        ChangePool(unit, PoolKind.Kinetic, delta, ResourceChangeCause.Gain, events);
        if (state.Rules.Magic.ChargeAtFullKinetic && !unit.IsObject && before < unit.Kinetic.Max
            && unit.Kinetic.Value == unit.Kinetic.Max)
        {
            ApplyCondition(state, unit, state.Rules.Conditions.Charged, 0, events);
        }
    }

    /// <summary>Sets a pool (clamped); records <see cref="ResourceChanged"/> only if it changed.</summary>
    internal static void SetPool(
        Unit unit, PoolKind pool, ResourcePool after, ResourceChangeCause cause, List<IBattleEvent> events)
    {
        var before = unit.Pool(pool).Value;
        unit.SetPool(pool, after);
        if (after.Value != before)
        {
            events.Add(new ResourceChanged(unit.Id, pool, before, after.Value, cause));
        }
    }

    /// <summary>
    /// Gives <paramref name="unit"/> a fresh <paramref name="condition"/> (refreshing one it already has) and records
    /// <see cref="ConditionApplied"/>; <paramref name="extraTurns"/> is the causer's Intellect bonus. Applied during the
    /// unit's own turn, that turn does not count toward the duration.
    /// </summary>
    internal static void ApplyCondition(
        BattleState state, Unit unit, ConditionDefinition condition, int extraTurns, List<IBattleEvent> events)
    {
        var turns = condition.DurationTurns + extraTurns;
        unit.SetCondition(new ActiveCondition(condition, turns, state.ActiveUnit == unit.Id));
        events.Add(new ConditionApplied(unit.Id, condition.Id, condition.Name, turns));
    }

    /// <summary>End of <paramref name="unit"/>'s own turn: counts its conditions down and removes expired ones.</summary>
    internal static void TickConditions(Unit unit, List<IBattleEvent> events)
    {
        foreach (var condition in unit.Conditions.ToList())
        {
            if (condition.AppliedThisTurn)
            {
                unit.SetCondition(condition with { AppliedThisTurn = false });
            }
            else if (condition.TurnsLeft > 1)
            {
                unit.SetCondition(condition with { TurnsLeft = condition.TurnsLeft - 1 });
            }
            else
            {
                unit.RemoveCondition(condition.Definition.Id);
                events.Add(new ConditionRemoved(unit.Id, condition.Definition.Id, condition.Definition.Name));
            }
        }
    }

    /// <summary>Removes HP (floor 0) and records <see cref="DamageDealt"/>; defeat is announced by <see cref="ResolveDefeats"/>.</summary>
    internal static void Damage(Unit unit, int amount, DamageType type, List<IBattleEvent> events)
    {
        // Resistance / Weakness (Rulebook §2.3): after the outcome and conditions, never below 0
        amount = Math.Max(0, amount - unit.Definition.Resistances.GetValueOrDefault(type));
        unit.Hp = Math.Max(0, unit.Hp - amount);
        events.Add(new DamageDealt(unit.Id, amount, type, unit.Hp));
    }

    /// <summary>
    /// Announces <see cref="UnitDefeated"/> for each of <paramref name="units"/> that is at 0 HP and not yet defeated
    /// (its turn resources are cleared), then ends the battle if one faction remains.
    /// </summary>
    internal static void ResolveDefeats(BattleState state, IEnumerable<Unit> units, List<IBattleEvent> events)
    {
        var any = false;
        foreach (var unit in units.Distinct())
        {
            if (unit.IsAlive || events.OfType<UnitDefeated>().Any(d => d.Unit == unit.Id))
            {
                continue;
            }

            unit.Resources = TurnResources.None;
            events.Add(new UnitDefeated(unit.Id));
            any = true;
        }

        if (any)
        {
            CheckVictory(state, events);
        }
    }

    /// <summary>Ends the battle when only one faction has living units (objects don't count).</summary>
    internal static void CheckVictory(BattleState state, List<IBattleEvent> events)
    {
        if (state.Phase == BattlePhase.Ended)
        {
            return;
        }

        var standing = state.Units.Where(u => u.IsAlive && !u.IsObject).Select(u => u.Faction).Distinct().ToList();
        if (standing.Count != 1)
        {
            return;
        }

        state.Phase = BattlePhase.Ended;
        state.Winner = standing[0];
        events.Add(new BattleEnded(standing[0]));
    }
}
