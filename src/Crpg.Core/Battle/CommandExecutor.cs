using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Applies already-validated commands to <see cref="BattleState"/> and records the events.</summary>
internal sealed class CommandExecutor
{
    private readonly BattleState _state;
    private readonly CommandValidator _validator;
    private readonly IDiceRoller _dice;

    internal CommandExecutor(BattleState state, CommandValidator validator, IDiceRoller dice)
    {
        _state = state;
        _validator = validator;
        _dice = dice;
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

    /// <summary>Executes a command that <see cref="CommandValidator"/> accepted.</summary>
    internal IReadOnlyList<IBattleEvent> Execute(ICommand command)
    {
        var events = new List<IBattleEvent>();
        var unit = _state.GetUnit(command.Unit);
        switch (command)
        {
            case MoveCommand move:
                Move(unit, move, events);
                break;
            case UseAbilityCommand use:
                UseAbility(unit, use, events);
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

        return events;
    }

    private void Move(Unit unit, MoveCommand move, List<IBattleEvent> events)
    {
        var path = _validator.Reachable(unit).PathTo(move.Destination);
        unit.Position = path.Destination;
        unit.Resources = unit.Resources with
        {
            MovePoints = unit.Resources.MovePoints - path.Cost,
            DiagonalParity = path.EndParity,
        };
        events.Add(new UnitMoved(unit.Id, path.Cells, path.Cost));
        var magic = _state.Rules.Magic;
        StateOps.ChangePool(
            unit, PoolKind.Kinetic, (path.Cells.Count - 1) * magic.KineticPerStep, ResourceChangeCause.Gain, events);
    }

    /// <summary>
    /// End of the round (MAGIC_SPEC §6), after the last turn and before <see cref="RoundStarted"/>: ambient objects warm
    /// and chill their neighbours (<see cref="WallRaiser"/>).
    /// </summary>
    private void EndOfRound(List<IBattleEvent> events) => WallRaiser.EndOfRound(_state, _dice, events);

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

    private void UseAbility(Unit user, UseAbilityCommand use, List<IBattleEvent> events)
    {
        var ability = user.FindAbility(use.Ability)
            ?? throw new InvalidOperationException($"Validated ability '{use.Ability}' is missing.");
        user.Resources = user.Resources with { Actions = user.Resources.Actions - 1 };
        events.Add(new AbilityUsed(user.Id, ability.Id, use.Target, ability.VisualId));
        var ammunition = SpendItems(user, ability, events);

        if (ability.IsSpell)
        {
            SpellExecutor.Cast(
                _state, user, ability, use.Target, _state.UnitAt(use.Target), _dice, events, ammunition);
            return;
        }

        if (!ability.IsAttack || _state.UnitAt(use.Target) is not { } target)
        {
            return;
        }

        if (target.IsObject)
        {
            HitObject(user, target, ability, ammunition, events);
            return;
        }

        var armor = target.ArmorClassAgainst(ability.Delivery);
        var roll = RollEvents.Attack(user, target, armor, _dice, _state.Rules, events);
        events.Add(new AttackRolled(
            user.Id, target.Id, roll.NaturalRoll, roll.Total, armor, roll.Hit, roll.Critical, ability.Delivery));
        if (!roll.Hit)
        {
            return;
        }

        StateOps.ChangePool(
            user, PoolKind.Kinetic, _state.Rules.Magic.KineticPerHit, ResourceChangeCause.Gain, events);
        var rolled = RollEvents.Damage(
            user, target, RollPurpose.Damage, ability.Damage, roll.Critical, ammunition?.BonusDamage, ability.DamageType,
            _dice, _state.Rules, events);
        var damage = ConditionRules.ModifyDamageDealt(
            user.Conditions, ability.Delivery, rolled, _state.Rules.MinimumDamageOnHit);
        StateOps.Damage(target, damage, ability.DamageType, events);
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
                    ThermalShock.Shift(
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
        unit.Resources = TurnResources.ForTurnStart(unit.Definition.Speed, _state.Rules.ActionsPerTurn);
        events.Add(new TurnStarted(unit.Id));
    }
}
