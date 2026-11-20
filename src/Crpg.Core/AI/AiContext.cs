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

    /// <summary>Validates a command without executing it.</summary>
    public ValidationResult Validate(ICommand command) => _engine.Validate(command);
}
