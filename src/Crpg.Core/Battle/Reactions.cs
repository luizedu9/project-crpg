using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>The to-hit result of an attack after its reactions, and the dice they add to its damage.</summary>
internal sealed class AttackResult
{
    /// <summary>The roll as it stands after Accelerate Shot and Deflect.</summary>
    internal AttackRoll Roll { get; set; } = new(0, 0, RollOutcome.Miss);

    /// <summary>Bonus damage dice from reactions (Accelerate Shot's <c>1d4</c>).</summary>
    internal List<DiceExpression> ExtraDice { get; } = [];

    /// <summary>Heat the shot carries to the target on a hit (Thermal Tip), with the unit that caused it.</summary>
    internal List<(Unit Causer, int Delta)> OnHitThermal { get; } = [];

    /// <summary>Conditions the shot gives the target on a hit (Static Bolt), with the unit that caused them.</summary>
    internal List<(Unit Causer, string ConditionId)> OnHitConditions { get; } = [];

    /// <summary>The target Repelled the attack before its roll (Rulebook §14): it is lost, with no roll.</summary>
    internal bool Repelled { get; set; }
}

/// <summary>
/// Reactions (Rulebook §6.1): offers them at their triggers and applies the ones taken. Every reaction
/// offered at one moment forms one group (<see cref="AskGroup"/>): the <see cref="Policy"/> answers what it can (AI
/// units), the rest waits for one answer (<see cref="Waiting"/>, a <see cref="ReactCommand"/>). Every method that may
/// offer is an iterator: it yields the group's first <see cref="PendingReaction"/> while waiting.
/// </summary>
internal sealed class Reactions
{
    private readonly BattleState _state;
    private readonly IDiceRoller _dice;
    private IReadOnlyList<PendingReaction> _answered = [];

    internal Reactions(BattleState state, IDiceRoller dice)
    {
        _state = state;
        _dice = dice;
    }

    /// <summary>Answers offers without pausing when it returns a value (AI units); null = ask.</summary>
    internal ReactionPolicy? Policy { get; set; }

    /// <summary>The group waiting for the player's answer; null when none.</summary>
    internal ReactionGroup? Waiting { get; private set; }

    /// <summary>The offers taken in the last group, in offer order.</summary>
    internal IReadOnlyList<PendingReaction> Taken { get; private set; } = [];

    /// <summary>The unit the last <see cref="OfferQuench"/> protected; null when nobody quenched.</summary>
    internal Unit? QuenchedLast { get; private set; }

    /// <summary>The unit the last <see cref="OfferNeutralize"/> protected; null when nobody neutralized.</summary>
    internal Unit? NeutralizedLast { get; private set; }

    /// <summary>Whether the last <see cref="OfferAnchor"/> stopped the movement.</summary>
    internal bool AnchoredLast { get; private set; }

    /// <summary>Records the player's answer to <see cref="Waiting"/> (already validated) before the command resumes.</summary>
    internal void SetAnswer(ReactCommand react)
    {
        var group = Waiting ?? throw new InvalidOperationException("No reactions are waiting for an answer.");
        _answered = react.Taken ?? (react.Use ? group.OffersOf(react.Unit).Take(1).ToList() : []);
    }

    /// <summary>
    /// Offers <paramref name="offers"/> (one moment) in order: the policy takes or declines what it can — each reactor
    /// once, each ability once with <paramref name="oneEachAbility"/> — and the offers left to ask that still fit wait as
    /// one <see cref="ReactionGroup"/>. Afterwards <see cref="Taken"/> holds every offer taken, in offer order.
    /// </summary>
    internal IEnumerable<PendingReaction> AskGroup(IReadOnlyList<PendingReaction> offers, bool oneEachAbility)
    {
        var rules = new ReactionGroup(offers, oneEachAbility);
        var taken = new List<PendingReaction>();
        var ask = new List<PendingReaction>();
        foreach (var offer in offers)
        {
            if (!rules.CanAdd(taken, offer))
            {
                continue;
            }

            switch (Policy?.Invoke(offer))
            {
                case true:
                    taken.Add(offer);
                    break;
                case null:
                    ask.Add(offer);
                    break;
            }
        }

        ask = ask.Where(o => rules.CanAdd(taken, o)).ToList();
        if (ask.Count > 0)
        {
            Waiting = new ReactionGroup(ask, oneEachAbility);
            _answered = [];
            yield return ask[0];
            Waiting = null;
            taken.AddRange(_answered);
        }

        Taken = offers.Where(taken.Contains).ToList();
    }

