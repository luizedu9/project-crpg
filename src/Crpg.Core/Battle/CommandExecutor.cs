using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// Applies already-validated commands to <see cref="BattleState"/> and records the events. A command runs as an
/// iterator: when a reaction must be answered (spec §3.9) it stops with <see cref="BattleState.Pending"/> set, and a
/// <see cref="ReactCommand"/> resumes it where it stopped.
/// </summary>
internal sealed class CommandExecutor
{
    private readonly BattleState _state;
    private readonly CommandValidator _validator;
    private readonly IDiceRoller _dice;
    private readonly Reactions _reactions;
    private IEnumerator<PendingReaction>? _running;
    private List<IBattleEvent> _events = [];
    private int _reported;

    internal CommandExecutor(BattleState state, CommandValidator validator, IDiceRoller dice)
    {
        _state = state;
        _validator = validator;
        _dice = dice;
        _reactions = new Reactions(state, dice);
    }

    /// <summary>Answers reactions without pausing when it can (AI units); null = every reaction is asked.</summary>
    internal ReactionPolicy? Policy
    {
        get => _reactions.Policy;
        set => _reactions.Policy = value;
    }

    /// <summary>Rolls initiative and starts round 1 and the first turn.</summary>
    internal IReadOnlyList<IBattleEvent> Start()
    {
        var events = new List<IBattleEvent>();
        var order = TurnOrder.Roll(_state.Units, _dice, _state.Rules, events);
        _state.SetInitiative(order);
        _state.Phase = BattlePhase.InProgress;
        _state.Round = 1;
        _state.ActiveIndex = 0;
        events.Add(new BattleStarted(order));
        events.Add(new RoundStarted(1));
        StartTurn(events);
        return events;
    }

    /// <summary>
    /// Executes a command that <see cref="CommandValidator"/> accepted — or, for a <see cref="ReactCommand"/>, resumes the
    /// stopped one with that answer. Returns the events since the last stop and the reaction it now waits on, if any.
    /// </summary>
    internal (IReadOnlyList<IBattleEvent> Events, PendingReaction? Pending) Execute(ICommand command)
    {
        if (command is ReactCommand react)
        {
            _reactions.Answer = react.Use;
        }
        else
        {
            _events = [];
            _reported = 0;
            _running = Run(command, _events).GetEnumerator();
        }

        var running = _running ?? throw new InvalidOperationException("No command is waiting on a reaction.");
        var pending = running.MoveNext() ? running.Current : null;
        if (pending is null)
        {
            running.Dispose();
            _running = null;
        }

        _state.Pending = pending;
        var events = _events.Skip(_reported).ToList();
        _reported = _events.Count;
        return (events, pending);
    }

    private IEnumerable<PendingReaction> Run(ICommand command, List<IBattleEvent> events)
    {
        var unit = _state.GetUnit(command.Unit);
        switch (command)
        {
            case MoveCommand move:
                foreach (var pending in Move(unit, move, events))
                {
                    yield return pending;
                }

                break;
            case UseAbilityCommand use:
                foreach (var pending in UseAbility(unit, use, events))
                {
                    yield return pending;
                }

                break;
            case EquipItemCommand equip:
                Equip(unit, equip, events);
                break;
            case UnequipItemCommand unequip:
                PayEquipCost(unit);
                var removed = unit.Inventory.Unequip(unequip.Slot);
                events.Add(new ItemUnequipped(unit.Id, removed.Id, unequip.Slot));
                break;
            case UseItemCommand useItem:
                UseItem(unit, useItem, events);
                break;
            case EndTurnCommand:
                Decay(unit, events);
                StateOps.TickConditions(unit, events);
                events.Add(new TurnEnded(unit.Id));
                AdvanceTurn(events);
                break;
            default:
                throw new ArgumentException($"Unknown command type {command.GetType().Name}.", nameof(command));
        }

        if (command is not EndTurnCommand && _state.Phase == BattlePhase.InProgress && !unit.IsAlive
            && _state.ActiveUnit == unit.Id)
        {
            events.Add(new TurnEnded(unit.Id)); // defeated on its own turn (an opportunity attack): the turn ends
            AdvanceTurn(events);
        }
    }

