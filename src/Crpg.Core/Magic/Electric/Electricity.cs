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
/// Electric on the board (Rulebook §4.9, §5.4, §14): Electrify's electrified cells and Ball Lightning's orbs.
/// </summary>
internal static class Electricity
{
    /// <summary>
    /// Electrify: the <paramref name="area"/>'s cells, and every wet cell connected (8 directions) to a wet one among them,
    /// become electrified for <see cref="TerrainRules.ElectrifiedRounds"/> round ends as one new field
    /// (<see cref="BattleState.ElectricFields"/>; a cell already electrified joins it); <see cref="AreaEffectChanged"/>.
    /// Units already there aren't shocked until they start a turn there.
    /// </summary>
    internal static void Electrify(
        BattleState state, IReadOnlyList<GridPos> area, ElectrifyEffect effect, List<IBattleEvent> events)
    {
        var cells = new HashSet<GridPos>(area.Where(state.Map.Contains));
        var frontier = new Queue<GridPos>(cells.Where(state.IsWet));
        while (frontier.Count > 0)
        {
            foreach (var next in TerrainEffects.Neighbours(frontier.Dequeue()))
            {
                if (state.Map.Contains(next) && state.IsWet(next) && cells.Add(next))
                {
                    frontier.Enqueue(next);
                }
            }
        }

        var field = state.NextField++;
        var rounds = TerrainEffects.RoundsFor(state, AreaEffect.Electrified);
        var added = new List<GridPos>();
        foreach (var cell in cells.OrderBy(c => c.Y).ThenBy(c => c.X))
        {
            if (state.AreaEffects.Add(cell, AreaEffect.Electrified, rounds))
            {
                added.Add(cell);
            }

            state.ElectricFields[cell] = (field, effect.Damage);
        }

        if (added.Count > 0)
        {
            events.Add(new AreaEffectChanged(AreaEffect.Electrified, added, []));
        }
    }

    /// <summary>
    /// Whether <paramref name="cell"/> shocks <paramref name="unit"/> when it enters or starts its turn there: electrified,
    /// by a field that hasn't shocked it yet; never an object or a unit off the ground (Levitated).
    /// </summary>
    internal static bool Shocks(BattleState state, Unit unit, GridPos cell) =>
        !unit.IsObject && !unit.IgnoresGroundStates && state.AreaEffects.Has(cell, AreaEffect.Electrified)
        && state.ElectricFields.TryGetValue(cell, out var field) && !state.FieldShocks.Contains((field.Field, unit.Id));

    /// <summary>
    /// The electrified <paramref name="cell"/> shocks <paramref name="unit"/> (Rulebook §14): its field's damage as Electric
    /// (no roll to hit, no Might), then Charged; that field never shocks it again. Defeats resolved.
    /// </summary>
    internal static void Shock(BattleState state, Unit unit, GridPos cell, IDiceRoller dice, List<IBattleEvent> events)
    {
        var field = state.ElectricFields[cell];
        state.FieldShocks.Add((field.Field, unit.Id));
        var damage = RollEvents.Roll(unit.Id, RollPurpose.ShockDamage, field.Damage, dice, events, DamageType.Electric);
        StateOps.Damage(unit, damage, DamageType.Electric, events);
        if (unit.IsAlive && state.Phase != BattlePhase.Ended)
        {
            StateOps.ApplyCondition(state, unit, state.Rules.Conditions.Charged, null, events);
        }

        StateOps.ResolveDefeats(state, [unit], events);
    }

    /// <summary>Forgets the fields of cells no longer electrified (after aging or clearing).</summary>
    internal static void Forget(BattleState state)
    {
        foreach (var cell in state.ElectricFields.Keys.Where(c => !state.AreaEffects.Has(c, AreaEffect.Electrified)).ToList())
        {
            state.ElectricFields.Remove(cell);
        }

        foreach (var cell in state.Orbs.Keys.Where(c => !state.AreaEffects.Has(c, AreaEffect.BallLightning)).ToList())
        {
            state.Orbs.Remove(cell);
        }

        if (state.ElectricFields.Count == 0)
        {
            state.FieldShocks.Clear();
        }
    }

    /// <summary>
    /// Ball Lightning: an orb of <paramref name="caster"/>'s <paramref name="spell"/> on <paramref name="cell"/> for
    /// <see cref="BallLightningEffect.Strikes"/> round ends (<see cref="BattleState.Orbs"/>; <see cref="AreaEffectChanged"/>).
    /// </summary>
    internal static void CreateOrb(
        BattleState state, Unit caster, AbilityDefinition spell, GridPos cell, BallLightningEffect orb,
        List<IBattleEvent> events)
    {
        state.AreaEffects.Add(cell, AreaEffect.BallLightning, orb.Strikes);
        state.Orbs[cell] = (caster.Id, spell.Id);
        events.Add(new AreaEffectChanged(AreaEffect.BallLightning, [cell], []));
    }