    /// <summary>
    /// <see cref="AskGroup"/>, then applies each offer taken in order with its action — if its reactor can still react
    /// and pay (an earlier one may have overloaded it).
    /// </summary>
    private IEnumerable<PendingReaction> OfferAndApply(
        List<(PendingReaction Offer, Action Apply)> offers, bool oneEachAbility)
    {
        if (offers.Count == 0)
        {
            yield break;
        }

        foreach (var pending in AskGroup(offers.Select(o => o.Offer).ToList(), oneEachAbility))
        {
            yield return pending;
        }

        foreach (var offer in Taken.ToList())
        {
            var reactor = _state.GetUnit(offer.Reactor);
            if (reactor.IsAlive && reactor.CanReact && reactor.FindAbility(offer.Ability) is { } ability
                && (ability.Spell?.Cost.Plan(reactor, _state).IsAffordable ?? true))
            {
                offers.First(o => o.Offer == offer).Apply();
            }
        }
    }

    /// <summary>
    /// The d20 of <paramref name="attacker"/>'s attack on <paramref name="target"/> against <paramref name="armor"/> (its
    /// current Defense), with the ability's attack attribute, recorded as <see cref="AttackRolled"/>. A melee attack
    /// first offers the target Repel (before the roll, Rulebook §6.1, §14; taken, the attack is lost: a Miss with no roll
    /// and no <see cref="AttackRolled"/>). A physical projectile first offers, as one group (before the roll), the
    /// shooter's side's Accelerate Shot (itself, then allies in initiative order; each spell once) — after using up the
    /// shooter's Thermal Tip and Static Bolt (<see cref="LoadShot"/>) — and, once the outcome is
    /// known, Deflect (the target's side, once) when its Defense bonus would lower the outcome: the roll is judged again
    /// against the raised Defense (bonuses don't stack), and a natural-20 Critical becomes a Hit. A ranged attack or spell
    /// <paramref name="aimed"/> at the target (not an area's unit or a lightning jump) by an enemy also offers, in that
    /// same group, Bulwark to the target and its allies in range of it (Rulebook §16): its bonus raises the Defense the
    /// roll is judged against (only the highest reaction bonus counts; a natural 20 stays a Critical). An enemy's melee
    /// attack that lands offers, in Deflect's window, the target's Cryo Shell (Rulebook §12.3) the same way, but a natural
    /// 20 stays a Critical.
    /// </summary>
    internal IEnumerable<PendingReaction> RollAttack(
        Unit attacker,
        Unit target,
        AbilityDefinition ability,
        int armor,
        AttackResult result,
        List<IBattleEvent> events,
        bool aimed = true)
    {
        var physical = ability.IsPhysicalProjectile;
        var bonus = 0;
        var raised = 0; // Bulwark's Defense bonus (Rulebook §16)
        if (physical || ability.Delivery == Delivery.Ranged)
        {
            if (physical)
            {
                LoadShot(attacker, ability, result, events);
            }

            var offers = new List<(PendingReaction Offer, Action Apply)>();
            foreach (var (reactor, spell, accelerate) in physical ? Offers<AccelerateEffect>(attacker) : [])
            {
                if (Reaches(reactor, spell, attacker))
                {
                    var offer = new PendingReaction(
                        reactor.Id, spell.Id, ReactionTrigger.ProjectileAttack, attacker.Id, target.Id);
                    offers.Add((offer, () =>
                    {
                        Spend(reactor, spell, offer, events);
                        bonus += accelerate.AttackBonus;
                        result.ExtraDice.Add(accelerate.BonusDamage);
                    }));
                }
            }

            var braced = aimed && ability.Delivery == Delivery.Ranged && !target.IsObject && !attacker.IsObject
                && attacker.Faction != target.Faction;
            foreach (var (reactor, spell, bulwark) in braced ? Offers<BulwarkEffect>(target) : [])
            {
                if (!AbilityTargeting.IsInRange(spell, reactor.Position, target.Position))
                {
                    continue;
                }

                var offer = new PendingReaction(reactor.Id, spell.Id, ReactionTrigger.RangedAttack, attacker.Id, target.Id);
                offers.Add((offer, () =>
                {
                    if (raised >= bulwark.DefenseBonus)
                    {
                        return; // bonuses don't stack: a second Bulwark adds nothing
                    }

                    Spend(reactor, spell, offer, events);
                    events.Add(new DefenseRaised(reactor.Id, attacker.Id, target.Id, bulwark.DefenseBonus));
                    raised = bulwark.DefenseBonus;
                }));
            }

            foreach (var pending in OfferAndApply(offers, oneEachAbility: true))
            {
                yield return pending;
            }

            if (raised > 0)
            {
                armor = target.CurrentDefense(raised);
            }
        }
        else if (ability.Delivery == Delivery.Melee)
        {
            foreach (var pending in OfferRepel(attacker, target, result, events))
            {
                yield return pending;
            }

            if (result.Repelled)
            {
                result.Roll = new AttackRoll(0, 0, RollOutcome.Miss); // the attack is lost: no roll, no effects
                yield break;
            }
        }

        if (!attacker.IsAlive || !target.IsPresent || _state.Phase == BattlePhase.Ended)
        {
            result.Roll = new AttackRoll(0, 0, RollOutcome.Miss); // a reactor's overload ended the fight first
            yield break;
        }

        DazzleAttacker(attacker, target, aimed, events); // Luminous Aura, before the roll (Rulebook §15)
        bonus += ConditionRules.AttackRollBonus(attacker.Conditions) // Dazzled
            + ConditionRules.IncomingAttackBonus(target.Conditions, ability.Delivery); // Levitated: ranged +2
        var roll = RollEvents.Attack(
            attacker, target, attacker.AttackBonusFor(ability) + bonus, armor, _dice, _state.Rules, events);

        // Overheated / Frostbite (Rulebook §2.2, §7): one tier down; it is the attack's one downgrade
        var downgraded = ability.DealsDamage
            && ConditionRules.DowngradesAttack(attacker.Conditions, ability.DamageType == DamageType.Physical);
        if (downgraded)
        {
            roll = roll.Downgraded();
        }

        if (roll.Landed && !target.IsObject)
        {
            var offers = new List<(PendingReaction Offer, Action Apply)>();
            var deflected = false;
            foreach (var (reactor, spell, deflect) in physical ? Offers<DeflectEffect>(target) : [])
            {
                var deflectBonus = Math.Max(raised, deflect.DefenseBonus); // only the highest bonus applies
                if (!AbilityTargeting.IsInRange(spell, reactor.Position, target.Position)
                    || Deflected(roll, target, deflectBonus, downgraded).Outcome == roll.Outcome)
                {
                    continue; // the raised Defense wouldn't change the outcome
                }

                var offer = new PendingReaction(
                    reactor.Id, spell.Id, ReactionTrigger.ProjectileHit, attacker.Id, target.Id, roll.Total);
                offers.Add((offer, () =>
                {
                    if (deflected)
                    {
                        return; // one Deflect turns the hit into a miss; a second has nothing to do
                    }

                    Spend(reactor, spell, offer, events);
                    events.Add(new AttackDeflected(reactor.Id, attacker.Id, target.Id, deflect.DefenseBonus));
                    roll = Deflected(roll, target, deflectBonus, downgraded);
                    armor = target.CurrentDefense(deflectBonus);
                    deflected = true;
                }));
            }

            // Mirage (Rulebook §15): the target alone, in the same window; not after another downgrade (§2.2)
            foreach (var (reactor, spell, _) in downgraded ? [] : Offers<MirageEffect>(target, sideToo: false))
            {
                var offer = new PendingReaction(
                    reactor.Id, spell.Id, ReactionTrigger.AttackLanded, attacker.Id, target.Id, roll.Total);
                offers.Add((offer, () =>
                {
                    if (deflected)
                    {
                        return; // the attack was already lowered: one downgrade per attack
                    }

                    Spend(reactor, spell, offer, events);
                    events.Add(new AttackMiraged(reactor.Id, attacker.Id, target.Id));
                    roll = roll.Downgraded();
                    deflected = true;
                }));
            }

            // Cryo Shell (Rulebook §12.3): the target alone, against an enemy's melee attack; a natural 20 still crits
            var shelled = ability.Delivery == Delivery.Melee && attacker.Faction != target.Faction;
            foreach (var (reactor, spell, shell) in shelled ? Offers<CryoShellEffect>(target, sideToo: false) : [])
            {
                var shellBonus = Math.Max(raised, shell.DefenseBonus); // only the highest bonus applies
                if (Deflected(roll, target, shellBonus, downgraded, critBecomesHit: false).Outcome == roll.Outcome)
                {
                    continue; // the raised Defense wouldn't change the outcome
                }

                var offer = new PendingReaction(
                    reactor.Id, spell.Id, ReactionTrigger.AttackLanded, attacker.Id, target.Id, roll.Total);
                offers.Add((offer, () =>
                {
                    if (deflected)
                    {
                        return; // the attack was already lowered
                    }

                    Spend(reactor, spell, offer, events);
                    events.Add(new DefenseRaised(reactor.Id, attacker.Id, target.Id, shell.DefenseBonus));
                    roll = Deflected(roll, target, shellBonus, downgraded, critBecomesHit: false);
                    armor = target.CurrentDefense(shellBonus);
                    deflected = true;
                }));
            }

            foreach (var pending in OfferAndApply(offers, oneEachAbility: true))
            {
                yield return pending;
            }
        }

        result.Roll = roll;
        events.Add(new AttackRolled(
            attacker.Id, target.Id, roll.NaturalRoll, roll.Total, armor, roll.Outcome, ability.Delivery));
    }

