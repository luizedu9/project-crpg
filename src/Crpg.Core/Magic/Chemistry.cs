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
/// Chemistry on the board and on units (Rulebook §17): oil and smoke laid by spells, drying, Refine's Reagents, Venom
/// Coating's weapon and Poisoned's turn-start damage.
/// </summary>
internal static class Chemistry
{
    /// <summary>
    /// Oil Slick: every walkable cell of <paramref name="cells"/> (no wall, no object) becomes oiled
    /// (<c>GroundChanged(Oil, Oiled)</c>); the ones already burning catch fire at once, spreading through connected oil.
    /// </summary>
    internal static void Oil(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        var oiled = Sorted(cells.Where(c => state.Map.Contains(c) && state.Map.IsWalkable(c))
            .Where(c => state.Ground.Add(c, GroundState.Oil)));
        if (oiled.Count == 0)
        {
            return;
        }

        events.Add(new GroundChanged(GroundState.Oil, oiled, [], GroundChangeCause.Oiled));
        TerrainEffects.Ignite(state, oiled.Where(c => state.Ground.Has(c, GroundState.Burning)), events);
    }

    /// <summary>Quicklime: the water on <paramref name="cells"/> dries without steam (<c>GroundChanged(Water, Dried)</c>).</summary>
    internal static void Dry(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        var dried = Sorted(cells.Where(state.RemoveWater));
        if (dried.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Water, [], dried, GroundChangeCause.Dried));
        }
    }

    /// <summary>
    /// Refine: <see cref="RefineEffect.Count"/> times, <c>1d</c>(table size) picks a Reagent (<c>DiceRolled(ReagentRoll)</c>)
    /// that goes into <paramref name="caster"/>'s bag (<see cref="ReagentGained"/>).
    /// </summary>
    internal static void Refine(
        Unit caster, RefineEffect refine, IDiceRoller dice, List<IBattleEvent> events)
    {
        var die = new DiceExpression(1, refine.Table.Count);
        for (var i = 0; i < refine.Count; i++)
        {
            var item = refine.Table[RollEvents.Roll(caster.Id, RollPurpose.ReagentRoll, die, dice, events) - 1];
            var total = caster.Inventory.Add(item);
            events.Add(new ReagentGained(caster.Id, item.Id, item.Name, total));
        }
    }

    /// <summary>
    /// Venom Coating: <paramref name="attacker"/> makes a basic attack (weapon, unarmed, natural or opportunity; not a
    /// spell) — every condition of its with a <see cref="WeaponPoison"/> is used up now, whatever the roll
    /// (<see cref="ConditionRemoved"/>). Returns the conditions the attack gives on a Hit.
    /// </summary>
    internal static IReadOnlyList<string> CoatWeapon(Unit attacker, AbilityDefinition ability, List<IBattleEvent> events)
    {
        if (!ability.IsAttack)
        {
            return [];
        }

        var given = new List<string>();
        foreach (var coating in attacker.Conditions
                     .Where(c => c.Definition.Effects.Any(e => e is WeaponPoison)).ToList())
        {
            attacker.RemoveCondition(coating.Definition.Id);
            events.Add(new ConditionRemoved(attacker.Id, coating.Definition.Id, coating.Definition.Name));
            given.AddRange(coating.Definition.Effects.OfType<WeaponPoison>().Select(p => p.ConditionId));
        }

        return given;
    }

    /// <summary>
    /// Start of <paramref name="unit"/>'s turn (Rulebook §5.3, first): every <see cref="StartOfTurnDamage"/> it holds
    /// (Poisoned) deals its dice, no roll to hit, no Might; defeats resolved.
    /// </summary>
    internal static void StartOfTurn(BattleState state, Unit unit, IDiceRoller dice, List<IBattleEvent> events)
    {
        foreach (var hurt in unit.Conditions.SelectMany(c => c.Definition.Effects.OfType<StartOfTurnDamage>()).ToList())
        {
            if (!unit.IsPresent || state.Phase == BattlePhase.Ended)
            {
                return;
            }

            var damage = RollEvents.Roll(unit.Id, RollPurpose.PoisonDamage, hurt.Damage, dice, events, hurt.Type);
            StateOps.Damage(unit, damage, hurt.Type, events);
            StateOps.ResolveDefeats(state, [unit], events);
        }
    }

    private static List<GridPos> Sorted(IEnumerable<GridPos> cells) =>
        cells.Distinct().OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
}
