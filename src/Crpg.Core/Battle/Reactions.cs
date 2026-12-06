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
    /// <summary>The roll as it stands after its reactions (Deflect, Mirage…).</summary>
    internal AttackRoll Roll { get; set; } = new(0, 0, RollOutcome.Miss);

    /// <summary>Bonus to the d20 from the attacker's conditions used up by the attack (Accelerated's <c>+2</c>).</summary>
    internal int RollBonus { get; set; }

    /// <summary>Bonus damage dice from the attacker's conditions used up by the attack (Accelerated, Launched).</summary>
    internal List<DiceExpression> ExtraDice { get; } = [];

    /// <summary>The cold the shot carries (Frost Tip), with the unit that loaded it and gains its Heat.</summary>
    internal List<(Unit Causer, ProjectileChill Chill)> OnHitChill { get; } = [];

    /// <summary>The target Jolted the attack before its roll (Rulebook §14): it is lost, with no roll.</summary>
    internal bool Jolted { get; set; }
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

    /// <summary>Whether the last <see cref="OfferAnchor"/> stopped the movement.</summary>
    internal bool AnchoredLast { get; private set; }

    /// <summary>The units an Anchor taken during this cast holds (Rulebook §11), with the unit that anchored them.</summary>
    private readonly Dictionary<UnitId, UnitId> _anchored = [];

    /// <summary>The units a Quench taken during this cast protects (Rulebook §13), with the unit that quenched them.</summary>
    private readonly Dictionary<UnitId, UnitId> _quenched = [];

    /// <summary>
    /// The units a Mirage taken against this cast's area protects (Rulebook §15), with the unit that cast the Mirage.
    /// </summary>
    private readonly Dictionary<UnitId, UnitId> _miraged = [];

    /// <summary>
    /// The units an Equivalence taken during this cast or attack covers (Rulebook §17), with the unit that cast it.
    /// </summary>
    private readonly Dictionary<UnitId, UnitId> _equivalent = [];

    /// <summary>
    /// The damage this cast or attack has dealt so far, per unit hurt, with its source: Reactive Salve waits for the end
    /// (Rulebook §6.1, window 3: after effects).
    /// </summary>
    private readonly List<(Unit Source, Unit Target, int Amount)> _hurt = [];

    /// <summary>
    /// A new cast starts: the Anchors, Quenches, Mirages and Equivalences taken before hold or protect no one any more.
    /// </summary>
    internal void BeginCast()
    {
        _anchored.Clear();
        _quenched.Clear();
        _miraged.Clear();
        _equivalent.Clear();
        _hurt.Clear();
    }

    /// <summary>A weapon attack starts: an Equivalence taken before covers no one any more, no damage is pending.</summary>
    internal void BeginAttack()
    {
        _equivalent.Clear();
        _hurt.Clear();
    }

    /// <summary>
    /// Whether an Equivalence taken during this cast or attack covers <paramref name="target"/> against
    /// <paramref name="attacker"/> (never against itself).
    /// </summary>
    internal bool IsEquivalent(Unit target, Unit attacker) =>
        target.Id != attacker.Id && _equivalent.ContainsKey(target.Id);

    /// <summary>
    /// Equivalence (Rulebook §17): <paramref name="amount"/> damage from <paramref name="attacker"/> is about to reach a
    /// covered <paramref name="target"/> — half of it (rounded down) goes to the attacker (an object or a fallen attacker
    /// takes none), defeats resolved; returns what the target still takes. Uncovered: <paramref name="amount"/>.
    /// </summary>
    internal int Reflect(Unit attacker, Unit target, int amount, DamageType type, List<IBattleEvent> events)
    {
        if (!IsEquivalent(target, attacker) || amount <= 1 || !attacker.IsAlive)
        {
            return amount;
        }

        var half = amount / 2;
        StateOps.Damage(attacker, half, type, events);
        StateOps.ResolveDefeats(_state, [attacker], events);
        return amount - half;
    }

    /// <summary>
    /// Equivalence (Rulebook §17): an enemy's attack or spell that Hit <paramref name="target"/> is about to give it a
    /// condition, heating or chilling — <paramref name="target"/> and its allies within the spell's range of it are
    /// offered it as one group (one may take it). Taken: the cost, and the reactor and its allies within its reach are
    /// covered for the rest of the cast (no new offer; <see cref="IsEquivalent"/>, <see cref="Reflect"/>). Nothing when
    /// the target is already covered, an object, fallen, or on the attacker's side.
    /// </summary>
    internal IEnumerable<PendingReaction> OfferEquivalence(Unit source, Unit target, List<IBattleEvent> events)
    {
        if (_equivalent.ContainsKey(target.Id) || target.IsObject || !target.IsAlive || target.Faction == source.Faction)
        {
            yield break;
        }

        var offers = new List<(PendingReaction Offer, Action Apply)>();
        foreach (var (reactor, spell, equivalence) in Offers<EquivalenceEffect>(target))
        {
            var distance = Grid.Octagonal.Distance(reactor.Position, target.Position);
            if (distance < spell.MinRange || distance > spell.MaxRange)
            {
                continue;
            }

            var offer = new PendingReaction(reactor.Id, spell.Id, ReactionTrigger.Afflicted, source.Id, target.Id);
            offers.Add((offer, () =>
            {
                if (_equivalent.ContainsKey(target.Id))
                {
                    return;
                }

                Spend(reactor, spell, offer, events);
                _equivalent[target.Id] = reactor.Id;
                foreach (var held in _state.Units.Where(u => u.IsAlive && !u.IsObject && u.Faction == reactor.Faction
                             && Grid.Octagonal.Distance(reactor.Position, u.Position) <= equivalence.Reach))
                {
                    _equivalent.TryAdd(held.Id, reactor.Id); // the whole group, for the rest of the cast
                }
            }));
        }

        foreach (var pending in OfferAndApply(offers, oneEachAbility: true))
        {
            yield return pending;
        }
    }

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
    /// first offers the target Jolt (before the roll, Rulebook §6.1, §14; taken, the attack is lost: a Miss with no roll
    /// and no <see cref="AttackRolled"/>); an <paramref name="aimed"/> melee attack that deals damage uses up the attacker's
    /// Launched first (<see cref="MeleeBonusDamage"/>, whatever it rolls; Rulebook §10). A physical projectile first uses up
    /// the shooter's Frost Tip and Accelerated (<see cref="LoadShot"/>) and, once the outcome is
    /// known, offers Deflect (the target's side, once) when its Defense bonus would lower the outcome: the roll is judged again
    /// against the raised Defense (bonuses don't stack), and a natural-20 Critical becomes a Hit.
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
        if (physical)
        {
            LoadShot(attacker, ability, result, events);
            bonus += result.RollBonus; // Accelerated (Rulebook §10)
        }
        else if (ability.Delivery == Delivery.Melee)
        {
            if (aimed && ability.DealsDamage)
            {
                UseMeleeBonus(attacker, result, events); // Launched (Rulebook §10)
            }

            foreach (var pending in OfferJolt(attacker, target, result, events))
            {
                yield return pending;
            }

            if (result.Jolted)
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
            var area = !aimed && ability.Spell?.Area is not null; // an area spell's roll (Mirage covers the group)
            if (area && !downgraded && _miraged.TryGetValue(target.Id, out var mirror))
            {
                events.Add(new AttackMiraged(mirror, attacker.Id, target.Id)); // this cast's Mirage covers it (§15)
                roll = roll.Downgraded();
                deflected = true;
                downgraded = true;
            }

            foreach (var (reactor, spell, deflect) in physical ? Offers<DeflectEffect>(target) : [])
            {
                var deflectBonus = deflect.DefenseBonus;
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

            // Mirage (Rulebook §15): the target or an ally in range of it, in the same window; not after another
            // downgrade (§2.2). Taken against an area spell, it covers the reactor and its allies in range for the cast.
            foreach (var (reactor, spell, _) in downgraded ? [] : Offers<MirageEffect>(target))
            {
                if (!AbilityTargeting.IsInRange(spell, reactor.Position, target.Position))
                {
                    continue;
                }

                var offer = new PendingReaction(
                    reactor.Id, spell.Id, ReactionTrigger.AttackLanded, attacker.Id, target.Id, roll.Total);
                offers.Add((offer, () =>
                {
                    if (deflected)
                    {
                        return; // the attack was already lowered: one downgrade per attack
                    }

                    Spend(reactor, spell, offer, events);
                    if (area)
                    {
                        foreach (var held in _state.Units.Where(u => u.IsAlive && !u.IsObject
                                     && u.Faction == reactor.Faction
                                     && AbilityTargeting.IsInRange(spell, reactor.Position, u.Position)))
                        {
                            _miraged.TryAdd(held.Id, reactor.Id); // the whole group, for the rest of the cast
                        }
                    }

                    events.Add(new AttackMiraged(reactor.Id, attacker.Id, target.Id));
                    roll = roll.Downgraded();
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
    /// The roll against <paramref name="target"/>'s Defense raised by <paramref name="bonus"/> (Deflect): a natural-20
    /// Critical is downgraded to a Hit, unless the attack was <paramref name="downgraded"/> already (one downgrade per
    /// attack); anything else is judged again, keeping an earlier downgrade (Rulebook §2.2, §6.1).
    /// </summary>
    private AttackRoll Deflected(AttackRoll roll, Unit target, int bonus, bool downgraded)
    {
        if (roll.NaturalRoll == _state.Rules.AttackDieSides)
        {
            return downgraded ? roll : roll.Downgraded(); // Deflect: a natural-20 Critical becomes a Hit
        }

        var judged = roll with
        {
            Outcome = AttackResolver.Judge(roll.NaturalRoll, roll.Total, target.CurrentDefense(bonus), _state.Rules),
        };
        return downgraded ? judged.Downgraded() : judged;
    }

    /// <summary>
    /// <paramref name="target"/> takes <paramref name="amount"/> from <paramref name="source"/>. When
    /// <paramref name="absorbable"/> (a melee attack or a collision) and the target is Braced (<see cref="AbsorbsImpact"/>,
    /// Rulebook §7), the damage drops by the roll (to 0 at least) and the prevented amount becomes kinetic, after the
    /// damage. Cryo Snap is offered by the caller once the attack has resolved (<see cref="OfferCryoSnap"/>).
    /// </summary>
    internal IEnumerable<PendingReaction> TakeDamage(
        Unit source,
        Unit target,
        int amount,
        DamageType type,
        bool absorbable,
        List<IBattleEvent> events)
    {
        var prevented = 0;
        if (absorbable && amount > 0 && target.IsAlive && !target.IsObject
            && target.Conditions.SelectMany(c => c.Definition.Effects).OfType<AbsorbsImpact>().FirstOrDefault() is { } brace)
        {
            var roll = RollEvents.Roll(target.Id, RollPurpose.Absorb, brace.Reduction, _dice, events);
            prevented = Math.Min(amount, Math.Max(0, roll));
            events.Add(new DamageAbsorbed(target.Id, amount, prevented));
            amount -= prevented;
        }

        StateOps.Damage(target, amount, type, events);
        if (prevented > 0 && target.IsAlive)
        {
            StateOps.GainKinetic(_state, target, prevented, events);
        }

        if (amount > 0 && !target.IsObject)
        {
            _hurt.Add((source, target, amount)); // Reactive Salve: after effects (Rulebook §6.1)
        }

        yield break;
    }

    /// <summary>
    /// The attack or spell has resolved (Rulebook §6.1, window 3): Reactive Salve (§16) for the damage it dealt — for each
    /// unit hurt that still stands (first hurt first, its damage summed), its allies (not itself) within the effect's
    /// reach are offered it, all in one group (each reactor once). Taken: the cost, then that unit heals the effect's dice
    /// + the reactor's Might (<see cref="UnitHealed"/>); each unit is healed once.
    /// </summary>
    internal IEnumerable<PendingReaction> OfferAfterEffects(List<IBattleEvent> events)
    {
        var hurt = _hurt.GroupBy(h => h.Target.Id)
            .Select(g => (g.First().Source, g.First().Target, Amount: g.Sum(h => h.Amount))).ToList();
        _hurt.Clear();
        if (_state.Phase == BattlePhase.Ended)
        {
            yield break;
        }

        var healed = new HashSet<UnitId>();
        var offers = new List<(PendingReaction Offer, Action Apply)>();
        foreach (var (source, target, amount) in hurt.Where(h => h.Target.IsAlive))
        {
            foreach (var (reactor, spell, salve) in Offers<ReactiveSalveEffect>(target))
            {
                if (reactor.Id == target.Id || Grid.Octagonal.Distance(reactor.Position, target.Position) > salve.Reach)
                {
                    continue;
                }

                var offer = new PendingReaction(reactor.Id, spell.Id, ReactionTrigger.AllyHurt, source.Id, target.Id, amount);
                offers.Add((offer, () =>
                {
                    if (!target.IsAlive || !healed.Add(target.Id))
                    {
                        return;
                    }

                    Spend(reactor, spell, offer, events);
                    var roll = RollEvents.Roll(reactor.Id, RollPurpose.Healing, salve.Amount, _dice, events)
                        + reactor.Attributes.Might; // healing adds Might (Rulebook §2.3)
                    var after = Math.Min(target.MaxHp, target.Hp + Math.Max(0, roll));
                    events.Add(new UnitHealed(target.Id, after - target.Hp, after));
                    target.Hp = after;
                }));
            }
        }

        foreach (var pending in OfferAndApply(offers, oneEachAbility: true))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Cryo Snap (Rulebook §12, §6.1 window 3): <paramref name="source"/>'s melee attack has Hit or Grazed
    /// <paramref name="target"/> (for <paramref name="amount"/>) and resolved; a target still standing may answer — the
    /// attacker receives a chilling effect (no roll) and the target gains Heat.
    /// </summary>
    internal IEnumerable<PendingReaction> OfferCryoSnap(
        Unit source, Unit target, int amount, List<IBattleEvent> events)
    {
        if (!target.IsAlive || target.IsDowned || !source.IsAlive || source.IsObject
            || source.Faction == target.Faction || _state.Phase == BattlePhase.Ended)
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
                    Temperature.Chill(_state, source, reactor, _dice, events); // no roll
                    StateOps.GainHeat(reactor, snap.Heat, events);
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
    /// as one group (one may take it). Taken: the cost (mana), and the reactor and its allies within that range are
    /// protected for the rest of the cast (no new offer). A protected unit about to be heated becomes Wet instead and its
    /// quencher gains 1 Heat; <see cref="QuenchedLast"/> is set and the caller skips the heat.
    /// </summary>
    internal IEnumerable<PendingReaction> OfferQuench(Unit source, Unit target, List<IBattleEvent> events)
    {
        QuenchedLast = null;
        if (_quenched.TryGetValue(target.Id, out var quencher))
        {
            Protect(_state.GetUnit(quencher), target, events); // this cast's Quench covers it
            yield break;
        }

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

                Spend(reactor, spell, offer, events);
                _quenched[target.Id] = reactor.Id;
                foreach (var held in _state.Units.Where(u => u.IsAlive && !u.IsObject && u.Faction == reactor.Faction
                             && AbilityTargeting.IsInRange(spell, reactor.Position, u.Position)))
                {
                    _quenched.TryAdd(held.Id, reactor.Id); // the whole group is protected (Rulebook §13)
                }

                Protect(reactor, target, events);
            }));
        }

        foreach (var pending in OfferAndApply(offers, oneEachAbility: true))
        {
            yield return pending;
        }
    }

    /// <summary>Quench protects <paramref name="target"/> (Rulebook §13): it becomes Wet, its quencher gains 1 Heat.</summary>
    private void Protect(Unit quencher, Unit target, List<IBattleEvent> events)
    {
        Water.Soak(_state, target, quencher, events, aimed: true);
        StateOps.GainHeat(quencher, 1, events);
        QuenchedLast = target;
    }

    /// <summary>
    /// Anchor (Rulebook §11, window 2): <paramref name="source"/>'s shove, pull or slide is about to move
    /// <paramref name="mover"/> by <paramref name="cells"/> (after its conditions; nothing is offered for 0) —
    /// <paramref name="mover"/> and its allies within the spell's range of it are offered it as one group. Taken: the cost,
    /// and <see cref="AnchoredLast"/> is set; the caller skips the movement and everything that follows from it. For the
    /// rest of the cast the reactor and its allies within that range don't move either (no new offer).
    /// </summary>
    internal IEnumerable<PendingReaction> OfferAnchor(Unit source, Unit mover, int cells, List<IBattleEvent> events)
    {
        AnchoredLast = false;
        if (cells <= 0 || source.Id == mover.Id || mover.IsObject || !mover.IsAlive)
        {
            yield break;
        }

        if (_anchored.TryGetValue(mover.Id, out var holder))
        {
            events.Add(new MovementAnchored(holder, source.Id, mover.Id)); // held by this cast's Anchor
            AnchoredLast = true;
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
                _anchored[mover.Id] = reactor.Id;
                foreach (var held in _state.Units.Where(u => u.IsAlive && !u.IsObject && u.Faction == reactor.Faction
                             && AbilityTargeting.IsInRange(spell, reactor.Position, u.Position)))
                {
                    _anchored.TryAdd(held.Id, reactor.Id); // the whole group holds (Rulebook §11)
                }
            }));
        }

        foreach (var pending in OfferAndApply(offers, oneEachAbility: true))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// Jolt (Rulebook §14): an enemy is about to roll a melee attack against <paramref name="target"/> — the target alone
    /// is offered it (its cost draws a Charged, Rulebook §9.7). Taken: the cost, then the attack is lost
    /// (<see cref="AttackResult.Jolted"/>) and the attacker takes the effect's damage + the reactor's Might Electric, no
    /// roll; if it is still Charged, it is grounded.
    /// </summary>
    private IEnumerable<PendingReaction> OfferJolt(
        Unit attacker, Unit target, AttackResult result, List<IBattleEvent> events)
    {
        if (attacker.Faction == target.Faction || attacker.IsObject || target.IsObject)
        {
            yield break;
        }

        var offers = new List<(PendingReaction Offer, Action Apply)>();
        foreach (var (reactor, spell, jolt) in Offers<JoltEffect>(target, sideToo: false))
        {
            var offer = new PendingReaction(reactor.Id, spell.Id, ReactionTrigger.MeleeAttack, attacker.Id, target.Id);
            offers.Add((offer, () =>
            {
                if (result.Jolted)
                {
                    return;
                }

                Spend(reactor, spell, offer, events);
                result.Jolted = true;
                Jolt(reactor, attacker, spell, jolt, events);
            }));
        }

        foreach (var pending in OfferAndApply(offers, oneEachAbility: true))
        {
            yield return pending;
        }
    }

    /// <summary>Jolt's discharge into <paramref name="attacker"/>: the damage, then grounding if it is still Charged.</summary>
    private void Jolt(Unit reactor, Unit attacker, AbilityDefinition spell, JoltEffect jolt, List<IBattleEvent> events)
    {
        if (!attacker.IsAlive || _state.Phase == BattlePhase.Ended)
        {
            return;
        }

        var damage = RollEvents.Damage(
            reactor, attacker, RollPurpose.Damage, jolt.Damage, RollOutcome.Hit, extraDice: null, spell.DamageType,
            _dice, _state.Rules, events);
        StateOps.Damage(attacker, damage, spell.DamageType, events);
        var charged = _state.Rules.Conditions.Charged.Id;
        if (attacker.IsAlive && attacker.HasCondition(charged))
        {
            RemoveCondition(attacker, charged, events); // grounded (Rulebook §9.7)
            SpellExecutor.HeatGrounded(_state, reactor, [attacker], _dice, events);
        }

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
    /// <paramref name="attacker"/> fires a physical projectile (<paramref name="ability"/>): every condition of its with a
    /// <see cref="ProjectileChill"/> (Frost Tip) or a <see cref="ProjectileBoost"/> (Accelerated) is used up now, whatever
    /// the roll (<see cref="ConditionRemoved"/>); its cold rides on <paramref name="result"/> for <see cref="ApplyOnHit"/>
    /// (the bearer is its cause), its
    /// boost on <see cref="AttackResult.RollBonus"/> and <see cref="AttackResult.ExtraDice"/>. Nothing for other attacks.
    /// </summary>
    internal static void LoadShot(Unit attacker, AbilityDefinition ability, AttackResult result, List<IBattleEvent> events)
    {
        if (!ability.IsPhysicalProjectile)
        {
            return;
        }

        foreach (var loaded in attacker.Conditions
                     .Where(c => c.Definition.Effects.Any(e => e is ProjectileChill or ProjectileBoost))
                     .ToList())
        {
            attacker.RemoveCondition(loaded.Definition.Id);
            events.Add(new ConditionRemoved(attacker.Id, loaded.Definition.Id, loaded.Definition.Name));
            result.OnHitChill.AddRange(loaded.Definition.Effects.OfType<ProjectileChill>().Select(c => (attacker, c)));
            foreach (var boost in loaded.Definition.Effects.OfType<ProjectileBoost>())
            {
                result.RollBonus += boost.AttackBonus;
                result.ExtraDice.Add(boost.Damage);
            }
        }
    }

    /// <summary>
    /// <paramref name="attacker"/> makes a melee attack: every condition of its with a <see cref="MeleeBonusDamage"/>
    /// (Launched, Rulebook §10) is used up now, whatever the roll, and its dice join the attack's damage.
    /// </summary>
    private static void UseMeleeBonus(Unit attacker, AttackResult result, List<IBattleEvent> events)
    {
        foreach (var held in attacker.Conditions
                     .Where(c => c.Definition.Effects.Any(e => e is MeleeBonusDamage)).ToList())
        {
            attacker.RemoveCondition(held.Definition.Id);
            events.Add(new ConditionRemoved(attacker.Id, held.Definition.Id, held.Definition.Name));
            result.ExtraDice.AddRange(held.Definition.Effects.OfType<MeleeBonusDamage>().Select(m => m.Damage));
        }
    }

    /// <summary>
    /// The cold carried by the shot (Frost Tip), after the damage, if the target still stands;
    /// <paramref name="outcome"/> overrides the roll's (an object is hit without one). Frost Tip (Rulebook §12): on a Hit
    /// a chilling effect and its Heat for the bearer; on a Graze only the Graze Heat; an object gives no Heat.
    /// </summary>
    internal void ApplyOnHit(AttackResult result, Unit target, List<IBattleEvent> events, RollOutcome? outcome = null)
    {
        outcome ??= result.Roll.Outcome;
        foreach (var (causer, chill) in outcome == RollOutcome.Miss || target.IsObject ? [] : result.OnHitChill)
        {
            if (!target.IsAlive || _state.Phase == BattlePhase.Ended)
            {
                return;
            }

            var graze = outcome == RollOutcome.Graze;
            if (!graze)
            {
                Temperature.Chill(_state, target, causer, _dice, events);
            }

            StateOps.GainHeat(causer, graze ? chill.HeatOnGraze : chill.HeatOnHit, events);
        }
    }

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
            foreach (var spell in reactor.KnownSpells.Where(s => s.IsReaction))
            {
                if (spell.Spell!.Effects.OfType<TEffect>().FirstOrDefault() is { } effect
                    && reactor.IsAlive && !reactor.IsObject && reactor.CanReact
                    && !Waves.IsSilenced(_state, reactor) // Silenced, or inside a Hush (Rulebook §15)
                    && spell.Spell.Cost.Plan(reactor, _state).IsAffordable)
                {
                    yield return (reactor, spell, effect);
                }
            }
        }
    }

    /// <summary>
    /// Spends <paramref name="reactor"/>'s reaction on <paramref name="spell"/> and pays its cost.
    /// </summary>
    private CostPlan Spend(Unit reactor, AbilityDefinition spell, PendingReaction offer, List<IBattleEvent> events)
    {
        reactor.HasReaction = false;
        events.Add(new ReactionUsed(reactor.Id, spell.Id, offer.Trigger, offer.Source, offer.Target));
        var plan = spell.Spell!.Cost.Plan(reactor, _state);
        StateOps.PayCost(_state, reactor, plan, events);
        return plan;
    }
}
