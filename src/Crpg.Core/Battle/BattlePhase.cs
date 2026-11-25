namespace Crpg.Core.Battle;

/// <summary>Lifecycle of a battle.</summary>
public enum BattlePhase
{
    /// <summary>Created; <c>Start()</c> not yet called.</summary>
    NotStarted,

    /// <summary>Turns are being played (a combat).</summary>
    InProgress,

    /// <summary>Out of combat: the party walks freely, no turns (EXPLORATION_SPEC §1.2).</summary>
    Exploring,

    /// <summary>One faction has no living units.</summary>
    Ended,
}
