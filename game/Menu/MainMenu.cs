using Crpg.Game.Battle;
using Crpg.Game.Data;
using Godot;

namespace Crpg.Game.Menu;

/// <summary>
/// The start screen: Start game / Exit game, then a list of the encounters in <see cref="EncountersFolder"/> to play.
/// A run given <c>--encounter=…</c> on the command line skips the menu the first time (headless test runs).
/// </summary>
public partial class MainMenu : Control
{
    /// <summary>Folder scanned for encounter resources (<c>.tres</c>).</summary>
    [Export] public string EncountersFolder { get; set; } = "res://content/encounters";

    /// <summary>The Start game / Exit game panel.</summary>
    [Export] public Control MainPanel { get; set; } = null!;

    /// <summary>The map-choice panel.</summary>
    [Export] public Control MapPanel { get; set; } = null!;

    /// <summary>Start game button.</summary>
    [Export] public Button StartButton { get; set; } = null!;

    /// <summary>Exit game button.</summary>
    [Export] public Button ExitButton { get; set; } = null!;

    /// <summary>Back button on the map panel.</summary>
    [Export] public Button BackButton { get; set; } = null!;

    /// <summary>Container that receives one button per encounter.</summary>
    [Export] public Container MapList { get; set; } = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        if (BattleLaunch.EncounterPath is null && RunOverrides.FromCommandLine().EncounterPath is { } fromCommandLine)
        {
            BattleLaunch.EncounterPath = fromCommandLine; // skip the menu once; coming back shows it
            CallDeferred(MethodName.OpenBattle);
            return;
        }

        StartButton.Pressed += ShowMaps;
        ExitButton.Pressed += () => GetTree().Quit();
        BackButton.Pressed += ShowMain;
        BuildMapList();
        ShowMain();
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (MapPanel.Visible && @event.IsActionPressed("ui_cancel"))
        {
            ShowMain();
            GetViewport().SetInputAsHandled();
        }
    }

    private void ShowMain()
    {
        MapPanel.Visible = false;
        MainPanel.Visible = true;
        StartButton.GrabFocus();
    }

    private void ShowMaps()
    {
        MainPanel.Visible = false;
        MapPanel.Visible = true;
        if (MapList.GetChildCount() > 0)
        {
            MapList.GetChild<Button>(0).GrabFocus();
        }
        else
        {
            BackButton.GrabFocus();
        }
    }

    private void BuildMapList()
    {
        var encounters = new List<(string Name, string Path)>();
        foreach (var file in ResourceLoader.ListDirectory(EncountersFolder))
        {
            if (!file.EndsWith(".tres", StringComparison.Ordinal))
            {
                continue;
            }

            var path = $"{EncountersFolder}/{file}";
            if (ResourceLoader.Load(path) is EncounterResource encounter)
            {
                encounters.Add((string.IsNullOrEmpty(encounter.Name) ? file : encounter.Name, path));
            }
        }

        foreach (var (name, path) in encounters.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase))
        {
            var button = new Button { Text = name, CustomMinimumSize = new Vector2(360, 0) };
            button.Pressed += () => Play(path);
            MapList.AddChild(button);
        }
    }

    private void Play(string encounterPath)
    {
        BattleLaunch.EncounterPath = encounterPath;
        OpenBattle();
    }

    private void OpenBattle()
    {
        var error = GetTree().ChangeSceneToFile(BattleLaunch.BattleScenePath);
        if (error != Error.Ok)
        {
            GD.PushError($"Could not open the battle scene: {error}");
        }
    }
}
