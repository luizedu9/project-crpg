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
/// components Synthesize and Fixation gain, Chain Reaction's spread, Venom Coating's weapon and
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
    /// Synthesize, Fixation (Rulebook §16, §17): <paramref name="caster"/> gains <paramref name="amount"/> of
    /// <paramref name="component"/>, up to its maximum (<c>ResourceChanged</c>, cause <c>Gain</c>).
    /// </summary>
    internal static void Gain(Unit caster, PoolKind component, int amount, List<IBattleEvent> events)
    {
        if (caster.HasPool(component) && amount > 0)
        {
            StateOps.ChangePool(caster, component, amount, Magic.ResourceChangeCause.Gain, events);
        }
    }

    /// <summary>The three components, in the order Synthesize numbers them (Rulebook §9.8).</summary>
    private static readonly PoolKind[] Components = [PoolKind.Catalyst, PoolKind.Solvent, PoolKind.Precipitate];

    /// <summary>Whether <paramref name="caster"/> can gain any component now: one of them isn't full (Synthesize).</summary>
    internal static bool CanGainAny(Unit caster) => Components.Any(c => CanGain(caster, c));

    /// <summary>How many components <paramref name="caster"/> lacks in all, over the three pools it has.</summary>
    internal static int Missing(Unit caster) =>
        Components.Where(caster.HasPool).Sum(c => caster.Pool(c).Max - caster.Pool(c).Value);

    /// <summary>
    /// Synthesize (Rulebook §16): <paramref name="amount"/> times, one die picks one of the components that aren't full
    /// (Catalyst, Solvent, Precipitate in that order; a full one is skipped) and the caster gains 1 of it. Stops early
    /// once all three are full.
    /// </summary>
    internal static void Synthesize(Unit caster, int amount, IDiceRoller dice, List<IBattleEvent> events)
    {
        for (var i = 0; i < amount; i++)
        {
            var open = Components.Where(c => CanGain(caster, c)).ToList();
            if (open.Count == 0)
            {
                return;
            }

            var pick = open.Count == 1 ? open[0] : open[dice.Roll(open.Count) - 1];
            Gain(caster, pick, 1, events);
        }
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
