namespace Crpg.Game.Input;

/// <summary>What clicks mean during a player's turn (PROJECT_SPEC §5).</summary>
public enum InputMode
{
    /// <summary>No movement left and no ability selected: hovering shows unit tooltips only.</summary>
    Idle,

    /// <summary>Default while movement remains: reachable cells tinted; click a cell to walk there.</summary>
    Move,

    /// <summary>An ability is selected: range and targets shown; click a valid target to use it.</summary>
    Targeting,
}
