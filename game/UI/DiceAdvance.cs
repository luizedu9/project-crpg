namespace Crpg.Game.UI;

/// <summary>How the dice tray (<see cref="DiceTray"/>) moves on from a landed card.</summary>
public enum DiceAdvance
{
    /// <summary>After <see cref="DiceTray.HoldSeconds"/>; Space skips.</summary>
    Automatic,

    /// <summary>Only when Space is pressed (headless runs fall back to <see cref="Automatic"/>).</summary>
    WaitForKey,
}
