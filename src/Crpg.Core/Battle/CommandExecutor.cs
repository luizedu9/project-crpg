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
        var order = TurnOrder.Roll(_state.Units, _dice, _state.Rules);
        _state.SetInitiative(order);
        _state.Phase = BattlePhase.InProgress;
        _state.Round = 1;
        _state.ActiveIndex = 0;
        var events = new List<IBattleEvent> { new BattleStarted(order), new RoundStarted(1) };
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
            case EndTurnCommand:
                EndOfTurnDecay(unit, events);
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

    /// <summary>MAGIC_SPEC §6: kinetic / divisor, thermal one step toward 0 (mana does not regenerate).</summary>
    private void EndOfTurnDecay(Unit unit, List<IBattleEvent> events)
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

    private void PayEquipCost(Unit unit) => unit.Resources = unit.Resources with
    {
        Actions = unit.Resources.Actions - _state.Rules.EquipActionCost,
        MovePoints = unit.Resources.MovePoints - _state.Rules.EquipMoveCost,
    };

    /// <summary>
    /// Spends what the ability uses up (INVENTORY_SPEC §3, §4), hit or miss: a thrown weapon leaves the right hand and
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

        if (ability.Ammunition is null || inventory.Ammunition?.Item is not AmmunitionDefinition ammo)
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
            SpellExecutor.Cast(_state, user, ability, _state.UnitAt(use.Target), _dice, events);
            return;
        }

        if (!ability.IsAttack || _state.UnitAt(use.Target) is not { } target)
        {
            return;
        }

        var armor = target.ArmorClassAgainst(ability.Delivery);
        var outcome = AttackResolver.Resolve(ability, user.AttackBonus, user.DamageBonus, armor, _dice, _state.Rules);
        events.Add(new AttackRolled(
            user.Id, target.Id, outcome.NaturalRoll, outcome.Total, armor, outcome.Hit, outcome.Critical, ability.Delivery));
        if (!outcome.Hit)
        {
            return;
        }

        StateOps.ChangePool(
            user, PoolKind.Kinetic, _state.Rules.Magic.KineticPerHit, ResourceChangeCause.Gain, events);
        var damage = ConditionRules.ModifyDamageDealt(
            user.Conditions, ability.Delivery, outcome.Damage, _state.Rules.MinimumDamageOnHit);
        StateOps.Damage(target, damage, ability.DamageType, events);
        if (ammunition is not null && target.IsAlive)
        {
            ApplyOnHit(user, target, ammunition, events);
        }

        StateOps.ResolveDefeats(_state, [target], events);
    }

    /// <summary>The ammunition's on-hit effects, after the damage (INVENTORY_SPEC §4.2); the shooter causes them.</summary>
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
