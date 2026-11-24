using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>The to-hit result of an attack after its reactions, and the dice they add to its damage.</summary>
internal sealed class AttackResult
{
    /// <summary>The roll as it stands after Accelerate Shot and Deflect.</summary>
    internal AttackRoll Roll { get; set; } = new(0, 0, false, false);

    /// <summary>Bonus damage dice from reactions (Accelerate Shot's <c>1d4</c>).</summary>
    internal List<DiceExpression> ExtraDice { get; } = [];

    /// <summary>Heat the shot carries to the target on a hit (Heat Arrows), with the unit that caused it.</summary>
    internal List<(Unit Causer, int Delta)> OnHitThermal { get; } = [];

    /// <summary>Conditions the shot gives the target on a hit (Charged Shot), with the unit that caused them.</summary>
    internal List<(Unit Causer, string ConditionId)> OnHitConditions { get; } = [];
}

/// <summary>
/// Reactions (spec §3.9, MAGIC_SPEC §7.13): offers them at their triggers and applies the ones taken. Every method that may
/// offer one is an iterator: it yields a <see cref="PendingReaction"/> when the battle must wait for an answer, and reads
/// <see cref="Answer"/> once resumed. The <see cref="Policy"/> answers without waiting when it can.
/// </summary>
internal sealed class Reactions
{
    private readonly BattleState _state;
    private readonly IDiceRoller _dice;

    internal Reactions(BattleState state, IDiceRoller dice)
    {
        _state = state;
        _dice = dice;
    }

    /// <summary>Answers offers without pausing when it returns a value (AI units); null = ask.</summary>
    internal ReactionPolicy? Policy { get; set; }

    /// <summary>The answer to the last offer: set by the policy, or by a <c>ReactCommand</c> before resuming.</summary>
    internal bool Answer { get; set; }

    /// <summary>The unit the last <see cref="OfferQuench"/> protected; null when nobody quenched.</summary>
    internal Unit? QuenchedLast { get; private set; }

    /// <summary>Offers <paramref name="offer"/>: yields it unless the policy answers; afterwards <see cref="Answer"/> holds the choice.</summary>
    internal IEnumerable<PendingReaction> Ask(PendingReaction offer)
    {
        if (Policy?.Invoke(offer) is { } answer)
        {
            Answer = answer;
            yield break;
        }

        yield return offer;
    }

    /// <summary>
    /// The d20 of <paramref name="attacker"/>'s attack on <paramref name="target"/> against <paramref name="armor"/>,
    /// recorded as <see cref="AttackRolled"/>. A physical projectile first offers Accelerate Shot (the shooter's side:
    /// itself, then allies in initiative order; the first taken applies) and, after a hit that isn't critical, Deflect
    /// (the target's side: itself, then allies in initiative order) when the bonus would turn it into a miss.
    /// </summary>
    internal IEnumerable<PendingReaction> RollAttack(
        Unit attacker, Unit target, AbilityDefinition ability, int armor, AttackResult result, List<IBattleEvent> events)
    {
        var physical = ability.IsPhysicalProjectile;
        var bonus = 0;
        if (physical)
        {
            foreach (var (reactor, spell, accelerate) in Offers<AccelerateEffect>(attacker))
            {
                if (!AbilityTargeting.IsInRange(spell, reactor.Position, attacker.Position)
                    || (spell.RequiresLineOfSight
                        && !Grid.LineOfSight.HasLineOfSight(_state.Map, reactor.Position, attacker.Position)))
                {
                    continue;
                }

                var offer = new PendingReaction(
                    reactor.Id, spell.Id, ReactionTrigger.ProjectileAttack, attacker.Id, target.Id);
                foreach (var pending in Ask(offer))
                {
                    yield return pending;
                }

                if (Answer)
                {
                    Spend(reactor, spell, offer, events);
                    bonus += accelerate.AttackBonus;
                    result.ExtraDice.Add(accelerate.BonusDamage);
                    break;
                }
            }
        }

        if (physical)
        {
            foreach (var (reactor, spell, heat) in Offers<HeatArrowsEffect>(attacker))
            {
                if (!AbilityTargeting.IsInRange(spell, reactor.Position, attacker.Position)
                    || (spell.RequiresLineOfSight
                        && !Grid.LineOfSight.HasLineOfSight(_state.Map, reactor.Position, attacker.Position)))
                {
                    continue;
                }

                var offer = new PendingReaction(
                    reactor.Id, spell.Id, ReactionTrigger.ProjectileAttack, attacker.Id, target.Id);
                foreach (var pending in Ask(offer))
                {
                    yield return pending;
                }

                if (Answer)
                {
                    Spend(reactor, spell, offer, events);
                    result.OnHitThermal.Add((reactor, heat.TargetHeat));
                    break;
                }
            }

            foreach (var (reactor, spell, charge) in Offers<ChargedShotEffect>(attacker))
            {
                if (!AbilityTargeting.IsInRange(spell, reactor.Position, attacker.Position)
                    || (spell.RequiresLineOfSight
                        && !Grid.LineOfSight.HasLineOfSight(_state.Map, reactor.Position, attacker.Position)))
                {
                    continue;
                }

                var offer = new PendingReaction(
                    reactor.Id, spell.Id, ReactionTrigger.ProjectileAttack, attacker.Id, target.Id);
                foreach (var pending in Ask(offer))
                {
                    yield return pending;
                }

                if (Answer)
                {
                    Spend(reactor, spell, offer, events);
                    result.OnHitConditions.Add((reactor, charge.ConditionId));
                    break;
                }
            }
        }

        if (!attacker.IsAlive || !target.IsAlive || _state.Phase == BattlePhase.Ended)
        {
            result.Roll = new AttackRoll(0, 0, false, false); // a reactor's overload ended the fight first
            yield break;
        }

        var roll = RollEvents.Attack(attacker, target, armor, _dice, _state.Rules, events, bonus);
        if (physical && roll.Hit && !roll.Critical)
        {
            foreach (var (reactor, spell, deflect) in Offers<DeflectEffect>(target))
            {
                if (!AbilityTargeting.IsInRange(spell, reactor.Position, target.Position)
                    || roll.Total >= armor + deflect.ArmorBonus)
                {
                    continue;
                }

                var offer = new PendingReaction(
                    reactor.Id, spell.Id, ReactionTrigger.ProjectileHit, attacker.Id, target.Id, roll.Total);
                foreach (var pending in Ask(offer))
                {
                    yield return pending;
                }

                if (Answer)
                {
                    Spend(reactor, spell, offer, events);
                    events.Add(new AttackDeflected(reactor.Id, attacker.Id, target.Id, deflect.ArmorBonus));
                    armor += deflect.ArmorBonus;
                    roll = roll with { Hit = false };
                    break;
                }
            }
        }

        result.Roll = roll;
        events.Add(new AttackRolled(
            attacker.Id, target.Id, roll.NaturalRoll, roll.Total, armor, roll.Hit, roll.Critical, ability.Delivery));
    }