    /// <summary>
    /// The end of a round (Rulebook §5.4), before anything ages: each orb, row by row, strikes every target
    /// (<see cref="OrbTargets"/>) at once — one <see cref="OrbStruck"/> naming them all, then, like an area (Rulebook §4.7),
    /// one attack d20 judged against each Defense with its caster's attack bonus (no reactions at a round's end), every
    /// roll first, then one damage roll: on a Hit or Graze the damage + its caster's Might as Electric. A Hit grounds a Charged target; the grounding heats
    /// resolve after the orb's last target. An orb whose caster is gone, or with no target, does nothing this round.
    /// </summary>
    internal static void StrikeOrbs(BattleState state, IDiceRoller dice, List<IBattleEvent> events)
    {
        foreach (var (cell, orb) in state.Orbs.OrderBy(o => o.Key.Y).ThenBy(o => o.Key.X).ToList())
        {
            if (state.Phase == BattlePhase.Ended)
            {
                return;
            }

            if (state.FindUnit(orb.Caster) is not { } caster || caster.FindAbility(orb.Spell) is not { } ability
                || ability.Spell?.Effects.OfType<BallLightningEffect>().FirstOrDefault() is not { } ball)
            {
                continue;
            }

            var targets = OrbTargets(state, caster, ability.Spell, cell, ball.Radius);
            var stored = targets.Count > 0 ? Capacitor.Held(caster) : null; // spent by this strike (Rulebook §14)
            IReadOnlyList<DiceExpression> extra = stored is { } charge ? [charge] : [];
            var shared = new SharedRolls(); // one attack d20 and one damage roll for the orb's strike (Rulebook §4.7)
            var grounded = new List<Unit>();
            var charged = state.Rules.Conditions.Charged;
            if (targets.Count > 0)
            {
                events.Add(new OrbStruck(caster.Id, cell, targets.Select(t => t.Id).ToList()));
            }

            var landed = new List<(Unit Target, AttackRoll Roll)>();
            foreach (var target in targets)
            {
                var bonus = caster.AttackBonusFor(ability) + ConditionRules.AttackRollBonus(caster.Conditions)
                    + ConditionRules.IncomingAttackBonus(target.Conditions, ability.Delivery);
                var armor = target.CurrentDefense();
                var roll = RollEvents.Attack(caster, target, bonus, armor, dice, state.Rules, events, shared);
                if (ConditionRules.DowngradesAttack(caster.Conditions, physicalDamage: false))
                {
                    roll = roll.Downgraded();
                }

                events.Add(new AttackRolled(
                    caster.Id, target.Id, roll.NaturalRoll, roll.Total, armor, roll.Outcome, ability.Delivery));
                if (roll.Landed)
                {
                    landed.Add((target, roll));
                }
            }

            foreach (var (target, roll) in landed)
            {
                if (state.Phase == BattlePhase.Ended || !caster.IsAlive)
                {
                    break;
                }

                var damage = RollEvents.Damage(
                    caster, target, RollPurpose.Damage, ball.Damage, roll.Outcome, extra, 0, DamageType.Electric,
                    dice, state.Rules, events, shared);
                StateOps.Damage(target, damage, DamageType.Electric, events);
                if (roll.Outcome != RollOutcome.Graze && target.IsAlive && target.HasCondition(charged.Id))
                {
                    target.RemoveCondition(charged.Id); // grounded (Rulebook §9.7)
                    events.Add(new ConditionRemoved(target.Id, charged.Id, charged.Name));
                    grounded.Add(target);
                }
            }

            if (stored is not null)
            {
                Capacitor.Discharge(state, caster, events);
            }

            if (grounded.Count > 0 && state.Phase != BattlePhase.Ended)
            {
                SpellExecutor.HeatGrounded(state, caster, grounded, dice, events);
            }

            StateOps.ResolveDefeats(state, targets, events);
        }
    }

    /// <summary>
    /// The units an orb on <paramref name="cell"/> strikes (Rulebook §14): every living enemy of <paramref name="caster"/>
    /// (no object) within <paramref name="radius"/> that the lightning conducts through (Charged, Wet),
    /// nearest first; ties in placement order. Empty when there is none.
    /// </summary>
    internal static IReadOnlyList<Unit> OrbTargets(
        IReadOnlyBattleState state, Unit caster, SpellDefinition spell, GridPos cell, int radius) =>
        state.Units
            .Select((unit, order) => (unit, order))
            .Where(c => c.unit.IsAlive && !c.unit.IsObject && c.unit.Faction != caster.Faction
                && Lightning.Conducts(spell, c.unit) && Octagonal.Distance(cell, c.unit.Position) <= radius)
            .OrderBy(c => Octagonal.Distance(cell, c.unit.Position))
            .ThenBy(c => c.order)
            .Select(c => c.unit)
            .ToList();
}