    /// <summary>
    /// Walks the cheapest path. Each opportunity attack it provokes (spec §3.9) interrupts it as the unit leaves the
    /// cell: the walk so far is one <see cref="UnitMoved"/>, then the reactor is asked; if it strikes, a defeated unit
    /// stops there. Otherwise the rest of the path follows.
    /// </summary>
    private IEnumerable<PendingReaction> Move(Unit unit, MoveCommand move, List<IBattleEvent> events)
    {
        var cells = _validator.Reachable(unit).PathTo(move.Destination).Cells;
        var start = 0;
        foreach (var threat in OpportunityAttacks.Along(_state, unit, cells))
        {
            var reactor = _state.GetUnit(threat.Reactor);
            if (!reactor.IsAlive || !reactor.CanReact || reactor.FindAbility(threat.Ability) is not { } ability)
            {
                continue; // it reacted to something else on the way (Absorb Impact) or fell
            }

            Walk(unit, cells, start, threat.Step, events);
            start = threat.Step;
            foreach (var pending in _reactions.Ask(new PendingReaction(
                reactor.Id, ability.Id, ReactionTrigger.OpportunityAttack, unit.Id, unit.Id)))
            {
                yield return pending;
            }

            if (!_reactions.Answer)
            {
                continue;
            }

            foreach (var pending in OpportunityAttack(reactor, unit, ability, events))
            {
                yield return pending;
            }

            if (!unit.IsAlive || _state.Phase == BattlePhase.Ended)
            {
                yield break;
            }
        }

        Walk(unit, cells, start, cells.Count - 1, events);
    }

    /// <summary>
    /// Moves along <paramref name="cells"/> from index <paramref name="from"/> to <paramref name="to"/>, paying each step:
    /// the unit's own points first, then points from spells (Haste). Only steps paid with its own points give kinetic
    /// (MAGIC_SPEC §3).
    /// </summary>
    private void Walk(Unit unit, IReadOnlyList<GridPos> cells, int from, int to, List<IBattleEvent> events)
    {
        if (to <= from)
        {
            return;
        }

        var own = unit.Resources.MovePoints - unit.Resources.SpellMovePoints;
        var parity = unit.Resources.DiagonalParity;
        var cost = 0;
        var chargedSteps = 0;
        for (var i = from + 1; i <= to; i++)
        {
            var diagonal = Octagonal.IsDiagonal(cells[i - 1], cells[i]);
            cost += diagonal ? Octagonal.DiagonalStepCost(parity) : Octagonal.OrthogonalStepCost;
            parity = diagonal ? 1 - parity : parity;
            chargedSteps += cost <= own ? 1 : 0;
        }

        unit.Position = cells[to];
        unit.Resources = unit.Resources with
        {
            MovePoints = unit.Resources.MovePoints - cost,
            SpellMovePoints = unit.Resources.SpellMovePoints - Math.Max(0, cost - own),
            DiagonalParity = parity,
        };
        var walked = cells.Skip(from).Take(to - from + 1).ToList();
        events.Add(new UnitMoved(unit.Id, walked, cost));
        StateOps.GainKinetic(_state, unit, chargedSteps * _state.Rules.Magic.KineticPerStep, events);
        ChargeField.AfterWalk(_state, unit, walked, events);
        Water.AfterMove(_state, unit, walked, events); // wet cells soak the walker (MAGIC_SPEC §7.29)
    }

    /// <summary>
    /// <paramref name="reactor"/> spends its reaction to strike <paramref name="mover"/> with a melee attack, rolled
    /// like any weapon attack (spec §3.9).
    /// </summary>
    private IEnumerable<PendingReaction> OpportunityAttack(
        Unit reactor, Unit mover, AbilityDefinition ability, List<IBattleEvent> events)
    {
        reactor.HasReaction = false;
        events.Add(new OpportunityAttackMade(reactor.Id, mover.Id, ability.Id));
        events.Add(new AbilityUsed(reactor.Id, ability.Id, mover.Position, ability.VisualId));
        return WeaponAttack(reactor, mover, ability, ammunition: null, events);
    }