    /// <summary>
    /// <paramref name="target"/> takes <paramref name="amount"/> from <paramref name="source"/>. When
    /// <paramref name="absorbable"/> (a melee attack or a collision) it may first Absorb Impact: the damage drops by the
    /// roll (to 0 at least) and the prevented amount becomes kinetic, after the damage. After a <paramref name="meleeHit"/>
    /// by an enemy, a target still standing may Cold Snap: the attacker's thermal shifts (it may overload).
    /// </summary>
    internal IEnumerable<PendingReaction> TakeDamage(
        Unit source,
        Unit target,
        int amount,
        DamageType type,
        bool absorbable,
        List<IBattleEvent> events,
        bool meleeHit = false)
    {
        var prevented = 0;
        if (absorbable && amount > 0 && target.IsAlive && !target.IsObject)
        {
            foreach (var (reactor, spell, absorb) in Offers<AbsorbEffect>(target, sideToo: false))
            {
                var offer = new PendingReaction(
                    reactor.Id, spell.Id, ReactionTrigger.MeleeDamage, source.Id, target.Id, amount);
                foreach (var pending in Ask(offer))
                {
                    yield return pending;
                }

                if (Answer)
                {
                    Spend(reactor, spell, offer, events);
                    var roll = RollEvents.Roll(target.Id, RollPurpose.Absorb, absorb.Reduction, _dice, events);
                    prevented = Math.Min(amount, Math.Max(0, roll));
                    events.Add(new DamageAbsorbed(target.Id, amount, prevented));
                    amount -= prevented;
                    break;
                }
            }
        }

        StateOps.Damage(target, amount, type, events);
        if (prevented > 0 && target.IsAlive)
        {
            StateOps.GainKinetic(_state, target, prevented, events);
        }

        if (!meleeHit || !target.IsAlive || !source.IsAlive || source.IsObject || source.Faction == target.Faction)
        {
            yield break;
        }

        foreach (var (reactor, spell, snap) in Offers<ColdSnapEffect>(target, sideToo: false))
        {
            var offer = new PendingReaction(reactor.Id, spell.Id, ReactionTrigger.MeleeHit, source.Id, target.Id, amount);
            foreach (var pending in Ask(offer))
            {
                yield return pending;
            }

            if (Answer)
            {
                Spend(reactor, spell, offer, events);
                if (source.IsAlive && _state.Phase != BattlePhase.Ended)
                {
                    Water.ThermalHit(
                        _state, source, snap.AttackerDelta, ResourceChangeCause.Transfer, reactor, _dice, events);
                    StateOps.ResolveDefeats(_state, [source], events);
                }

                break;
            }
        }
    }

