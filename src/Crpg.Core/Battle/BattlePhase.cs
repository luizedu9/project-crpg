namespace Crpg.Core.Battle;

/// <summary>Lifecycle of a battle.</summary>
public enum BattlePhase
{
    /// <summary>Created; <c>Start()</c> not yet called.</summary>
    NotStarted,

    /// <summary>Turns are being played.</summary>
    InProgress,

    /// <summary>One faction has no living units.</summary>
    Ended,
}
