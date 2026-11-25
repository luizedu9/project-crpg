using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Validation;

/// <summary>The single validator for every command, used by previews and execution alike (spec §3.9, §6.3).</summary>
internal sealed class CommandValidator
{
    private readonly BattleState _state;

    internal CommandValidator(BattleState state)
    {
        _state = state;
    }

    /// <summary>Checks <paramref name="command"/> against the current state without changing it.</summary>
    internal ValidationResult Validate(ICommand command) => command switch
    {
        null => throw new ArgumentNullException(nameof(command)),
        ReactCommand react => ValidateReact(react),
        _ when _state.Pending is not null => ValidationResult.Fail(ValidationReason.ReactionPending),
        MoveCommand move => ValidateMove(move),
        UseAbilityCommand use => ValidateAbility(use),
        EquipItemCommand equip => ValidateEquip(equip),
        UnequipItemCommand unequip => ValidateUnequip(unequip),
        UseItemCommand use => ValidateUseItem(use),
        EndTurnCommand end => ValidateActor(end.Unit, out _),
        WorldTickCommand tick => ValidateWorldTick(tick),
        _ => throw new ArgumentException($"Unknown command type {command.GetType().Name}.", nameof(command)),
    };

    /// <summary>
    /// Cells <paramref name="unit"/> can walk to with its remaining movement this turn, on the current map (Ice Walls
    /// count as walls).
    /// </summary>
    internal ReachableArea Reachable(Unit unit) => new Pathfinder(_state.Map).FindReachable(
        unit.Position,
        unit.Resources.MovePoints,
        cell => _state.UnitAt(cell) is { } other && other.Id != unit.Id,
        unit.Resources.DiagonalParity);

    private ValidationResult ValidateActor(UnitId id, out Unit unit)
    {
        unit = null!;
        if (_state.Phase == BattlePhase.NotStarted)
        {
            return ValidationResult.Fail(ValidationReason.BattleNotStarted);
        }

        if (_state.Phase == BattlePhase.Ended)
        {
            return ValidationResult.Fail(ValidationReason.BattleOver);
        }

        if (_state.FindUnit(id) is not { } found)
        {
            return ValidationResult.Fail(ValidationReason.UnknownUnit);
        }

        unit = found;
        if (!unit.IsAlive)
        {
            return ValidationResult.Fail(ValidationReason.UnitDefeated);
        }

        if (_state.Phase == BattlePhase.Exploring)
        {
            return ValidationResult.Fail(ValidationReason.NotInCombat);
        }

        return _state.ActiveUnit == id ? ValidationResult.Ok : ValidationResult.Fail(ValidationReason.NotYourTurn);
    }

    /// <summary>
    /// The actor of an equip / unequip: on its turn in combat, or any living party member while exploring (free then,
    /// PROJECT_SPEC §3.15.2).
    /// </summary>
    private ValidationResult ValidateItemActor(UnitId id, out Unit unit)
    {
        var actor = ValidateActor(id, out unit);
        return actor.Reason != ValidationReason.NotInCombat ? actor
            : unit.Faction == Faction.Player ? ValidationResult.Ok
            : ValidationResult.Fail(ValidationReason.NotInParty);
    }

    /// <summary>Whether the cost checks apply: not while exploring, where equipping is free.</summary>
    private bool PaysCosts => _state.Phase != BattlePhase.Exploring;

    /// <summary>
    /// A world tick (PROJECT_SPEC §3.15.2, §1.6): any time after <c>Start()</c> until the end, from a living party member.
    /// A <see cref="WorldTickCommand.Destination"/> only while exploring (<c>InCombat</c> otherwise): its own cell, or a
    /// free walkable cell it can reach (party members don't block it).
    /// </summary>
    private ValidationResult ValidateWorldTick(WorldTickCommand tick)
    {
        var reason = _state.Phase switch
        {
            BattlePhase.NotStarted => ValidationReason.BattleNotStarted,
            BattlePhase.Ended => ValidationReason.BattleOver,
            _ => ValidationReason.None,
        };
        if (reason != ValidationReason.None)
        {
            return ValidationResult.Fail(reason);
        }

        if (_state.FindUnit(tick.Unit) is not { } unit)
        {
            return ValidationResult.Fail(ValidationReason.UnknownUnit);
        }

        reason = !unit.IsAlive ? ValidationReason.UnitDefeated
            : unit.Faction != Faction.Player || unit.IsObject ? ValidationReason.NotInParty
            : tick.Destination is null ? ValidationReason.None
            : _state.Mode != BattleMode.Exploration || _state.IsCombatant(unit.Id) ? ValidationReason.InCombat
            : tick.Destination is not { } destination || destination == unit.Position ? ValidationReason.None
            : !_state.Map.Contains(destination) ? ValidationReason.OutsideMap
            : !_state.Map.IsWalkable(destination) ? ValidationReason.NotWalkable
            : _state.UnitAt(destination) is not null ? ValidationReason.Occupied
            : !ExplorationSteps.Reachable(_state, unit).CanReach(destination) ? ValidationReason.Unreachable
            : ValidationReason.None;
        return new ValidationResult(reason);
    }

