using Crpg.Game.Battle;
using Crpg.Game.Data;
using Godot;

namespace Crpg.Game.Menu;

/// <summary>
/// The start screen: Campaign (Rulebook §18: the forest road, the Ruined Village, the chapel crypt), Load game (the save
/// slots in place of the main panel, PROJECT_SPEC §4.11; disabled with no save), Select map (the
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

    /// <summary>The width every load row's thumbnail is drawn at (the height follows its aspect).</summary>
    private const int ThumbnailWidth = 120;

    /// <summary>Campaign button.</summary>
    [Export] public Button CampaignButton { get; set; } = null!;

    /// <summary>Load game button (shows the load panel, PROJECT_SPEC §4.11).</summary>
    [Export] public Button LoadButton { get; set; } = null!;

    /// <summary>The load panel: one button per save slot.</summary>
    [Export] public Control LoadPanel { get; set; } = null!;

    /// <summary>Container that receives one button per save slot.</summary>
    [Export] public Container LoadList { get; set; } = null!;

    /// <summary>Why the chosen save couldn't be loaded (hidden otherwise).</summary>
    [Export] public Label LoadMessage { get; set; } = null!;

    /// <summary>Back button on the load panel.</summary>
    [Export] public Button LoadBackButton { get; set; } = null!;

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
        if (overrides.CheckSaves is { } folder)
        {
            GetTree().Quit(SaveCheck.Run(folder)); // headless: check the saves against the content, then quit
            return;
        }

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
        LoadButton.Disabled = !SaveSlots.All.Any(SaveSlots.Exists);
        LoadButton.Pressed += ShowLoads;
        LoadBackButton.Pressed += ShowMain;
        StartButton.Pressed += ShowMaps;
        ExitButton.Pressed += () => GetTree().Quit();
        BackButton.Pressed += ShowMain;
        BuildMapList();
        ShowMain();
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if ((MapPanel.Visible || LoadPanel.Visible) && @event.IsActionPressed("ui_cancel"))
        {
            ShowMain();
            GetViewport().SetInputAsHandled();
        }
    }

    private void ShowMain()
    {
        MapPanel.Visible = false;
        LoadPanel.Visible = false;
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

    /// <summary>The load panel: one button per slot ("Slot 1 - map · …") with its thumbnail, empty ones disabled.</summary>
    private void ShowLoads()
    {
        foreach (var child in LoadList.GetChildren())
        {
            LoadList.RemoveChild(child);
            child.QueueFree();
        }

        // an invisible thumbnail for slots without one, so every row's text starts at the same place
        var noThumbnail = ImageTexture.CreateFromImage(Image.CreateEmpty(320, 180, false, Image.Format.Rgba8));
        foreach (var row in SaveSlots.Rows(saving: false))
        {
            var button = new Button
            {
                Text = $"{row.Title} - {row.Description}",
                Disabled = !row.Enabled,
                CustomMinimumSize = new Vector2(760, 72),
                Icon = row.Thumbnail ?? noThumbnail,
                Alignment = HorizontalAlignment.Left,
            };
            button.AddThemeFontSizeOverride("font_size", 24);
            button.AddThemeConstantOverride("icon_max_width", ThumbnailWidth); // the same size whatever the text's length
            button.Pressed += () => LoadGame(row.Slot);
            LoadList.AddChild(button);
        }

        LoadMessage.Visible = false;
        MainPanel.Visible = false;
        LoadPanel.Visible = true;
        var first = LoadList.GetChildren().OfType<Button>().FirstOrDefault(b => !b.Disabled);
        (first ?? LoadBackButton).GrabFocus();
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

    /// <summary>Loads the campaign saved in <paramref name="slot"/> and opens it; a failure shows on the panel.</summary>
    private void LoadGame(string slot)
    {
        if (SaveSlots.LoadCampaign(slot) is { } error)
        {
            LoadMessage.Text = error;
            LoadMessage.Visible = true;
            return;
        }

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