    /// <summary>
    /// Luminous Aura (Rulebook §15): an enemy within an aura of <paramref name="target"/> that aims an attack roll at it
    /// gains the aura's condition (Dazzled) before the roll; the target's spell is its cause, so it counts the attacker's
    /// turns.
    /// </summary>
    private void DazzleAttacker(Unit attacker, Unit target, bool aimed, List<IBattleEvent> events)
    {
        if (!aimed || attacker.IsObject || attacker.Faction == target.Faction)
        {
            return;
        }

        var distance = Grid.Octagonal.Distance(attacker.Position, target.Position);
        if (ConditionRules.LightAuras(target.Conditions).FirstOrDefault(a => distance <= a.Radius) is { } aura)
        {
            StateOps.ApplyCondition(_state, attacker, _state.Rules.Conditions.Get(aura.DazzleCondition), target, events);
        }
    }

    /// <summary>
    /// The roll against <paramref name="target"/>'s Defense raised by <paramref name="bonus"/> (Deflect): a natural-20
    /// Critical is downgraded to a Hit, unless the attack was <paramref name="downgraded"/> already (one downgrade per
    /// attack); anything else is judged again, keeping an earlier downgrade (Rulebook §2.2, §6.1).
    /// </summary>
    private AttackRoll Deflected(AttackRoll roll, Unit target, int bonus, bool downgraded, bool critBecomesHit = true)
    {
        if (roll.NaturalRoll == _state.Rules.AttackDieSides)
        {
            // Deflect: a natural-20 Critical becomes a Hit; Cryo Shell leaves it a Critical
            return downgraded || !critBecomesHit ? roll : roll.Downgraded();
        }

        var judged = roll with
        {
            Outcome = AttackResolver.Judge(roll.NaturalRoll, roll.Total, target.CurrentDefense(bonus), _state.Rules),
        };
        return downgraded ? judged.Downgraded() : judged;
    }

