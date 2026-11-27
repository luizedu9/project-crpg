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
    private (int Key, ReachableArea Area)? _planned;
    private (int Key, ReachableArea Area)? _walkable;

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
    /// other living units blocking) — for "nearest by path cost" decisions (PROJECT_SPEC §4.8). Hazards steer them: each
    /// burning cell entered costs <see cref="AiTactics.BurningPenalty"/> more (Rulebook §4.9; not for a unit that ignores
    /// ground states), so these costs are movement points plus that penalty. Cached until the board changes.
    /// </summary>
    public ReachableArea ReachableIgnoringBudget()
    {
        var self = Self;
        var key = BoardKey();
        if (_planned is { } cached && cached.Key == key)
        {
            return cached.Area;
        }

        var rubble = self.RubbleMultiplier(State.Rules.Terrain.RubbleCostMultiplier);
        var ground = State.Ground;
        Func<GridPos, int>? hazard = self.IgnoresGroundStates
            ? null
            : cell => ground.Has(cell, Terrain.GroundState.Burning) ? AiTactics.BurningPenalty : 0;
        var area = new Pathfinder(State.Map, self.IgnoresGroundStates, rubble, hazard).FindReachable(
            self.Position,
            int.MaxValue,
            cell => State.UnitAt(cell) is { } other && other.Id != self.Id,
            self.Resources.DiagonalParity);
        _planned = (key, area);
        return area;
    }

    /// <summary>The path a <c>MoveCommand</c> to <paramref name="destination"/> would walk now (null = can't).</summary>
    public GridPath? WalkPath(GridPos destination)
    {
        var key = BoardKey();
        if (_walkable is not { } cached || cached.Key != key)
        {
            _walkable = (key, _engine.GetReachable(Self.Id));
        }

        return _walkable.Value.Area.TryGetPath(destination);
    }

    /// <summary>Everything the cached areas depend on: whose turn, its movement left, the units' cells, the ground.</summary>
    private int BoardKey()
    {
        var hash = new HashCode();
        hash.Add(State.ActiveUnit);
        hash.Add(Self.Resources);
        hash.Add(Self.Conditions.Count);
        hash.Add(State.Ground.Version);
        foreach (var unit in State.Units)
        {
            hash.Add(unit.Id);
            hash.Add(unit.Position);
            hash.Add(unit.IsAlive);
        }

        return hash.ToHashCode();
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

    /// <summary>
    /// The chances (0..1) that the active unit's <paramref name="ability"/> Hits (or Crits) and Grazes
    /// <paramref name="target"/> now — as part of an area when <paramref name="inArea"/> (Rulebook §2.2, §2.4); (1, 0)
    /// when it isn't rolled against.
    /// </summary>
    public (double Hit, double Graze) Odds(AbilityDefinition ability, Unit target, bool inArea) =>
        BattleEngine.Odds(State.Rules, Self, target, ability, inArea);

    /// <summary>The previewed average non-critical damage of the active unit's ability on <paramref name="target"/> (Momentum Strike).</summary>
    public double PreviewAverageDamage(AbilityDefinition ability, GridPos target)
    {
        ArgumentNullException.ThrowIfNull(ability);
        var preview = _engine.PreviewAbility(Self.Id, ability.Id, target);
        return (preview.MinDamage + preview.MaxDamage) / 2.0;
    }

    /// <summary>The cells the active unit could pick for its spell cast at <paramref name="target"/> (Flashpoint's wet cells).</summary>
    public IReadOnlyList<GridPos> ChoosableCells(AbilityId ability, GridPos target) =>
        _engine.GetChoosableCells(Self.Id, ability, target);
}
