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

    /// <summary>Cells the active unit can still walk to this turn.</summary>
    public ReachableArea Reachable() => _engine.GetReachable(Self.Id);

    /// <summary>
    /// Cheapest paths from the active unit to every cell it could ever walk to (no movement budget, current parity,
    /// other living units blocking) — for "nearest by path cost" decisions (§3.11).
    /// </summary>
    public ReachableArea ReachableIgnoringBudget()
    {
        var self = Self;
        return new Pathfinder(State.Map).FindReachable(
            self.Position,
            int.MaxValue,
            cell => State.UnitAt(cell) is { } other && other.Id != self.Id,
            self.Resources.DiagonalParity);
    }

    /// <summary>How many opportunity attacks the active unit would provoke walking <paramref name="path"/> (spec §3.9).</summary>
    public int Provocations(IReadOnlyList<GridPos> path) => _engine.GetOpportunityThreats(Self.Id, path).Count;

    /// <summary>Validates a command without executing it.</summary>
    public ValidationResult Validate(ICommand command) => _engine.Validate(command);

    /// <summary>Cells the active unit could target with <paramref name="ability"/> right now (valid commands).</summary>
    public IReadOnlyList<GridPos> TargetCells(AbilityId ability) => _engine.GetTargetingArea(Self.Id, ability).ValidTargets;

    /// <summary>The cells an area spell would hit if the active unit cast it at <paramref name="target"/>.</summary>
    public IReadOnlyList<GridPos> AreaCells(AbilityId ability, GridPos target) =>
        _engine.GetAreaCells(Self.Id, ability, target);
}