    /// <summary>
    /// End of the round (MAGIC_SPEC §6), after the last turn and before <see cref="RoundStarted"/>: ambient objects warm
    /// and chill their neighbours (<see cref="WallRaiser"/>).
    /// </summary>
    private void EndOfRound(List<IBattleEvent> events)
    {
        Water.EndOfRound(_state, events); // steam clears (MAGIC_SPEC §7.29)
        WallRaiser.EndOfRound(_state, _dice, events);
    }

    /// <summary>
    /// End of the unit's own turn (MAGIC_SPEC §6): kinetic / divisor, thermal one step toward 0 (mana does not
    /// regenerate).
    /// </summary>
    private void Decay(Unit unit, List<IBattleEvent> events)
    {
        var magic = _state.Rules.Magic;
        StateOps.SetPool(
            unit,
            PoolKind.Kinetic,
            unit.Kinetic.WithValue(unit.Kinetic.Value / magic.KineticDecayDivisor),
            ResourceChangeCause.Decay,
            events);
        var thermal = unit.Thermal.Value;
        var step = Math.Min(Math.Abs(thermal), magic.ThermalDecayPerTurn) * -Math.Sign(thermal);
        StateOps.ChangePool(unit, PoolKind.Thermal, step, ResourceChangeCause.Decay, events);
    }

    private void Equip(Unit unit, EquipItemCommand equip, List<IBattleEvent> events)
    {
        var inventory = unit.Inventory;
        var stack = inventory.FindInBag(equip.ItemId)
            ?? throw new InvalidOperationException($"Validated item '{equip.ItemId}' is missing.");
        var slot = inventory.SlotFor(stack.Item, equip.Slot)
            ?? throw new InvalidOperationException($"Validated item '{equip.ItemId}' has no slot.");
        PayEquipCost(unit);
        foreach (var displaced in inventory.Equip(stack.Id, slot))
        {
            events.Add(new ItemUnequipped(unit.Id, displaced.Stack.Id, displaced.Slot));
        }

        events.Add(new ItemEquipped(unit.Id, stack.Id, slot));
    }

    /// <summary>
    /// A consumable (spec §3.12): pays its cost, spends one from the bag, then applies its effects to the user (dice
    /// rolled, capped at max mana / max HP).
    /// </summary>
    private void UseItem(Unit unit, UseItemCommand use, List<IBattleEvent> events)
    {
        var item = (ConsumableDefinition)(unit.Inventory.FindInBag(use.ItemId)?.Item
            ?? throw new InvalidOperationException($"Validated item '{use.ItemId}' is missing."));
        unit.Resources = unit.Resources with
        {
            Actions = unit.Resources.Actions - item.Cost.Actions,
            MovePoints = unit.Resources.MovePoints - item.Cost.MovePoints,
            BonusActions = unit.Resources.BonusActions - item.Cost.BonusActions,
        };
        var remaining = unit.Inventory.ConsumeFromBag(item.Id);
        events.Add(new ItemUsed(unit.Id, item.Id, remaining));
        foreach (var effect in item.Effects)
        {
            switch (effect)
            {
                case RestoreManaEffect restore:
                    var mana = RollEvents.Roll(unit.Id, RollPurpose.ManaRestore, restore.Mana, _dice, events);
                    StateOps.ChangePool(unit, PoolKind.Mana, mana, ResourceChangeCause.Item, events);
                    break;
                case HealEffect heal:
                    var healed = RollEvents.Roll(unit.Id, RollPurpose.Healing, heal.Amount, _dice, events);
                    var hpAfter = Math.Min(unit.MaxHp, unit.Hp + healed);
                    events.Add(new UnitHealed(unit.Id, hpAfter - unit.Hp, hpAfter));
                    unit.Hp = hpAfter;
                    break;
                default:
                    throw new InvalidOperationException($"Unknown consumable effect {effect.GetType().Name}.");
            }
        }
    }