    /// <summary>A reaction answer: only while one is pending, and only from its reactor (spec §3.9).</summary>
    private ValidationResult ValidateReact(ReactCommand react) =>
        _state.PendingGroup is not { } group ? ValidationResult.Fail(ValidationReason.NoReactionPending)
        : !group.Reactors.Contains(react.Unit) ? ValidationResult.Fail(ValidationReason.NotYourReaction)
        : react.Taken is { } taken && !group.IsValidChoice(taken) ? ValidationResult.Fail(ValidationReason.InvalidReactionChoice)
        : ValidationResult.Ok;

    private ValidationResult ValidateMove(MoveCommand move)
    {
        var actor = ValidateActor(move.Unit, out var unit);
        var destination = move.Destination;
        var reason = actor.Reason;
        if (actor.IsValid)
        {
            reason = !_state.Map.Contains(destination) ? ValidationReason.OutsideMap
                : destination == unit.Position ? ValidationReason.AlreadyThere
                : !_state.Map.IsWalkable(destination) ? ValidationReason.NotWalkable
                : _state.UnitAt(destination) is not null ? ValidationReason.Occupied
                : unit.Resources.MovePoints == 0 ? ValidationReason.NoMovementLeft
                : !Reachable(unit).CanReach(destination) ? ValidationReason.Unreachable
                : ValidationReason.None;
        }

        return new ValidationResult(reason);
    }

    private ValidationResult ValidateAbility(UseAbilityCommand use)
    {
        var actor = ValidateActor(use.Unit, out var unit);
        if (!actor.IsValid)
        {
            return actor;
        }

        if (unit.FindAbility(use.Ability) is not { } ability)
        {
            return ValidationResult.Fail(ValidationReason.UnknownAbility);
        }

        var target = use.Target;
        var bonus = ability.Cost == AbilityCost.BonusAction;
        var reason = ability.IsReaction ? ValidationReason.ReactionOnly
            : bonus && unit.Resources.BonusActions < 1 ? ValidationReason.NoBonusActionLeft
            : !bonus && unit.Resources.Actions < 1 ? ValidationReason.NoActionLeft
            : ability.Ammunition is { } ammo && !unit.Inventory.HasAmmunition(ammo) ? ValidationReason.NoAmmunition
            : ability.Delivery == Delivery.Ranged && !Conditions.ConditionRules.AllowsRangedAttacks(unit.Conditions)
                ? ValidationReason.Blinded
            : !_state.Map.Contains(target) ? ValidationReason.OutsideMap
            : !AbilityTargeting.IsInRange(ability, unit.Position, target) ? ValidationReason.OutOfRange
            : !MatchesTargetRule(unit, ability.TargetRule, target) ? ValidationReason.InvalidTarget
            : ability.RequiresLineOfSight && !LineOfSight.HasLineOfSight(_state.MapFor(ability.Delivery), unit.Position, target)
                ? ValidationReason.NoLineOfSight
            : ability.Spell is { } wall && wall.Effects.Any(e => e is Magic.WallEffect)
                && Magic.WallShape.FreeCells(_state, unit.Position, target).Count == 0 ? ValidationReason.InvalidTarget
            : ability.Spell is { } condense && condense.Effects.Any(e => e is Magic.CondenseEffect or Magic.DrawWaterEffect)
                && (!_state.Map.IsWalkable(target) || _state.IsWet(target)) ? ValidationReason.InvalidTarget
            : ability.Spell is { } strike && strike.Effects.Any(e => e is Magic.MomentumStrikeEffect)
                && OpportunityAttacks.ReactionAttack(unit) is null ? ValidationReason.NoMeleeAttack
            : ability.Spell is { TargetCondition: not null } required && _state.UnitAt(target) is { } held
                && !Magic.Lightning.MeetsTargetCondition(required, held) ? ValidationReason.TargetLacksCondition
            : ability.Spell is { } transfer && transfer.Effects.Any(e => e is Magic.ThermalTransferEffect)
                && unit.Thermal.Value == 0 ? ValidationReason.NoThermalToMove
            : ability.Spell is { } spell ? SecondTargetReason(unit, ability, spell, use) is var second
                && second != ValidationReason.None ? second : spell.Cost.Plan(unit, _state).Reason
            : ValidationReason.None;
        return new ValidationResult(reason);
    }