    /// <summary>
    /// <paramref name="target"/> takes <paramref name="amount"/> from <paramref name="source"/>. Before the damage
    /// (Rulebook §6.1, window 2): after a <paramref name="meleeHit"/> by an enemy (a Hit, a Critical or a
    /// <paramref name="graze"/>) the target may Cryo Snap — the attacker's thermal shifts (reduced on a graze; it may
    /// overload); when <paramref name="absorbable"/> (a melee attack or a collision) it may Absorb Impact — the damage
    /// drops by the roll (to 0 at least) and the prevented amount becomes kinetic, after the damage.
    /// </summary>
    internal IEnumerable<PendingReaction> TakeDamage(
        Unit source,
        Unit target,
        int amount,
        DamageType type,
        bool absorbable,
        List<IBattleEvent> events,
        bool meleeHit = false,
        bool graze = false)
    {
        foreach (var pending in OfferCryoSnap(source, target, amount, meleeHit, graze, events))
        {
            yield return pending;
        }

        var prevented = 0;
        if (absorbable && amount > 0 && target.IsAlive && !target.IsObject)
        {
            var offers = new List<(PendingReaction Offer, Action Apply)>();
            foreach (var (reactor, spell, absorb) in Offers<AbsorbEffect>(target, sideToo: false))
            {
                var offer = new PendingReaction(
                    reactor.Id, spell.Id, ReactionTrigger.MeleeDamage, source.Id, target.Id, amount);
                offers.Add((offer, () =>
                {
                    if (prevented > 0)
                    {
                        return;
                    }

                    Spend(reactor, spell, offer, events);
                    var roll = RollEvents.Roll(target.Id, RollPurpose.Absorb, absorb.Reduction, _dice, events);
                    prevented = Math.Min(amount, Math.Max(0, roll));
                    events.Add(new DamageAbsorbed(target.Id, amount, prevented));
                    amount -= prevented;
                }));
            }

            foreach (var pending in OfferAndApply(offers, oneEachAbility: true))
            {
                yield return pending;
            }
        }

        StateOps.Damage(target, amount, type, events);
        if (prevented > 0 && target.IsAlive)
        {
            StateOps.GainKinetic(_state, target, prevented, events);
        }
    }

