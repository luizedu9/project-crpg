using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Auras (Magnetic Aura, Rulebook §14): a holder's <see cref="ChargeAura"/> gives its condition to the holder (when the aura
/// starts and at the start of each of its turns) and to every other living
/// unit (never an object) within its radius — when the aura starts, at the start of that unit's turn, and after
/// a voluntary walk that passes within reach (the walker, or the units the holder walked past). It counts the bearer's
/// own turns (Rulebook §7).
/// </summary>
internal static class ChargeField
{
    /// <summary>The aura just started on <paramref name="holder"/>: charges the holder and every unit in its reach now.</summary>
    internal static void Pulse(BattleState state, Unit holder, List<IBattleEvent> events)
    {
        foreach (var aura in ConditionRules.Auras(holder.Conditions).ToList())
        {
            Charge(state, holder, holder, aura, events);
            foreach (var unit in Affected(state, holder).Where(u => Within(u.Position, holder.Position, aura)).ToList())
            {
                Charge(state, holder, unit, aura, events);
            }
        }
    }

    /// <summary>Start of <paramref name="unit"/>'s turn: its own aura, and every aura that reaches it, charges it.</summary>
    internal static void StartOfTurn(BattleState state, Unit unit, List<IBattleEvent> events)
    {
        if (unit.IsObject)
        {
            return;
        }

        foreach (var aura in ConditionRules.Auras(unit.Conditions).ToList())
        {
            Charge(state, unit, unit, aura, events);
        }

        foreach (var (holder, aura) in Holders(state, unit))
        {
            if (Within(unit.Position, holder.Position, aura))
            {
                Charge(state, holder, unit, aura, events);
            }
        }
    }

    /// <summary>
    /// After <paramref name="mover"/> walked along <paramref name="cells"/> (start cell first): each aura it passed within
    /// reach of charges it once; an aura it holds charges once every unit within reach of a cell it passed.
    /// </summary>
    internal static void AfterWalk(
        BattleState state, Unit mover, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        if (mover.IsObject || cells.Count < 2)
        {
            return;
        }

        var passed = cells.Skip(1).ToList();
        foreach (var (holder, aura) in Holders(state, mover))
        {
            if (mover.IsAlive && passed.Any(c => Within(c, holder.Position, aura)))
            {
                Charge(state, holder, mover, aura, events);
            }
        }

        foreach (var aura in ConditionRules.Auras(mover.Conditions).ToList())
        {
            foreach (var unit in Affected(state, mover).Where(u => passed.Any(c => Within(u.Position, c, aura))).ToList())
            {
                Charge(state, mover, unit, aura, events);
            }
        }
    }

    private static IEnumerable<(Unit Holder, ChargeAura Aura)> Holders(BattleState state, Unit unit) =>
        state.Units
            .Where(h => h.IsAlive && !h.IsObject && h.Id != unit.Id)
            .SelectMany(h => ConditionRules.Auras(h.Conditions).Select(a => (h, a)))
            .ToList();

    private static IEnumerable<Unit> Affected(BattleState state, Unit holder) =>
        state.Units.Where(u => u.IsAlive && !u.IsObject && u.Id != holder.Id);

    private static bool Within(GridPos cell, GridPos center, ChargeAura aura) =>
        Octagonal.Distance(cell, center) <= aura.Radius;

    private static void Charge(BattleState state, Unit holder, Unit unit, ChargeAura aura, List<IBattleEvent> events) =>
        StateOps.ApplyCondition(
            state, unit, state.Rules.Conditions.Get(aura.ConditionId), holder, events);
}