    /// <summary>
    /// Quench (MAGIC_SPEC §7.31): a heating spell effect from <paramref name="source"/> is about to hit
    /// <paramref name="target"/> — <paramref name="target"/>, then its allies in initiative order, within the spell's range
    /// of it, may react. Taken: the cost (water near the reactor, mana), then <paramref name="target"/> becomes Wet and the
    /// water lands on its cell; <see cref="QuenchedLast"/> is set and the caller skips the heat.
    /// </summary>
    internal IEnumerable<PendingReaction> OfferQuench(Unit source, Unit target, List<IBattleEvent> events)
    {
        QuenchedLast = null;
        Answer = false;
        foreach (var (reactor, spell, _) in Offers<QuenchEffect>(target))
        {
            var distance = Grid.Octagonal.Distance(reactor.Position, target.Position);
            if (distance < spell.MinRange || distance > spell.MaxRange)
            {
                continue;
            }

            var offer = new PendingReaction(reactor.Id, spell.Id, ReactionTrigger.Heat, source.Id, target.Id);
            foreach (var pending in Ask(offer))
            {
                yield return pending;
            }

            if (Answer)
            {
                var plan = Spend(reactor, spell, offer, events);
                Water.Soak(_state, target, reactor.ConditionTurnBonus, events);
                Water.Land(_state, [target.Position], plan.WaterCells.Count, events);
                QuenchedLast = target;
                yield break;
            }
        }
    }

    /// <summary>
    /// A hit's heat and conditions from reactions (Heat Arrows, Charged Shot), after the damage, if the target still
    /// stands.
    /// </summary>
    internal void ApplyOnHit(AttackResult result, Unit target, List<IBattleEvent> events)
    {
        foreach (var (causer, delta) in result.OnHitThermal)
        {
            if (!target.IsAlive || _state.Phase == BattlePhase.Ended)
            {
                return;
            }

            Water.ThermalHit(_state, target, delta, ResourceChangeCause.Transfer, causer, _dice, events);
        }

        foreach (var (causer, conditionId) in result.OnHitConditions)
        {
            if (!target.IsAlive || target.IsObject || _state.Phase == BattlePhase.Ended)
            {
                return;
            }

            StateOps.ApplyCondition(
                _state, target, _state.Rules.Conditions.Get(conditionId), causer.ConditionTurnBonus, events);
        }
    }

    /// <summary>
    /// The reaction spells with a <typeparamref name="TEffect"/> that can be offered now: <paramref name="first"/>'s,
    /// then (with <paramref name="sideToo"/>) those of its living allies in initiative order — each unit able to react
    /// (reaction left, not Arrested) and to pay. Checked lazily, so a reaction taken earlier counts.
    /// </summary>
    private IEnumerable<(Unit Reactor, AbilityDefinition Spell, TEffect Effect)> Offers<TEffect>(
        Unit first, bool sideToo = true)
        where TEffect : ReactionEffect
    {
        var side = sideToo
            ? _state.Initiative.Select(_state.GetUnit).Where(u => u.Id != first.Id && u.Faction == first.Faction)
            : [];
        foreach (var reactor in new[] { first }.Concat(side))
        {
            foreach (var spell in reactor.Definition.KnownSpells.Where(s => s.IsReaction))
            {
                if (spell.Spell!.Effects.OfType<TEffect>().FirstOrDefault() is { } effect
                    && reactor.IsAlive && !reactor.IsObject && reactor.CanReact
                    && spell.Spell.Cost.Plan(reactor, _state).IsAffordable)
                {
                    yield return (reactor, spell, effect);
                }
            }
        }
    }

    /// <summary>
    /// Spends <paramref name="reactor"/>'s reaction on <paramref name="spell"/> and pays its cost, then its thermal
    /// consequence (Heat Arrows −2, Cold Snap +3; it may overload the reactor).
    /// </summary>
    private CostPlan Spend(Unit reactor, AbilityDefinition spell, PendingReaction offer, List<IBattleEvent> events)
    {
        reactor.HasReaction = false;
        events.Add(new ReactionUsed(reactor.Id, spell.Id, offer.Trigger, offer.Source, offer.Target));
        var plan = spell.Spell!.Cost.Plan(reactor, _state);
        Magic.Water.Take(_state, plan.WaterCells, events);
        foreach (var change in plan.Changes)
        {
            StateOps.ChangePool(reactor, change.Pool, change.Delta, ResourceChangeCause.Cost, events);
        }

        if (spell.Spell.CasterThermal != 0)
        {
            ThermalShock.Shift(
                _state, reactor, spell.Spell.CasterThermal, ResourceChangeCause.Consequence, causer: null, _dice, events);
            StateOps.ResolveDefeats(_state, [reactor], events);
        }

        return plan;
    }
}
