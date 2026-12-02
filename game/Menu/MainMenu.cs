using Crpg.Game.Battle;
using Crpg.Game.Data;
using Godot;

namespace Crpg.Game.Menu;

/// <summary>
/// The start screen: Campaign (Rulebook §18: the forest road, the Ruined Village, the chapel crypt), Select map (the
/// campaign's parts — each starts the campaign at that map — then the encounters in <see cref="EncountersFolder"/>) and
/// Exit game. A run given <c>--encounter=…</c> or <c>--campaign</c> on the command line skips the menu the first time
/// (headless test runs).
/// </summary>
public partial class MainMenu : Control
{
    /// <summary>Folder scanned for encounter resources (<c>.tres</c>).</summary>
    [Export] public string EncountersFolder { get; set; } = "res://content/encounters";

    /// <summary>The Campaign / Select map / Exit game panel.</summary>
    [Export] public Control MainPanel { get; set; } = null!;

    /// <summary>The map-choice panel.</summary>
    [Export] public Control MapPanel { get; set; } = null!;

    private static bool _commandLineUsed;

    /// <summary>Campaign button.</summary>
    [Export] public Button CampaignButton { get; set; } = null!;

    /// <summary>Select map button (opens the map list).</summary>
    [Export] public Button StartButton { get; set; } = null!;

    /// <summary>Exit game button.</summary>
    [Export] public Button ExitButton { get; set; } = null!;

    /// <summary>Back button on the map panel.</summary>
    [Export] public Button BackButton { get; set; } = null!;

    /// <summary>Container that receives one button per campaign part and per encounter.</summary>
    [Export] public Container MapList { get; set; } = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        var overrides = RunOverrides.FromCommandLine();
        if (!_commandLineUsed && (overrides.Campaign || overrides.EncounterPath is not null))
        {
            _commandLineUsed = true; // skip the menu once; coming back shows it
            if (overrides.Campaign)
            {
                Campaign.Begin(overrides.EncounterPath ?? Campaign.StartPath);
            }
            else
            {
                BattleLaunch.EncounterPath = overrides.EncounterPath;
            }

            CallDeferred(MethodName.OpenBattle);
            return;
        }

        CampaignButton.Pressed += () => StartCampaign(Campaign.StartPath);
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
        CampaignButton.GrabFocus();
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
        for (var i = 0; i < Campaign.Parts.Count; i++)
        {
            var path = Campaign.Parts[i];
            var name = ResourceLoader.Load(path) is EncounterResource { Name: { Length: > 0 } n } ? n : path.GetFile();
            AddMapButton($"Part {i + 1} - {name}", () => StartCampaign(path));
        }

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
            AddMapButton(name, () => Play(path));
        }
    }

    private void AddMapButton(string text, Action pressed)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(360, 0) };
        button.Pressed += pressed;
        MapList.AddChild(button);
    }

    private void Play(string encounterPath)
    {
        Campaign.End();
        BattleLaunch.EncounterPath = encounterPath;
        OpenBattle();
    }

    private void StartCampaign(string startPath)
    {
        Campaign.Begin(startPath);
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