    private void PayEquipCost(Unit unit) => unit.Resources = unit.Resources with
    {
        Actions = unit.Resources.Actions - _state.Rules.EquipActionCost,
        MovePoints = unit.Resources.MovePoints - _state.Rules.EquipMoveCost,
        BonusActions = unit.Resources.BonusActions - _state.Rules.EquipBonusActionCost,
    };

    /// <summary>
    /// Spends what the ability uses up (spec §3.12, §4), hit or miss: a thrown weapon leaves the right hand and
    /// the inventory; an ammunition user spends one from the Ammunition slot. Returns the ammunition spent, if any.
    /// </summary>
    private static AmmunitionDefinition? SpendItems(Unit user, AbilityDefinition ability, List<IBattleEvent> events)
    {
        var inventory = user.Inventory;
        if (ability.ConsumesWeapon && inventory.Weapon is { } weapon && weapon.Abilities.Contains(ability))
        {
            var left = inventory.Consume(EquipmentSlot.RightHand);
            events.Add(new ItemConsumed(user.Id, weapon.Id, EquipmentSlot.RightHand, left));
        }

        if (inventory.AmmunitionFor(ability.Ammunition) is not { } ammo)
        {
            return null;
        }

        var remaining = inventory.Consume(EquipmentSlot.Ammunition);
        events.Add(new ItemConsumed(user.Id, ammo.Id, EquipmentSlot.Ammunition, remaining));
        return ammo;
    }

    private IEnumerable<PendingReaction> UseAbility(Unit user, UseAbilityCommand use, List<IBattleEvent> events)
    {
        var ability = user.FindAbility(use.Ability)
            ?? throw new InvalidOperationException($"Validated ability '{use.Ability}' is missing.");
        user.Resources = ability.Cost == AbilityCost.BonusAction
            ? user.Resources with { BonusActions = user.Resources.BonusActions - 1 }
            : user.Resources with { Actions = user.Resources.Actions - 1 };
        events.Add(new AbilityUsed(user.Id, ability.Id, use.Target, ability.VisualId));
        var ammunition = SpendItems(user, ability, events);

        if (ability.IsSpell)
        {
            foreach (var pending in SpellExecutor.Cast(
                _state, _reactions, user, ability, use.Target, _state.UnitAt(use.Target), _dice, events, ammunition,
                use.SecondTarget is { } second ? _state.UnitAt(second) : null))
            {
                yield return pending;
            }

            yield break;
        }

        if (!ability.IsAttack || _state.UnitAt(use.Target) is not { } target)
        {
            yield break;
        }

        if (target.IsObject)
        {
            HitObject(user, target, ability, ammunition, events);
            yield break;
        }

        foreach (var pending in WeaponAttack(user, target, ability, ammunition, events))
        {
            yield return pending;
        }
    }

    /// <summary>
    /// A weapon or innate attack on a unit: to-hit roll (with its reactions: Accelerate Shot, Deflect), kinetic and
    /// damage on a hit (Absorb Impact for melee), ammunition effects, defeats.
    /// </summary>
    private IEnumerable<PendingReaction> WeaponAttack(
        Unit user, Unit target, AbilityDefinition ability, AmmunitionDefinition? ammunition, List<IBattleEvent> events)
    {
        var armor = target.ArmorClassAgainst(ability.Delivery);
        var attack = new AttackResult();
        foreach (var pending in _reactions.RollAttack(user, target, ability, armor, attack, events))
        {
            yield return pending;
        }

        var roll = attack.Roll;
        if (!roll.Hit)
        {
            yield break;
        }

        StateOps.GainKinetic(_state, user, _state.Rules.Magic.KineticPerHit, events);
        var extra = new List<DiceExpression>();
        if (ammunition?.BonusDamage is { } shot)
        {
            extra.Add(shot);
        }

        extra.AddRange(attack.ExtraDice);
        var rolled = RollEvents.Damage(
            user, target, RollPurpose.Damage, ability.Damage, roll.Critical, extra, 0, ability.DamageType,
            _dice, _state.Rules, events);
        var damage = ConditionRules.ModifyDamageDealt(
            user.Conditions, ability.Delivery, rolled, _state.Rules.MinimumDamageOnHit);
        var melee = ability.Delivery == Delivery.Melee;
        foreach (var pending in _reactions.TakeDamage(
            user, target, damage, ability.DamageType, melee, events, meleeHit: melee))
        {
            yield return pending;
        }

        _reactions.ApplyOnHit(attack, target, events); // Heat Arrows
        if (ammunition is not null && target.IsAlive)
        {
            ApplyOnHit(user, target, ammunition, events);
        }

        StateOps.ResolveDefeats(_state, [target], events);
    }

