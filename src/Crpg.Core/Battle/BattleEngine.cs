using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// The Core public API (spec §6.3): queries are pure; commands are the only way to change state, are
/// validated first, and return ordered events. Synchronous and instant.
/// </summary>
public sealed class BattleEngine
{
    private readonly BattleState _state;
    private readonly CommandValidator _validator;
    private readonly CommandExecutor _executor;

    /// <summary>Creates a battle; throws <see cref="ArgumentException"/> on a malformed setup.</summary>
    public BattleEngine(BattleSetup setup, IDiceRoller dice)
    {
        ArgumentNullException.ThrowIfNull(dice);
        _state = new BattleState(setup);
        _validator = new CommandValidator(_state, new Pathfinder(_state.Map));
        _executor = new CommandExecutor(_state, _validator, dice);
    }

    /// <summary>Read-only view for UI and AI.</summary>
    public IReadOnlyBattleState State => _state;

    /// <summary>Rolls initiative and starts the first turn; throws if already started.</summary>
    public IReadOnlyList<IBattleEvent> Start()
    {
        if (_state.Phase != BattlePhase.NotStarted)
        {
            throw new InvalidOperationException("The battle has already started.");
        }

        return _executor.Start();
    }

    /// <summary>Cells <paramref name="unit"/> can walk to with its remaining movement, with costs and paths.</summary>
    public ReachableArea GetReachable(UnitId unit) => _validator.Reachable(_state.GetUnit(unit));

    /// <summary>Every cell within the ability's range from the unit (LOS not applied; see <see cref="PreviewAbility"/>).</summary>
    public IReadOnlyList<GridPos> GetAbilityRangeCells(UnitId unit, AbilityId ability)
    {
        var user = _state.GetUnit(unit);
        return AbilityTargeting.RangeCells(_state.Map, RequireAbility(user, ability), user.Position);
    }

    /// <summary>Range cells split by line of sight, plus the cells that are valid targets right now.</summary>
    public TargetingArea GetTargetingArea(UnitId unit, AbilityId ability)
    {
        var user = _state.GetUnit(unit);
        var definition = RequireAbility(user, ability);
        var cells = AbilityTargeting.RangeCells(_state.Map, definition, user.Position);
        var visible = cells
            .Where(c => !definition.RequiresLineOfSight || LineOfSight.HasLineOfSight(_state.Map, user.Position, c))
            .ToList();
        var blocked = cells.Except(visible).ToList();
        var valid = cells.Where(c => Validate(new UseAbilityCommand(unit, ability, c)).IsValid).ToList();
        return new TargetingArea(visible, blocked, valid);
    }

    /// <summary>Validity, LOS, hit chance and damage range for using an ability on <paramref name="target"/>.</summary>
    public AbilityPreview PreviewAbility(UnitId unit, AbilityId ability, GridPos target)
    {
        var user = _state.GetUnit(unit);
        var definition = RequireAbility(user, ability);
        var validation = Validate(new UseAbilityCommand(unit, ability, target));
        var hasLos = _state.Map.Contains(target) && LineOfSight.HasLineOfSight(_state.Map, user.Position, target);
        var hitChance = _state.UnitAt(target) is { } targetUnit
            ? AttackResolver.HitChance(definition.AttackBonus, targetUnit.ArmorClass, _state.Rules)
            : 0;
        return new AbilityPreview(
            validation.IsValid,
            validation.Reason,
            hasLos,
            hitChance,
            AttackResolver.MinDamage(definition.Damage, _state.Rules),
            AttackResolver.MaxDamage(definition.Damage, _state.Rules));
    }

    /// <summary>Checks a command without changing anything.</summary>
    public ValidationResult Validate(ICommand command) => _validator.Validate(command);

    /// <summary>Validates then executes: rejected commands change nothing and spend nothing.</summary>
    public CommandResult Execute(ICommand command)
    {
        var validation = _validator.Validate(command);
        return validation.IsValid
            ? CommandResult.Accepted(_executor.Execute(command))
            : CommandResult.Rejected(validation.Reason);
    }

    private static AbilityDefinition RequireAbility(Unit unit, AbilityId ability) =>
        unit.FindAbility(ability)
        ?? throw new ArgumentException($"Unit '{unit.Id}' has no ability '{ability}'.", nameof(ability));
}
