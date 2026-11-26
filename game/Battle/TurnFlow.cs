using Crpg.Core.Battle;
using Crpg.Core.Units;

namespace Crpg.Game.Battle;

/// <summary>The controller's state machine (PROJECT_SPEC §3.5). Holds no timing; only decides what happens next.</summary>
public sealed class TurnFlow
{
    /// <summary>Current state.</summary>
    public TurnFlowState State { get; private set; } = TurnFlowState.Presenting;

    /// <summary>Enters <see cref="TurnFlowState.Presenting"/>.</summary>
    public void BeginPresenting() => State = TurnFlowState.Presenting;

    /// <summary>
    /// From <see cref="TurnFlowState.NextDecision"/>: Ended if the battle is over, AwaitingPlayerInput for a player
    /// unit when players are human, otherwise AiThinking; Exploring outside combat (PROJECT_SPEC §4.7).
    /// </summary>
    public TurnFlowState Decide(IReadOnlyBattleState battle, bool playersAreAi)
    {
        ArgumentNullException.ThrowIfNull(battle);
        State = TurnFlowState.NextDecision;
        if (battle.Phase == BattlePhase.Ended)
        {
            return State = TurnFlowState.Ended;
        }

        if (battle.Phase == BattlePhase.Exploring)
        {
            return State = TurnFlowState.Exploring;
        }

        var active = battle.GetUnit(battle.ActiveUnit ?? throw new InvalidOperationException("Battle has no active unit."));
        State = active.Faction == Faction.Player && !playersAreAi
            ? TurnFlowState.AwaitingPlayerInput
            : TurnFlowState.AiThinking;
        return State;
    }
}