    /// <summary>
    /// A weapon attack on an ambient object (MAGIC_SPEC §7.5): it can't dodge, so no roll (never critical) and no
    /// kinetic for the attacker; the damage and the ammunition's on-hit effects (a Fire Arrow's heat) apply.
    /// </summary>
    private void HitObject(
        Unit user, Unit target, AbilityDefinition ability, AmmunitionDefinition? ammunition, List<IBattleEvent> events)
    {
        var rolled = RollEvents.Damage(
            user, target, RollPurpose.Damage, ability.Damage, critical: false, ammunition?.BonusDamage,
            ability.DamageType, _dice, _state.Rules, events);
        var damage = ConditionRules.ModifyDamageDealt(
            user.Conditions, ability.Delivery, rolled, _state.Rules.MinimumDamageOnHit);
        StateOps.Damage(target, damage, ability.DamageType, events);
        if (ammunition is not null && target.IsAlive)
        {
            ApplyOnHit(user, target, ammunition, events);
        }

        StateOps.ResolveDefeats(_state, [target], events);
    }

    /// <summary>The ammunition's on-hit effects, after the damage (spec §3.12); the shooter causes them.</summary>
    private void ApplyOnHit(Unit user, Unit target, AmmunitionDefinition ammunition, List<IBattleEvent> events)
    {
        foreach (var effect in ammunition.OnHit)
        {
            switch (effect)
            {
                case ThermalEffect thermal:
                    Water.ThermalHit(
                        _state, target, thermal.TargetDelta, ResourceChangeCause.Transfer, user, _dice, events);
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Ammunition '{ammunition.Id}' has an unsupported on-hit effect {effect.GetType().Name}.");
            }
        }
    }

    private void AdvanceTurn(List<IBattleEvent> events)
    {
        var active = _state.GetUnit(_state.Initiative[_state.ActiveIndex]);
        active.Resources = TurnResources.None;
        var count = _state.Initiative.Count;
        for (var step = 1; step <= count; step++)
        {
            if (_state.ActiveIndex + step == count)
            {
                EndOfRound(events);
                if (_state.Phase == BattlePhase.Ended)
                {
                    return; // a round-end overload defeated the last unit of a side
                }

                _state.Round++;
                events.Add(new RoundStarted(_state.Round));
            }

            var index = (_state.ActiveIndex + step) % count;
            if (_state.GetUnit(_state.Initiative[index]).IsAlive)
            {
                _state.ActiveIndex = index;
                StartTurn(events);
                return;
            }
        }

        throw new InvalidOperationException("No living unit to take the next turn.");
    }

    private void StartTurn(List<IBattleEvent> events)
    {
        var unit = _state.GetUnit(_state.Initiative[_state.ActiveIndex]);
        unit.Resources = TurnResources.ForTurnStart(
            ConditionRules.ModifySpeed(unit.Conditions, unit.Definition.Speed),
            _state.Rules.ActionsPerTurn,
            _state.Rules.BonusActionsPerTurn);
        unit.HasReaction = true;
        events.Add(new TurnStarted(unit.Id));
        ChargeField.StartOfTurn(_state, unit, events); // Magnetic Aura (MAGIC_SPEC §7.24)
        Water.StartOfTurn(_state, unit, events); // standing in water (MAGIC_SPEC §7.29)
    }
}
