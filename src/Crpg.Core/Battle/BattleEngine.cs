using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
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
        _validator = new CommandValidator(_state);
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

    /// <summary>
    /// Opportunity attacks moving <paramref name="unit"/> to <paramref name="destination"/> would provoke now, along the
    /// path the move takes (spec §3.9); empty when the cell is not reachable.
    /// </summary>
    public IReadOnlyList<OpportunityThreat> PreviewMove(UnitId unit, GridPos destination)
    {
        var mover = _state.GetUnit(unit);
        return _validator.Reachable(mover).TryGetPath(destination) is { } path
            ? OpportunityAttacks.Along(_state, mover, path.Cells)
            : [];
    }

    /// <summary>Opportunity attacks <paramref name="unit"/> would provoke walking <paramref name="path"/> (origin first) now.</summary>
    public IReadOnlyList<OpportunityThreat> GetOpportunityThreats(UnitId unit, IReadOnlyList<GridPos> path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return OpportunityAttacks.Along(_state, _state.GetUnit(unit), path);
    }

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

    /// <summary>Validity, LOS, hit chance, damage range and (spells) cost for using an ability on <paramref name="target"/>.</summary>
    public AbilityPreview PreviewAbility(UnitId unit, AbilityId ability, GridPos target)
    {
        var user = _state.GetUnit(unit);
        var definition = RequireAbility(user, ability);
        var validation = Validate(new UseAbilityCommand(unit, ability, target));
        var hasLos = _state.Map.Contains(target) && LineOfSight.HasLineOfSight(_state.Map, user.Position, target);
        var targetUnit = _state.UnitAt(target);
        var rolls = targetUnit is not { IsObject: true }
            && (!definition.IsSpell || (targetUnit is not null && targetUnit.Faction != user.Faction));
        var hitChance = targetUnit is null ? 0
            : rolls ? AttackResolver.HitChance(
                user.AttackBonus, targetUnit.ArmorClassAgainst(definition.Delivery), _state.Rules)
            : 1;
        var damage = DamageDice(definition);
        var extra = user.Inventory.AmmunitionFor(definition.Ammunition)?.BonusDamage;
        var rules = _state.Rules;
        return new AbilityPreview(
            validation.IsValid,
            validation.Reason,
            hasLos,
            hitChance,
            damage is { } min ? Dealt(user, definition, AttackResolver.MinDamage(min, user.DamageBonus, rules, extra)) : 0,
            damage is { } max ? Dealt(user, definition, AttackResolver.MaxDamage(max, user.DamageBonus, rules, extra)) : 0,
            PreviewCost(unit, ability));
    }

    /// <summary>For a spell, what its energy cost would take from the unit now (or why it can't); null otherwise.</summary>
    public CostPlan? PreviewCost(UnitId unit, AbilityId ability)
    {
        var user = _state.GetUnit(unit);
        return RequireAbility(user, ability).Spell?.Cost.Plan(user);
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

    /// <summary>Damage after the user's conditions (e.g. Overheated halves melee).</summary>
    private int Dealt(Unit user, AbilityDefinition ability, int damage) =>
        ConditionRules.ModifyDamageDealt(user.Conditions, ability.Delivery, damage, _state.Rules.MinimumDamageOnHit);

    private static AbilityDefinition RequireAbility(Unit unit, AbilityId ability) =>
        unit.FindAbility(ability)
        ?? throw new ArgumentException($"Unit '{unit.Id}' has no ability '{ability}'.", nameof(ability));

    /// <summary>The damage dice shown in previews: weapon damage, a spell's damage effect, or Push's collision dice.</summary>
    private static DiceExpression? DamageDice(AbilityDefinition ability) => ability.Spell is not { } spell
        ? ability.Damage
        : spell.Effects.OfType<DamageEffect>().Select(e => (DiceExpression?)e.Damage).FirstOrDefault()
            ?? spell.Effects.OfType<PushEffect>().Select(e => (DiceExpression?)e.CollisionDamage).FirstOrDefault();
}
