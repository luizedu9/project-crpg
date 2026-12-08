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
/// Chemistry on the board and on units (Rulebook §9.8, §16): oil and Toxic Clouds laid by spells, drying, the
/// components the refill spells gain (Refine, Crystallize, Distill), Chain Reaction's spread, Venom Coating's weapon and
/// Poisoned's turn-start damage.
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
    /// Whether <paramref name="caster"/> can gain any <paramref name="component"/> now: it
    /// has the pools and that one isn't full (Rulebook §9.8).
    /// </summary>
    internal static bool CanGain(Unit caster, PoolKind component) =>
        caster.HasPool(component) && caster.Pool(component).Value < caster.Pool(component).Max;

    /// <summary>
    /// Refine, Crystallize, Distill (Rulebook §16): <paramref name="caster"/> gains <paramref name="amount"/> of
    /// <paramref name="component"/>, up to its maximum (<c>ResourceChanged</c>, cause <c>Gain</c>).
    /// </summary>
    internal static void Gain(Unit caster, PoolKind component, int amount, List<IBattleEvent> events)
    {
        if (caster.HasPool(component) && amount > 0)
        {
            StateOps.ChangePool(caster, component, amount, Magic.ResourceChangeCause.Gain, events);
        }
    }

    /// <summary>What Distill draws its Solvent from (Rulebook §16).</summary>
    internal enum DistillSource
    {
        /// <summary>Nothing there: the cast is refused.</summary>
        None,

        /// <summary>A Poisoned unit on an adjacent cell: its Poisoned ends.</summary>
        Poisoned,

        /// <summary>The Toxic Cloud on the caster's own cell: the connected cloud disperses.</summary>
        Cloud,

        /// <summary>An adjacent wet cell: it dries.</summary>
        Water,
    }

    /// <summary>
    /// What Distill aimed at <paramref name="cell"/> would draw from, in priority order: a Poisoned unit (not the caster)
    /// on an adjacent cell, the Toxic Cloud on the caster's own cell, an adjacent wet cell.
    /// </summary>
    internal static DistillSource Source(IReadOnlyBattleState state, Unit caster, GridPos cell)
    {
        var distance = Octagonal.Distance(caster.Position, cell);
        if (distance == 1 && state.UnitAt(cell) is { IsAlive: true, IsObject: false } poisoned
            && poisoned.HasCondition(state.Rules.Conditions.Poisoned.Id))
        {
            return DistillSource.Poisoned;
        }

        if (distance == 0 && state.AreaEffects.Has(cell, AreaEffect.ToxicCloud))
        {
            return DistillSource.Cloud;
        }

        return distance == 1 && state.IsWet(cell) ? DistillSource.Water : DistillSource.None;
    }

    /// <summary>
    /// Distill (Rulebook §16): takes its source at <paramref name="cell"/> (<see cref="Source"/>) — Poisoned ends, the
    /// Toxic Cloud the caster stands in disperses (every cloud cell connected to it in the 8 directions;
    /// <see cref="AreaEffectChanged"/>), or the wet cell dries without steam — then the caster gains the Solvent.
    /// </summary>
    internal static void Distill(
        BattleState state, Unit caster, GridPos cell, DistillEffect distill, List<IBattleEvent> events)
    {
        switch (Source(state, caster, cell))
        {
            case DistillSource.Poisoned:
                var unit = state.UnitAt(cell)!;
                var poisoned = state.Rules.Conditions.Poisoned;
                unit.RemoveCondition(poisoned.Id);
                events.Add(new ConditionRemoved(unit.Id, poisoned.Id, poisoned.Name));
                break;
            case DistillSource.Cloud:
                Disperse(state, cell, events);
                break;
            case DistillSource.Water:
                Dry(state, [cell], events);
                break;
            default:
                return;
        }

        Gain(caster, PoolKind.Solvent, distill.Amount, events);
    }

    /// <summary>The Toxic Cloud on <paramref name="cell"/> and every cloud cell connected to it (8 directions) clear.</summary>
    internal static void Disperse(BattleState state, GridPos cell, List<IBattleEvent> events)
    {
        var cloud = new HashSet<GridPos> { cell };
        var open = new Queue<GridPos>([cell]);
        while (open.Count > 0)
        {
            foreach (var next in TerrainEffects.Neighbours(open.Dequeue())
                         .Where(c => state.AreaEffects.Has(c, AreaEffect.ToxicCloud) && cloud.Add(c)))
            {
                open.Enqueue(next);
            }
        }

        var cleared = Sorted(cloud.Where(c => state.AreaEffects.Remove(c, AreaEffect.ToxicCloud)));
        if (cleared.Count > 0)
        {
            events.Add(new AreaEffectChanged(AreaEffect.ToxicCloud, [], cleared));
        }
    }

    /// <summary>
    /// Quicklime after its rolls (Rulebook §16): every wet cell of <paramref name="cells"/> dries without steam and the
    /// oil on them ignites (spreading through connected oil).
    /// </summary>
    internal static void Slake(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        Dry(state, cells.Where(state.IsWet).ToList(), events);
        TerrainEffects.Ignite(state, cells.Where(c => state.Ground.Has(c, GroundState.Oil)), events);
    }

    /// <summary>
    /// Chain Reaction (Rulebook §16): the chemical conditions (Poisoned, Corroded…) that any of <paramref name="enemies"/>
    /// holds before the cast, in catalog order.
    /// </summary>
    internal static IReadOnlyList<string> ChemicalStates(IReadOnlyBattleState state, IEnumerable<Unit> enemies)
    {
        var held = enemies.SelectMany(u => u.Conditions).Select(c => c.Definition.Id).ToHashSet();
        return state.Rules.Conditions.All.Where(c => c.Chemical && held.Contains(c.Id)).Select(c => c.Id).ToList();
    }

    /// <summary>
    /// Venom Coating: <paramref name="attacker"/> makes a basic attack (weapon, unarmed, natural or opportunity; not a
    /// spell) — every condition of its with a <see cref="WeaponCondition"/> is used up now, whatever the roll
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
                     .Where(c => c.Definition.Effects.Any(e => e is WeaponCondition)).ToList())
        {
            attacker.RemoveCondition(coating.Definition.Id);
            events.Add(new ConditionRemoved(attacker.Id, coating.Definition.Id, coating.Definition.Name));
            given.AddRange(coating.Definition.Effects.OfType<WeaponCondition>().Select(p => p.ConditionId));
        }

        return given;
    }

    /// <summary>
    /// End of <paramref name="unit"/>'s turn, before its conditions count down (Rulebook §7): an Unstable
    /// (<see cref="DelayedBlast"/>) whose last turn this is goes off — it ends, the bearer takes the blast's dice + the
    /// giver's Might (<see cref="ActiveCondition.SourceMight"/>), then each other unit within the radius takes the splash
    /// (no roll, no Might), row by row; defeats resolved.
    /// </summary>
    internal static void GoOff(BattleState state, Unit unit, IDiceRoller dice, List<IBattleEvent> events)
    {
        foreach (var held in unit.Conditions.ToList())
        {
            if (held.Definition.Effects.OfType<DelayedBlast>().FirstOrDefault() is not { } blast
                || held.AppliedThisTurn || held.TurnsLeft > 1 || state.Phase != BattlePhase.InProgress)
            {
                continue;
            }

            unit.RemoveCondition(held.Definition.Id);
            events.Add(new ConditionRemoved(unit.Id, held.Definition.Id, held.Definition.Name));
            var hurt = new List<Unit> { unit };
            var damage = RollEvents.Roll(unit.Id, RollPurpose.Damage, blast.Damage, dice, events, blast.Type)
                + held.SourceMight;
            StateOps.Damage(unit, Math.Max(1, damage), blast.Type, events);
            foreach (var near in state.Units
                         .Where(u => u.Id != unit.Id && u.IsOnBoard
                             && u.Cells.Any(c => Octagonal.Distance(c, unit.Position) <= blast.Radius))
                         .OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X).ToList())
            {
                var splash = RollEvents.Roll(unit.Id, RollPurpose.Damage, blast.Splash, dice, events, blast.Type);
                StateOps.Damage(near, splash, blast.Type, events);
                hurt.Add(near);
            }

            StateOps.ResolveDefeats(state, hurt, events);
        }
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
