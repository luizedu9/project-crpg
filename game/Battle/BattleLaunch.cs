namespace Crpg.Game.Battle;

/// <summary>
/// The encounter picked on the main menu for the next battle scene (it survives a scene change and Restart's reload).
/// It wins over the command-line <c>--encounter</c> (the menu sets it from that override when it skips itself, so a
/// later pick on the menu is played); with neither, the battle plays the settings' encounter.
/// </summary>
public static class BattleLaunch
{
    /// <summary>The battle scene the menu opens.</summary>
    public const string BattleScenePath = "res://game/Battle/Battle.tscn";

    /// <summary>The main menu scene the battle returns to.</summary>
    public const string MenuScenePath = "res://game/Menu/MainMenu.tscn";

    /// <summary><c>res://</c> path of the chosen encounter resource; null = none chosen.</summary>
    public static string? EncounterPath { get; set; }
}
