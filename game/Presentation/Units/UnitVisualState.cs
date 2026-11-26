namespace Crpg.Game.Presentation.Units;

/// <summary>Persistent look of a unit visual between animations (PROJECT_SPEC §7).</summary>
public enum UnitVisualState
{
    /// <summary>Default.</summary>
    Idle,

    /// <summary>Chosen by the player (M4).</summary>
    Selected,

    /// <summary>It is this unit's turn.</summary>
    ActiveTurn,

    /// <summary>De-emphasized (e.g. not targetable).</summary>
    Dimmed,
}
