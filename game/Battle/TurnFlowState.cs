namespace Crpg.Game.Battle;

/// <summary>States of the controller's turn flow (spec §6.5).</summary>
public enum TurnFlowState
{
    /// <summary>Events are being animated; input is disabled.</summary>
    Presenting,

    /// <summary>Deciding who acts next.</summary>
    NextDecision,

    /// <summary>Waiting for the player to issue a command (M4).</summary>
    AwaitingPlayerInput,

    /// <summary>An AI brain is choosing a command.</summary>
    AiThinking,

    /// <summary>Out of combat: the party explores (EXPLORATION_SPEC §1.2).</summary>
    Exploring,

    /// <summary>The battle has a winner.</summary>
    Ended,
}
