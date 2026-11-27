using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>Read-only window on a battle for brains: state and queries, but no way to execute commands.</summary>
public sealed class AiContext
{
    private readonly BattleEngine _engine;

    /// <summary>Wraps <paramref name="engine"/> for the currently active unit.</summary>
    public AiContext(BattleEngine engine)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
    }

    /// <summary>The battle state.</summary>
    public IReadOnlyBattleState State => _engine.State;

    /// <summary>The unit whose turn it is; throws when no turn is in progress.</summary>
    public Unit Self => State.GetUnit(State.ActiveUnit ?? throw new InvalidOperationException("No active unit."));

    /// <summary>
    /// Cells the active unit can still walk to this turn keeping at least <paramref name="reserveTokens"/> action tokens
    /// (by default one, to act on arrival; Rulebook §5.2).
    /// </summary>
    public ReachableArea Reachable(int reserveTokens = 1)
    {
        var self = Self;
        return _engine.GetReachable(self.Id)
            .Filter(path => AiTactics.Walk(State, self, path.Cells).After.Tokens >= reserveTokens);
    }

    /// <summary>
    /// Cheapest paths from the active unit to every cell it could ever walk to (no movement budget, current parity,
    /// other living units blocking) — for "nearest by path cost" decisions (PROJECT_SPEC §4.8).
    /// </summary>
    public ReachableArea ReachableIgnoringBudget()
    {
        var self = Self;
        var rubble = self.RubbleMultiplier(State.Rules.Terrain.RubbleCostMultiplier);
        return new Pathfinder(State.Map, self.IgnoresGroundStates, rubble).FindReachable(
            self.Position,
            int.MaxValue,
            cell => State.UnitAt(cell) is { } other && other.Id != self.Id,
            self.Resources.DiagonalParity);
    }

    /// <summary>How many opportunity attacks the active unit would provoke walking <paramref name="path"/> (Rulebook §6.2).</summary>
    public int Provocations(IReadOnlyList<GridPos> path) => _engine.GetOpportunityThreats(Self.Id, path).Count;

    /// <summary>
    /// Validates a command without executing it. A spell the unit could only cast with HP is refused
    /// (<c>NotEnoughResources</c>): the AI never casts with HP (PROJECT_SPEC §4.8).
    /// </summary>
    public ValidationResult Validate(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command is UseAbilityCommand use && State.GetUnit(use.Unit) is var unit
            && unit.FindAbility(use.Ability)?.Spell?.Cost.Plan(unit, State).CastsWithHp == true)
        {
            return ValidationResult.Fail(ValidationReason.NotEnoughResources);
        }

        return _engine.Validate(command);
    }

    /// <summary>Cells the active unit could target with <paramref name="ability"/> right now (valid commands).</summary>
    public IReadOnlyList<GridPos> TargetCells(AbilityId ability) => _engine.GetTargetingArea(Self.Id, ability).ValidTargets;

    /// <summary>The cells an area spell would hit if the active unit cast it at <paramref name="target"/>.</summary>
    public IReadOnlyList<GridPos> AreaCells(AbilityId ability, GridPos target) =>
        _engine.GetAreaCells(Self.Id, ability, target);

    /// <summary>The cells the active unit could pick for its spell cast at <paramref name="target"/> (Flashpoint's wet cells).</summary>
    public IReadOnlyList<GridPos> ChoosableCells(AbilityId ability, GridPos target) =>
        _engine.GetChoosableCells(Self.Id, ability, target);
}