    /// <summary>Cryo Snap (Rulebook §12.1), offered to the target of an enemy's melee attack before its damage.</summary>
    private IEnumerable<PendingReaction> OfferCryoSnap(
        Unit source, Unit target, int amount, bool meleeHit, bool graze, List<IBattleEvent> events)
    {
        if (!meleeHit || !target.IsAlive || !source.IsAlive || source.IsObject || source.Faction == target.Faction)
        {
            yield break;
        }

        var snaps = new List<(PendingReaction Offer, Action Apply)>();
        foreach (var (reactor, spell, snap) in Offers<CryoSnapEffect>(target, sideToo: false))
        {
            var offer = new PendingReaction(reactor.Id, spell.Id, ReactionTrigger.MeleeHit, source.Id, target.Id, amount);
            snaps.Add((offer, () =>
            {
                Spend(reactor, spell, offer, events);
                if (source.IsAlive && _state.Phase != BattlePhase.Ended)
                {
                    var delta = graze ? snap.AttackerDelta / 2 : snap.AttackerDelta; // −3, or −1 on a graze
                    Water.ThermalHit(_state, source, delta, ResourceChangeCause.Transfer, _dice, events);
                    StateOps.ResolveDefeats(_state, [source], events);
                }
            }));
        }

        foreach (var pending in OfferAndApply(snaps, oneEachAbility: true))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Quench (Rulebook §13): a heating spell effect from <paramref name="source"/> is about to hit
    /// <paramref name="target"/> — <paramref name="target"/> and its allies within the spell's range of it are offered it
    /// as one group (one may take it). Taken: the cost (water near the reactor, mana), then <paramref name="target"/>
    /// becomes Wet and the water lands on its cell; <see cref="QuenchedLast"/> is set and the caller skips the heat.
    /// </summary>
    internal IEnumerable<PendingReaction> OfferQuench(Unit source, Unit target, List<IBattleEvent> events)
    {
        QuenchedLast = null;
        var offers = new List<(PendingReaction Offer, Action Apply)>();
        foreach (var (reactor, spell, _) in Offers<QuenchEffect>(target))
        {
            var distance = Grid.Octagonal.Distance(reactor.Position, target.Position);
            if (distance < spell.MinRange || distance > spell.MaxRange)
            {
                continue;
            }

            var offer = new PendingReaction(reactor.Id, spell.Id, ReactionTrigger.Heat, source.Id, target.Id);
            offers.Add((offer, () =>
            {
                if (QuenchedLast is not null)
                {
                    return;
                }

                var plan = Spend(reactor, spell, offer, events);
                Water.Soak(_state, target, reactor, events, aimed: true);
                Water.Land(_state, [target.Position], plan.WaterCells.Count, events);
                QuenchedLast = target;
            }));
        }

        foreach (var pending in OfferAndApply(offers, oneEachAbility: true))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Anchor (Rulebook §11, window 2): <paramref name="source"/>'s shove, pull or slide is about to move
    /// <paramref name="mover"/> by <paramref name="cells"/> (after its conditions; nothing is offered for 0) —
    /// <paramref name="mover"/> and its allies within the spell's range of it are offered it as one group. Taken: the cost,
    /// and <see cref="AnchoredLast"/> is set; the caller skips the movement and everything that follows from it.
    /// </summary>
    internal IEnumerable<PendingReaction> OfferAnchor(Unit source, Unit mover, int cells, List<IBattleEvent> events)
    {
        AnchoredLast = false;
        if (cells <= 0 || source.Id == mover.Id || mover.IsObject || !mover.IsAlive)
        {
            yield break;
        }

        var offers = new List<(PendingReaction Offer, Action Apply)>();
        foreach (var (reactor, spell, _) in Offers<AnchorEffect>(mover))
        {
            if (!AbilityTargeting.IsInRange(spell, reactor.Position, mover.Position))
            {
                continue;
            }

            var offer = new PendingReaction(reactor.Id, spell.Id, ReactionTrigger.ForcedMovement, source.Id, mover.Id);
            offers.Add((offer, () =>
            {
                if (AnchoredLast)
                {
                    return; // one Anchor holds it; a second has nothing to do
                }

                Spend(reactor, spell, offer, events);
                events.Add(new MovementAnchored(reactor.Id, source.Id, mover.Id));
                AnchoredLast = true;
            }));
        }

        foreach (var pending in OfferAndApply(offers, oneEachAbility: true))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Repel (Rulebook §14): an enemy is about to roll a melee attack against <paramref name="target"/> — the target alone
    /// is offered it, while it holds the effect's condition (Charged). Taken: the cost and that condition are spent, the
    /// attacker slides away (<see cref="PushResolver.Slide"/>, no collision damage) and, if it was Charged, loses it and
    /// takes the effect's damage + the reactor's Might; <see cref="AttackResult.Repelled"/> is set.
    /// </summary>
    private IEnumerable<PendingReaction> OfferRepel(
        Unit attacker, Unit target, AttackResult result, List<IBattleEvent> events)
    {
        if (attacker.Faction == target.Faction || attacker.IsObject || target.IsObject)
        {
            yield break;
        }

        var offers = new List<(PendingReaction Offer, Action Apply)>();
        foreach (var (reactor, spell, repel) in Offers<RepelEffect>(target, sideToo: false))
        {
            if (!reactor.HasCondition(repel.ConditionId))
            {
                continue;
            }

            var offer = new PendingReaction(reactor.Id, spell.Id, ReactionTrigger.MeleeAttack, attacker.Id, target.Id);
            offers.Add((offer, () =>
            {
                if (result.Repelled || !reactor.HasCondition(repel.ConditionId))
                {
                    return;
                }

                Spend(reactor, spell, offer, events);
                RemoveCondition(reactor, repel.ConditionId, events); // the Charged is part of the cost
                Repel(reactor, attacker, spell, repel, events);
                result.Repelled = true;
            }));
        }

        foreach (var pending in OfferAndApply(offers, oneEachAbility: true))
        {
            yield return pending;
        }
    }

    /// <summary>Repel's effect on <paramref name="attacker"/>: the slide away from the reactor, then the discharge if it was Charged.</summary>
    private void Repel(Unit reactor, Unit attacker, AbilityDefinition spell, RepelEffect repel, List<IBattleEvent> events)
    {
        var charged = attacker.HasCondition(repel.ConditionId);
        var (dx, dy) = Grid.GridDirection.Snap(reactor.Position, attacker.Position);
        PushResolver.Slide(_state, attacker, dx, dy, repel.Cells, _dice, events);
        if (!charged || !attacker.IsAlive || _state.Phase == BattlePhase.Ended)
        {
            StateOps.ResolveDefeats(_state, [attacker], events);
            return;
        }

        RemoveCondition(attacker, repel.ConditionId, events);
        var damage = RollEvents.Damage(
            reactor, attacker, RollPurpose.Damage, repel.Damage, RollOutcome.Hit, extraDice: null, spell.DamageType,
            _dice, _state.Rules, events);
        StateOps.Damage(attacker, damage, spell.DamageType, events);
        StateOps.ResolveDefeats(_state, [attacker], events);
    }

    private static void RemoveCondition(Unit unit, string conditionId, List<IBattleEvent> events)
    {
        if (unit.Conditions.FirstOrDefault(c => c.Definition.Id == conditionId) is { } held)
        {
            unit.RemoveCondition(conditionId);
            events.Add(new ConditionRemoved(unit.Id, held.Definition.Id, held.Definition.Name));
        }
    }

    /// <summary>
    /// Neutralize (Rulebook §17): <paramref name="source"/>'s acid or poison is about to give <paramref name="target"/>
    /// <paramref name="conditionId"/> — <paramref name="target"/> and its allies within the spell's range of it (no line of
    /// sight) whose Neutralize lists that condition are offered it as one group (one may take it). Taken: the cost, and
    /// <see cref="NeutralizedLast"/> is set so the caller skips the condition. Nothing for objects or fallen units.
    /// </summary>
    internal IEnumerable<PendingReaction> OfferNeutralize(
        Unit source, Unit target, string conditionId, List<IBattleEvent> events)
    {
        NeutralizedLast = null;
        if (target.IsObject || !target.IsAlive)
        {
            yield break;
        }

        var offers = new List<(PendingReaction Offer, Action Apply)>();
        foreach (var (reactor, spell, neutralize) in Offers<NeutralizeEffect>(target))
        {
            var distance = Grid.Octagonal.Distance(reactor.Position, target.Position);
            if (!neutralize.Conditions.Contains(conditionId) || distance < spell.MinRange || distance > spell.MaxRange)
            {
                continue;
            }

            var offer = new PendingReaction(reactor.Id, spell.Id, ReactionTrigger.Condition, source.Id, target.Id);
            offers.Add((offer, () =>
            {
                if (NeutralizedLast is not null)
                {
                    return;
                }

                Spend(reactor, spell, offer, events);
                NeutralizedLast = target;
            }));
        }

        foreach (var pending in OfferAndApply(offers, oneEachAbility: true))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// <paramref name="attacker"/> fires a physical projectile (<paramref name="ability"/>): every condition of its with a
    /// <see cref="ProjectileHeat"/> (Thermal Tip) or a <see cref="ProjectileCharge"/> (Static Bolt) is used up now,
    /// whatever the roll (<see cref="ConditionRemoved"/>); its heat and conditions ride on <paramref name="result"/> for
    /// <see cref="ApplyOnHit"/> (the bearer is their cause). Nothing for other attacks.
    /// </summary>
    internal static void LoadShot(Unit attacker, AbilityDefinition ability, AttackResult result, List<IBattleEvent> events)
    {
        if (!ability.IsPhysicalProjectile)
        {
            return;
        }

        foreach (var loaded in attacker.Conditions
                     .Where(c => c.Definition.Effects.Any(e => e is ProjectileHeat or ProjectileCharge)).ToList())
        {
            attacker.RemoveCondition(loaded.Definition.Id);
            events.Add(new ConditionRemoved(attacker.Id, loaded.Definition.Id, loaded.Definition.Name));
            result.OnHitThermal.AddRange(loaded.Definition.Effects.OfType<ProjectileHeat>().Select(h => (attacker, h.Heat)));
            result.OnHitConditions.AddRange(
                loaded.Definition.Effects.OfType<ProjectileCharge>().Select(c => (attacker, c.ConditionId)));
        }
    }

    /// <summary>
    /// A hit's heat and conditions carried by the shot (Thermal Tip, Static Bolt), after the damage, if the target still
    /// stands; <paramref name="outcome"/> overrides the roll's (an object is hit without one).
    /// </summary>
    internal void ApplyOnHit(AttackResult result, Unit target, List<IBattleEvent> events, RollOutcome? outcome = null)
    {
        outcome ??= result.Roll.Outcome;
        foreach (var (_, delta) in result.OnHitThermal)
        {
            if (!target.IsAlive || _state.Phase == BattlePhase.Ended)
            {
                return;
            }

            var heat = AttackResolver.Reduce(delta, outcome.Value); // a graze carries half (Rulebook §2.2)
            Water.ThermalHit(_state, target, heat, ResourceChangeCause.Transfer, _dice, events);
        }

        foreach (var (causer, conditionId) in outcome == RollOutcome.Graze ? [] : result.OnHitConditions)
        {
            if (!target.IsAlive || target.IsObject || _state.Phase == BattlePhase.Ended)
            {
                return;
            }

            StateOps.ApplyCondition(
                _state, target, _state.Rules.Conditions.Get(conditionId), causer, events);
        }
    }

    /// <summary>Whether a shooter-side reaction spell reaches the shooter: in range, with line of sight if it needs it.</summary>
    private bool Reaches(Unit reactor, AbilityDefinition spell, Unit attacker) =>
        AbilityTargeting.IsInRange(spell, reactor.Position, attacker.Position)
        && (!spell.RequiresLineOfSight
            || Grid.LineOfSight.HasLineOfSight(_state.Map, reactor.Position, attacker.Position));

    /// <summary>
    /// The reaction spells with a <typeparamref name="TEffect"/> that can be offered now: <paramref name="first"/>'s,
    /// then (with <paramref name="sideToo"/>) those of its living allies in initiative order — each unit able to react
    /// (reaction left, not Arrested) and to pay.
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
    /// consequence (Cryo Snap +3; it may overload the reactor).
    /// </summary>
    private CostPlan Spend(Unit reactor, AbilityDefinition spell, PendingReaction offer, List<IBattleEvent> events)
    {
        reactor.HasReaction = false;
        events.Add(new ReactionUsed(reactor.Id, spell.Id, offer.Trigger, offer.Source, offer.Target));
        var plan = spell.Spell!.Cost.Plan(reactor, _state);
        StateOps.PayCost(_state, reactor, plan, events);

        if (spell.Spell.CasterThermal != 0)
        {
            ThermalShock.Shift(
                _state, reactor, spell.Spell.CasterThermal, ResourceChangeCause.Consequence, _dice, events);
            StateOps.ResolveDefeats(_state, [reactor], events);
        }

        return plan;
    }
}