    /// <summary>
    /// A spell with a second target (Arc, Lodestone; MAGIC_SPEC §7.27): it must be given, inside the map, another unit
    /// than the first, in range, matching the target rule, in the caster's sight, with the spell's target condition, and
    /// in sight of the first. <see cref="ValidationReason.None"/> for other spells.
    /// </summary>
    private ValidationReason SecondTargetReason(
        Unit unit, AbilityDefinition ability, Magic.SpellDefinition spell, UseAbilityCommand use)
    {
        if (!spell.SecondTarget)
        {
            return ValidationReason.None;
        }

        if (use.SecondTarget is not { } second)
        {
            return ValidationReason.SecondTargetMissing;
        }

        return !_state.Map.Contains(second) ? ValidationReason.OutsideMap
            : second == use.Target ? ValidationReason.InvalidTarget
            : !AbilityTargeting.IsInRange(ability, unit.Position, second) ? ValidationReason.OutOfRange
            : !MatchesTargetRule(unit, ability.TargetRule, second) || _state.UnitAt(second) is not { } other
                ? ValidationReason.InvalidTarget
            : ability.RequiresLineOfSight && !LineOfSight.HasLineOfSight(_state.MapFor(ability.Delivery), unit.Position, second)
                ? ValidationReason.NoLineOfSight
            : !Magic.Lightning.MeetsTargetCondition(spell, other) ? ValidationReason.TargetLacksCondition
            : !LineOfSight.HasLineOfSight(_state.Map, use.Target, second) ? ValidationReason.TargetsOutOfSight
            : ValidationReason.None;
    }

    private ValidationResult ValidateEquip(EquipItemCommand equip)
    {
        var actor = ValidateItemActor(equip.Unit, out var unit);
        if (!actor.IsValid)
        {
            return actor;
        }

        var inventory = unit.Inventory;
        if (inventory.FindInBag(equip.ItemId) is not { } stack)
        {
            return ValidationResult.Fail(inventory.SlotOf(equip.ItemId) is null
                ? ValidationReason.ItemNotCarried
                : ValidationReason.AlreadyEquipped);
        }

        var slot = inventory.SlotFor(stack.Item, equip.Slot);
        var reason = slot is not { } s || !stack.Item.Fits(s) ? ValidationReason.WrongSlot
            : inventory.IsBlocked(s) ? ValidationReason.HandBlocked
            : EquipCostReason(unit);
        return new ValidationResult(reason);
    }

    private ValidationResult ValidateUnequip(UnequipItemCommand unequip)
    {
        var actor = ValidateItemActor(unequip.Unit, out var unit);
        if (!actor.IsValid)
        {
            return actor;
        }

        return new ValidationResult(unit.Inventory.InSlot(unequip.Slot) is null
            ? ValidationReason.SlotEmpty
            : EquipCostReason(unit));
    }

    private ValidationResult ValidateUseItem(UseItemCommand use)
    {
        var actor = ValidateActor(use.Unit, out var unit);
        if (!actor.IsValid)
        {
            return actor;
        }

        var stack = unit.Inventory.FindInBag(use.ItemId);
        var reason = stack is null
            ? unit.Inventory.SlotOf(use.ItemId) is null ? ValidationReason.ItemNotCarried : ValidationReason.AlreadyEquipped
            : stack.Item is not ConsumableDefinition item ? ValidationReason.NotUsable
            : unit.Resources.Actions < item.Cost.Actions ? ValidationReason.NoActionLeft
            : unit.Resources.BonusActions < item.Cost.BonusActions ? ValidationReason.NoBonusActionLeft
            : unit.Resources.MovePoints < item.Cost.MovePoints ? ValidationReason.NoMovementLeft
            : !item.Effects.Any(e => WouldChange(unit, e)) ? ValidationReason.NoEffect
            : ValidationReason.None;
        return new ValidationResult(reason);
    }

    /// <summary>Whether the effect would change anything on the user now (a crystal at full mana, a potion at full HP).</summary>
    private static bool WouldChange(Unit unit, ConsumableEffect effect) => effect switch
    {
        RestoreManaEffect => unit.Mana.Value < unit.Mana.Max,
        HealEffect => unit.Hp < unit.MaxHp,
        _ => throw new ArgumentOutOfRangeException(nameof(effect), effect, "Unknown consumable effect."),
    };

    /// <summary>
    /// Whether the unit can pay <c>RulesConfig.EquipBonusActionCost</c> / <c>EquipActionCost</c> / <c>EquipMoveCost</c> now.
    /// </summary>
    private ValidationReason EquipCostReason(Unit unit)
    {
        var rules = _state.Rules;
        return !PaysCosts ? ValidationReason.None
            : unit.Resources.BonusActions < rules.EquipBonusActionCost ? ValidationReason.NoBonusActionLeft
            : unit.Resources.Actions < rules.EquipActionCost ? ValidationReason.NoActionLeft
            : unit.Resources.MovePoints < rules.EquipMoveCost ? ValidationReason.NoMovementLeft
            : ValidationReason.None;
    }

    private bool MatchesTargetRule(Unit user, TargetRule rule, GridPos target)
    {
        var other = _state.UnitAt(target);
        return rule switch
        {
            TargetRule.Enemy => other is not null && other.Faction != user.Faction,
            TargetRule.Ally => other is not null && other.Faction == user.Faction && other.Id != user.Id,
            TargetRule.Self => target == user.Position,
            TargetRule.AnyUnit => other is not null,
            TargetRule.Cell => true,
            TargetRule.OtherUnit => other is not null && other.Id != user.Id,
            TargetRule.SelfOrAlly => other is not null && other.Faction == user.Faction,
            _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "Unknown target rule."),
        };
    }
}
