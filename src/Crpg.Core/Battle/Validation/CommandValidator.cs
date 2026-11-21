using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Validation;

/// <summary>The single validator for every command, used by previews and execution alike (spec §3.9, §6.3).</summary>
internal sealed class CommandValidator
{
    private readonly BattleState _state;
    private readonly Pathfinder _pathfinder;

    internal CommandValidator(BattleState state, Pathfinder pathfinder)
    {
        _state = state;
        _pathfinder = pathfinder;
    }

    /// <summary>Checks <paramref name="command"/> against the current state without changing it.</summary>
    internal ValidationResult Validate(ICommand command) => command switch
    {
        MoveCommand move => ValidateMove(move),
        UseAbilityCommand use => ValidateAbility(use),
        EquipWeaponCommand equip => ValidateEquip(equip),
        EndTurnCommand end => ValidateActor(end.Unit, out _),
        null => throw new ArgumentNullException(nameof(command)),
        _ => throw new ArgumentException($"Unknown command type {command.GetType().Name}.", nameof(command)),
    };

    /// <summary>Cells <paramref name="unit"/> can walk to with its remaining movement this turn.</summary>
    internal ReachableArea Reachable(Unit unit) => _pathfinder.FindReachable(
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

        return _state.ActiveUnit == id ? ValidationResult.Ok : ValidationResult.Fail(ValidationReason.NotYourTurn);
    }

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

        var ability = unit.FindAbility(use.Ability);
        var target = use.Target;
        var reason = ability is null ? ValidationReason.UnknownAbility
            : unit.Resources.Actions < 1 ? ValidationReason.NoActionLeft
            : !_state.Map.Contains(target) ? ValidationReason.OutsideMap
            : !AbilityTargeting.IsInRange(ability, unit.Position, target) ? ValidationReason.OutOfRange
            : !MatchesTargetRule(unit, ability.TargetRule, target) ? ValidationReason.InvalidTarget
            : ability.RequiresLineOfSight && !LineOfSight.HasLineOfSight(_state.Map, unit.Position, target)
                ? ValidationReason.NoLineOfSight
            : ability.Spell is { } spell ? spell.Cost.Plan(unit).Reason
            : ValidationReason.None;
        return new ValidationResult(reason);
    }

    private ValidationResult ValidateEquip(EquipWeaponCommand equip)
    {
        var actor = ValidateActor(equip.Unit, out var unit);
        if (!actor.IsValid)
        {
            return actor;
        }

        var rules = _state.Rules;
        var reason = unit.FindWeapon(equip.WeaponId) is null ? ValidationReason.WeaponNotCarried
            : unit.EquippedWeapon?.Id == equip.WeaponId ? ValidationReason.AlreadyEquipped
            : unit.Resources.Actions < rules.EquipActionCost ? ValidationReason.NoActionLeft
            : unit.Resources.MovePoints < rules.EquipMoveCost ? ValidationReason.NoMovementLeft
            : ValidationReason.None;
        return new ValidationResult(reason);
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
            _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "Unknown target rule."),
        };
    }
}
